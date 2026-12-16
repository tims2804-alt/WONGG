namespace Marketplace.API.Models;

public class Product
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = null!;
    public decimal Price { get; set; }
    public string? Description { get; set; }
    public int CategoryId { get; set; }
    public string? ImagePath { get; set; }
    public int StockQuantity { get; set; }
    public int? PackageQuantity { get; set; }
    public bool IsAvailable { get; set; }
    public DateTime CreatedAt { get; set; }

    public Category Category { get; set; } = null!;
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
    public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}

public class Category
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = null!;
    public string? Description { get; set; }
    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public class User
{
    public int UserId { get; set; }
    public string Login { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public int RoleId { get; set; }
    public DateTime RegistrationDate { get; set; }

    public Role Role { get; set; } = null!;
    public Cart? Cart { get; set; }
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}

public class Role
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = null!;
    public ICollection<User> Users { get; set; } = new List<User>();
}

public class Cart
{
    public int CartId { get; set; }
    public int UserId { get; set; }
    public DateTime CreatedAt { get; set; }

    public User User { get; set; } = null!;
    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}

public class CartItem
{
    public int CartItemId { get; set; }
    public int CartId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }

    public Cart Cart { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

public class Favorite
{
    public int UserId { get; set; }
    public int ProductId { get; set; }
    public DateTime AddedAt { get; set; }

    public User User { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

public class Review
{
    public int ReviewId { get; set; }
    public int UserId { get; set; }
    public int ProductId { get; set; }
    public int Rating { get; set; }
    public string? ReviewText { get; set; }
    public DateTime ReviewDate { get; set; }

    public User User { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

public class Order
{
    public int OrderId { get; set; }
    public int UserId { get; set; }
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public int DeliveryMethodId { get; set; }
    public string? DeliveryAddress { get; set; }
    public int? PickupPointId { get; set; }
    public int OrderStatusId { get; set; }

    public User User { get; set; } = null!;
    public DeliveryMethod DeliveryMethod { get; set; } = null!;
    public PickupPoint? PickupPoint { get; set; }
    public OrderStatus Status { get; set; } = null!;
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}

public class OrderItem
{
    public int OrderItemId { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public string ProductNameSnapshot { get; set; } = null!;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }

    public Order Order { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

public class OrderStatus
{
    public int OrderStatusId { get; set; }
    public string StatusName { get; set; } = null!;
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}

public class DeliveryMethod
{
    public int DeliveryMethodId { get; set; }
    public string MethodName { get; set; } = null!;
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}

public class PickupPoint
{
    public int PickupPointId { get; set; }
    public string PointName { get; set; } = null!;
    public string Address { get; set; } = null!;
    public string? Phone { get; set; }
    public bool IsActive { get; set; }
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
