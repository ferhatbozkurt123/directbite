using DirectBite.Order.Data;
using DirectBite.Order.Models;
using DirectBite.Shared.Contracts.DTOs;
using DirectBite.Shared.Contracts.Enums;
using DirectBite.Shared.Contracts.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace DirectBite.Order.Services;

public interface IOrderService
{
    Task<OrderDto> PlaceOrderAsync(PlaceOrderRequest request);
    Task<OrderDto?> GetOrderAsync(Guid orderId);
    Task<IEnumerable<OrderDto>> GetOrdersAsync(OrderStatus? status = null);
    Task<OrderDto?> UpdateOrderStatusAsync(Guid orderId, OrderStatus newStatus);
    Task<OrderDto?> CancelOrderAsync(Guid orderId);
}

public class OrderService : IOrderService
{
    private readonly OrderDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly DirectBite.Shared.Protos.CatalogGrpc.CatalogGrpcClient _catalogClient;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        OrderDbContext context,
        IPublishEndpoint publishEndpoint,
        DirectBite.Shared.Protos.CatalogGrpc.CatalogGrpcClient catalogClient,
        ILogger<OrderService> logger)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
        _catalogClient = catalogClient;
        _logger = logger;
    }

    public async Task<OrderDto> PlaceOrderAsync(PlaceOrderRequest request)
    {
        var order = new Models.Order
        {
            CustomerName = request.CustomerName,
            CustomerPhone = request.CustomerPhone,
            CustomerAddress = request.CustomerAddress,
            PaymentMethod = request.PaymentMethod,
            Notes = request.Notes,
            Status = OrderStatus.Pending
        };

        decimal total = 0;

        foreach (var item in request.Items)
        {
            string productName = $"Product-{item.ProductId.ToString()[..8]}";
            decimal unitPrice = 0;

            try
            {
                var productReply = await _catalogClient.GetProductAsync(new Shared.Protos.GetProductRequest
                {
                    ProductId = item.ProductId.ToString()
                });
                
                if (productReply != null)
                {
                    productName = productReply.Name;
                    unitPrice = (decimal)productReply.Price;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to fetch product details via gRPC for {ProductId}", item.ProductId);
            }

            var subtotal = unitPrice * item.Quantity;
            total += subtotal;

            order.Items.Add(new OrderItem
            {
                ProductId = item.ProductId,
                ProductName = productName,
                UnitPrice = unitPrice,
                Quantity = item.Quantity,
                Subtotal = subtotal
            });
        }

        order.TotalAmount = total;

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        // Publish OrderPlacedEvent to RabbitMQ
        await _publishEndpoint.Publish(new OrderPlacedEvent
        {
            OrderId = order.Id,
            CustomerName = order.CustomerName,
            CustomerPhone = order.CustomerPhone,
            CustomerAddress = order.CustomerAddress,
            TotalAmount = order.TotalAmount,
            ItemCount = order.Items.Count,
            PlacedAt = order.CreatedAt
        });

        if (IsLocalMockMode())
        {
            await PushLocalNotificationAsync("ORDER_PLACED", order.Id.ToString(), new
            {
                orderId = order.Id,
                customerName = order.CustomerName,
                totalAmount = order.TotalAmount,
                itemCount = order.Items.Count,
                message = "Yeni bir sipariş alındı!",
                timestamp = order.CreatedAt
            });
        }

        _logger.LogInformation("Order {OrderId} placed by {Customer}", order.Id, order.CustomerName);
        return MapToDto(order);
    }



    public async Task<OrderDto?> GetOrderAsync(Guid orderId)
    {
        var order = await _context.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId);
        return order == null ? null : MapToDto(order);
    }

    public async Task<IEnumerable<OrderDto>> GetOrdersAsync(OrderStatus? status = null)
    {
        var query = _context.Orders.Include(o => o.Items).AsQueryable();
        if (status.HasValue) query = query.Where(o => o.Status == status.Value);
        var orders = await query.OrderByDescending(o => o.CreatedAt).ToListAsync();
        return orders.Select(MapToDto);
    }

    public async Task<OrderDto?> UpdateOrderStatusAsync(Guid orderId, OrderStatus newStatus)
    {
        var order = await _context.Orders.Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return null;

        if (!OrderStateMachine.CanTransition(order.Status, newStatus))
        {
            _logger.LogWarning("Invalid transition {Current} → {New} for order {Id}",
                order.Status, newStatus, orderId);
            throw new InvalidOperationException(
                $"Cannot transition from {order.Status} to {newStatus}. " +
                $"Valid: [{string.Join(", ", OrderStateMachine.GetValidTransitions(order.Status))}]");
        }

        var previousStatus = order.Status;
        order.Status = newStatus;
        order.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        // Publish status change event
        await _publishEndpoint.Publish(new OrderStatusChangedEvent
        {
            OrderId = order.Id,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            Message = OrderStateMachine.GetStatusMessage(newStatus),
            ChangedAt = DateTime.UtcNow
        });

        if (IsLocalMockMode())
        {
            await PushLocalNotificationAsync("ORDER_STATUS_UPDATE", order.Id.ToString(), new
            {
                orderId = order.Id,
                status = newStatus.ToString(),
                message = OrderStateMachine.GetStatusMessage(newStatus),
                timestamp = DateTime.UtcNow
            });
        }

        _logger.LogInformation("Order {Id}: {Prev} → {New}", orderId, previousStatus, newStatus);
        return MapToDto(order);
    }

    public async Task<OrderDto?> CancelOrderAsync(Guid orderId)
        => await UpdateOrderStatusAsync(orderId, OrderStatus.Cancelled);

    private bool IsLocalMockMode()
    {
        return _context.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite";
    }

    private async Task PushLocalNotificationAsync(string type, string orderId, object payload)
    {
        try
        {
            using var client = new HttpClient();
            var json = System.Text.Json.JsonSerializer.Serialize(new
            {
                type,
                orderId,
                payload
            });
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            await client.PostAsync("http://localhost:5004/api/notifications/publish", content);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to push direct HTTP notification to localhost:5004");
        }
    }

    private static OrderDto MapToDto(Models.Order order) => new()
    {
        Id = order.Id,
        CustomerName = order.CustomerName,
        CustomerPhone = order.CustomerPhone,
        CustomerAddress = order.CustomerAddress,
        TotalAmount = order.TotalAmount,
        Status = order.Status,
        PaymentMethod = order.PaymentMethod,
        Notes = order.Notes,
        CreatedAt = order.CreatedAt,
        UpdatedAt = order.UpdatedAt,
        Items = order.Items.Select(i => new OrderItemDto
        {
            Id = i.Id,
            ProductId = i.ProductId,
            ProductName = i.ProductName,
            UnitPrice = i.UnitPrice,
            Quantity = i.Quantity,
            Subtotal = i.Subtotal
        }).ToList()
    };
}

