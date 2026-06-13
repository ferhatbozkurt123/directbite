using DirectBite.Order.Services;
using DirectBite.Shared.Contracts.DTOs;
using DirectBite.Shared.Contracts.Enums;
using DirectBite.Shared.Protos;
using Grpc.Core;

namespace DirectBite.Order.GrpcServices;

public class OrderGrpcService : OrderGrpc.OrderGrpcBase
{
    private readonly IOrderService _orderService;

    public OrderGrpcService(IOrderService orderService)
        => _orderService = orderService;

    public override async Task<PlaceOrderGrpcResponse> PlaceOrder(
        PlaceOrderGrpcRequest request, ServerCallContext context)
    {
        try
        {
            var orderRequest = new PlaceOrderRequest
            {
                CustomerName = request.CustomerName,
                CustomerPhone = request.CustomerPhone,
                CustomerAddress = request.CustomerAddress,
                PaymentMethod = (PaymentMethod)request.PaymentMethod,
                Notes = request.Notes,
                Items = request.Items.Select(i => new OrderItemRequest
                {
                    ProductId = Guid.Parse(i.ProductId),
                    Quantity = i.Quantity
                }).ToList()
            };

            var order = await _orderService.PlaceOrderAsync(orderRequest);

            return new PlaceOrderGrpcResponse
            {
                Success = true,
                OrderId = order.Id.ToString(),
                Message = "Order placed successfully!",
                TotalAmount = (double)order.TotalAmount,
                Status = order.Status.ToString()
            };
        }
        catch (Exception ex)
        {
            return new PlaceOrderGrpcResponse
            {
                Success = false,
                Message = ex.Message
            };
        }
    }

    public override async Task<GetOrderStatusResponse> GetOrderStatus(
        GetOrderStatusRequest request, ServerCallContext context)
    {
        if (!Guid.TryParse(request.OrderId, out var orderId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid order ID"));

        var order = await _orderService.GetOrderAsync(orderId);
        if (order == null)
            throw new RpcException(new Status(StatusCode.NotFound, "Order not found"));

        var response = new GetOrderStatusResponse
        {
            OrderId = order.Id.ToString(),
            Status = order.Status.ToString(),
            CustomerName = order.CustomerName,
            TotalAmount = (double)order.TotalAmount,
            CreatedAt = order.CreatedAt.ToString("O"),
            UpdatedAt = order.UpdatedAt.ToString("O")
        };

        foreach (var item in order.Items)
        {
            response.Items.Add(new OrderItemDetail
            {
                ProductId = item.ProductId.ToString(),
                ProductName = item.ProductName,
                UnitPrice = (double)item.UnitPrice,
                Quantity = item.Quantity,
                Subtotal = (double)item.Subtotal
            });
        }

        return response;
    }
}
