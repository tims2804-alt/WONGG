using System.Text.Json.Serialization;
using Marketplace.WPF.Services;

namespace Marketplace.WPF.Models;

public static class Session
{
    public static string? Token { get; private set; }
    public static UserInfo? CurrentUser { get; private set; }

    public static void Set(AuthResponse response)
    {
        Token = response.Token;
        CurrentUser = response.User;
        App.Api.SetToken(Token);
    }

    public static void Clear()
    {
        Token = null;
        CurrentUser = null;
        App.Api.SetToken(null);
    }
}

public class UserInfo
{
    public int UserId { get; set; }
    public string Login { get; set; } = "";
    public string Role { get; set; } = "";
}

public class AuthResponse
{
    public string Token { get; set; } = "";
    public UserInfo User { get; set; } = new();
    public string? Message { get; set; }
}

public class ProductDto : System.ComponentModel.INotifyPropertyChanged
{
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    private bool _isFavorite;
    [JsonIgnore] public bool IsFavorite
    {
        get => _isFavorite;
        set
        {
            if (_isFavorite == value) return;
            _isFavorite = value;
            PropertyChanged?.Invoke(this, new(nameof(IsFavorite)));
        }
    }

    [JsonIgnore] public bool CanBuy => IsAvailable && StockQuantity > 0;
    [JsonIgnore] public string StockLabel => CanBuy ? $"В наличии · {StockQuantity} шт." : "Недоступен";
    [JsonIgnore] public string RatingLabel => ReviewCount > 0 ? $"★ {AverageRating:0.#}" : "Нет оценок";
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public decimal Price { get; set; }
    public string? Description { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public string? ImagePath { get; set; }
    public int StockQuantity { get; set; }
    public int? PackageQuantity { get; set; }
    public bool IsAvailable { get; set; }
    public decimal AverageRating { get; set; }
    public int ReviewCount { get; set; }
}

public class CategoryDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public string? Description { get; set; }
}

public class ReviewDto
{
    public int ReviewId { get; set; }
    public int ProductId { get; set; }
    public int Rating { get; set; }
    public string? ReviewText { get; set; }
    public DateTime ReviewDate { get; set; }
    public string UserLogin { get; set; } = "";
}

public class CartResponse
{
    public int CartId { get; set; }
    public List<CartLineDto> Items { get; set; } = [];
    public decimal TotalAmount { get; set; }
}

public class CartLineDto
{
    public int CartItemId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string? ImagePath { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
    public int StockQuantity { get; set; }
    public bool IsAvailable { get; set; }
}

public class FavoriteDto
{
    public DateTime AddedAt { get; set; }
    public ProductDto Product { get; set; } = new();
}

public class PickupPointDto
{
    public int PickupPointId { get; set; }
    public string PointName { get; set; } = "";
    public string Address { get; set; } = "";
    public string? Phone { get; set; }
    public bool IsActive { get; set; }
    public override string ToString() => $"{PointName} — {Address}";
}

public class DeliveryMethodDto
{
    public int DeliveryMethodId { get; set; }
    public string MethodName { get; set; } = "";
    public override string ToString() => MethodName;
}

public class OrderLineDto : System.ComponentModel.INotifyPropertyChanged
{
    public int ProductId { get; set; }
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    private bool _hasReview;
    public bool HasReview
    {
        get => _hasReview;
        set
        {
            if (_hasReview == value) return;
            _hasReview = value;
            PropertyChanged?.Invoke(this, new(nameof(HasReview)));
        }
    }
    public string ProductNameSnapshot { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
}

public class OrderDto
{
    public int OrderId { get; set; }
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "";
    public string DeliveryMethod { get; set; } = "";
    public string? DeliveryAddress { get; set; }
    public string? PickupPoint { get; set; }
    [JsonIgnore] public string Destination => !string.IsNullOrWhiteSpace(DeliveryAddress)
        ? $"Адрес доставки: {DeliveryAddress}" : $"Пункт выдачи: {PickupPoint ?? "не указан"}";
    public List<OrderLineDto> Items { get; set; } = [];
}

public class AdminOrderDto : OrderDto
{
    public string UserLogin { get; set; } = "";
}

public class OrderStatusDto
{
    public int OrderStatusId { get; set; }
    public string StatusName { get; set; } = "";
    public override string ToString() => StatusName;
}

public class AdminReviewDto
{
    public int ReviewId { get; set; }
    public int Rating { get; set; }
    public string? ReviewText { get; set; }
    public DateTime ReviewDate { get; set; }
    public string UserLogin { get; set; } = "";
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
}

public class CreatedProductResponse
{
    public int ProductId { get; set; }
}

public class OrderCreateResponse
{
    public string? Message { get; set; }
    public int OrderId { get; set; }
    public decimal TotalAmount { get; set; }
}

public record RegisterRequest(string Login, string Password, string ConfirmPassword);
public record LoginRequest(string Login, string Password);
public record CartItemRequest(int ProductId, int Quantity);
public record CartQuantityRequest(int Quantity);
public record CheckoutRequest(int DeliveryMethodId, string? DeliveryAddress, int? PickupPointId);
public record BuyNowRequest(int ProductId, int Quantity, int DeliveryMethodId, string? DeliveryAddress, int? PickupPointId);
public record ReviewRequest(int Rating, string? ReviewText);
public record ProductRequest(string ProductName, decimal Price, string? Description, int CategoryId, string? ImagePath, int StockQuantity, int? PackageQuantity, bool IsAvailable);
public record CategoryRequest(string CategoryName, string? Description);
public record PickupPointRequest(string PointName, string Address, string? Phone, bool IsActive);
public record OrderStatusRequest(int OrderStatusId);





