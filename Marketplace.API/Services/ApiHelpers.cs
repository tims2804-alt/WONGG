using System.Security.Claims;
using Marketplace.API.Data;
using Marketplace.API.DTOs;
using Marketplace.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.API.Services;

public static class ApiHelpers
{
    public static int? GetUserId(ClaimsPrincipal user)
    {
        string? value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(value, out int userId) ? userId : null;
    }

    public static async Task<Cart> GetOrCreateCartAsync(MarketplaceContext db, int userId)
    {
        var cart = await db.Carts.FirstOrDefaultAsync(x => x.UserId == userId);
        if (cart != null)
            return cart;

        cart = new Cart
        {
            UserId = userId,
            CreatedAt = DateTime.Now
        };

        db.Carts.Add(cart);
        await db.SaveChangesAsync();
        return cart;
    }

    public static ProductDto ToProductDto(Product product)
    {
        decimal average = product.Reviews.Count == 0
            ? 0
            : Math.Round((decimal)product.Reviews.Average(x => x.Rating), 2);

        return new ProductDto(
            product.ProductId,
            product.ProductName,
            product.Price,
            product.Description,
            product.CategoryId,
            product.Category?.CategoryName ?? string.Empty,
            product.ImagePath,
            product.StockQuantity,
            product.PackageQuantity,
            product.IsAvailable,
            average,
            product.Reviews.Count);
    }
}
