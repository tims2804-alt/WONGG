namespace Marketplace.API.DTOs;

public record RegisterRequest(string Login, string Password, string ConfirmPassword);
public record LoginRequest(string Login, string Password);

public record ProductRequest(
    string ProductName,
    decimal Price,
    string? Description,
    int CategoryId,
    string? ImagePath,
    int StockQuantity,
    int? PackageQuantity,
    bool IsAvailable);

public record CartItemRequest(int ProductId, int Quantity);
public record CartQuantityRequest(int Quantity);

public record CheckoutRequest(
    int DeliveryMethodId,
    string? DeliveryAddress,
    int? PickupPointId);

public record BuyNowRequest(
    int ProductId,
    int Quantity,
    int DeliveryMethodId,
    string? DeliveryAddress,
    int? PickupPointId);

public record OrderLineRequest(int ProductId, int Quantity);
public record ReviewRequest(int Rating, string? ReviewText);
public record CategoryRequest(string CategoryName, string? Description);
public record PickupPointRequest(string PointName, string Address, string? Phone, bool IsActive);
public record OrderStatusRequest(int OrderStatusId);

public record ProductDto(
    int ProductId,
    string ProductName,
    decimal Price,
    string? Description,
    int CategoryId,
    string CategoryName,
    string? ImagePath,
    int StockQuantity,
    int? PackageQuantity,
    bool IsAvailable,
    decimal AverageRating,
    int ReviewCount);
