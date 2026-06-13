using DirectBite.Catalog.Data;
using DirectBite.Catalog.Repositories;
using DirectBite.Shared.Protos;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;

namespace DirectBite.Catalog.GrpcServices;

/// <summary>
/// gRPC implementation for high-performance menu retrieval.
/// Used by the Order Service for product validation and availability checks.
/// </summary>
public class CatalogGrpcService : CatalogGrpc.CatalogGrpcBase
{
    private readonly IProductRepository _productRepo;
    private readonly ICategoryRepository _categoryRepo;
    private readonly ILogger<CatalogGrpcService> _logger;

    public CatalogGrpcService(
        IProductRepository productRepo,
        ICategoryRepository categoryRepo,
        ILogger<CatalogGrpcService> logger)
    {
        _productRepo = productRepo;
        _categoryRepo = categoryRepo;
        _logger = logger;
    }

    public override async Task<GetFullMenuResponse> GetFullMenu(
        GetFullMenuRequest request, ServerCallContext context)
    {
        var categories = await _categoryRepo.GetAllAsync();
        var response = new GetFullMenuResponse
        {
            RestaurantName = "DirectBite Restaurant"
        };

        foreach (var cat in categories)
        {
            var categoryReply = new CategoryReply
            {
                Id = cat.Id.ToString(),
                Name = cat.Name,
                Description = cat.Description ?? "",
                DisplayOrder = cat.DisplayOrder
            };

            foreach (var product in cat.Products)
            {
                categoryReply.Products.Add(new ProductReply
                {
                    Id = product.Id.ToString(),
                    Name = product.Name,
                    Description = product.Description ?? "",
                    Price = (double)product.Price,
                    ImageUrl = product.ImageUrl ?? "",
                    IsAvailable = product.IsAvailable,
                    StockQuantity = product.StockQuantity,
                    Ingredients = product.Ingredients ?? "",
                    PreparationTimeMinutes = product.PreparationTimeMinutes,
                    CategoryId = cat.Id.ToString()
                });
            }

            response.Categories.Add(categoryReply);
        }

        return response;
    }

    public override async Task<ProductReply> GetProduct(
        GetProductRequest request, ServerCallContext context)
    {
        if (!Guid.TryParse(request.ProductId, out var productId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid product ID"));

        var product = await _productRepo.GetByIdAsync(productId);
        if (product == null)
            throw new RpcException(new Status(StatusCode.NotFound, "Product not found"));

        return new ProductReply
        {
            Id = product.Id.ToString(),
            Name = product.Name,
            Description = product.Description ?? "",
            Price = (double)product.Price,
            ImageUrl = product.ImageUrl ?? "",
            IsAvailable = product.IsAvailable,
            StockQuantity = product.StockQuantity,
            Ingredients = product.Ingredients ?? "",
            PreparationTimeMinutes = product.PreparationTimeMinutes,
            CategoryId = product.CategoryId.ToString()
        };
    }

    public override async Task<CheckAvailabilityResponse> CheckProductAvailability(
        CheckAvailabilityRequest request, ServerCallContext context)
    {
        var response = new CheckAvailabilityResponse { AllAvailable = true };

        foreach (var item in request.Items)
        {
            if (!Guid.TryParse(item.ProductId, out var productId))
            {
                response.AllAvailable = false;
                response.Results.Add(new ProductAvailabilityResult
                {
                    ProductId = item.ProductId,
                    IsAvailable = false,
                    AvailableQuantity = 0,
                    ProductName = "Unknown"
                });
                continue;
            }

            var product = await _productRepo.GetByIdAsync(productId);
            var isAvailable = product != null && product.IsAvailable &&
                (product.StockQuantity == -1 || product.StockQuantity >= item.RequestedQuantity);

            if (!isAvailable) response.AllAvailable = false;

            response.Results.Add(new ProductAvailabilityResult
            {
                ProductId = item.ProductId,
                IsAvailable = isAvailable,
                AvailableQuantity = product?.StockQuantity ?? 0,
                ProductName = product?.Name ?? "Unknown",
                Price = product != null ? (double)product.Price : 0
            });
        }

        return response;
    }
}
