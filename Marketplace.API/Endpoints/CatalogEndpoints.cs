using Marketplace.API.Data;
using Marketplace.API.DTOs;
using Marketplace.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.API.Endpoints;

public static class CatalogEndpoints
{
    public static void MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").WithTags("Каталог");

        group.MapGet("/categories", async (MarketplaceContext db) =>
            await db.Categories.AsNoTracking()
                .OrderBy(x => x.CategoryName)
                .ToListAsync());

        group.MapGet("/products", async (
            MarketplaceContext db,
            string? search,
            int? categoryId,
            decimal? minPrice,
            decimal? maxPrice,
            bool? availableOnly) =>
        {
            IQueryable<Product> query = db.Products
                .AsNoTracking()
                .Include(x => x.Category)
                .Include(x => x.Reviews);

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(x => EF.Functions.Like(x.ProductName, $"%{search.Trim()}%"));

            if (categoryId.HasValue)
                query = query.Where(x => x.CategoryId == categoryId.Value);

            if (minPrice.HasValue)
                query = query.Where(x => x.Price >= minPrice.Value);

            if (maxPrice.HasValue)
                query = query.Where(x => x.Price <= maxPrice.Value);

            if (availableOnly == true)
                query = query.Where(x => x.IsAvailable && x.StockQuantity > 0);

            var products = await query.OrderBy(x => x.ProductName).ToListAsync();
            return Results.Ok(products.Select(ToDto));
        });

        group.MapGet("/products/{id:int}", async (int id, MarketplaceContext db) =>
        {
            var product = await db.Products
                .AsNoTracking()
                .Include(x => x.Category)
                .Include(x => x.Reviews)
                .FirstOrDefaultAsync(x => x.ProductId == id);

            return product == null ? Results.NotFound(new { message = "Товар не найден." }) : Results.Ok(ToDto(product));
        });

        group.MapGet("/products/{id:int}/reviews", async (int id, MarketplaceContext db) =>
        {
            bool productExists = await db.Products.AnyAsync(x => x.ProductId == id);
            if (!productExists)
                return Results.NotFound(new { message = "Товар не найден." });

            var reviews = await db.Reviews
                .AsNoTracking()
                .Where(x => x.ProductId == id)
                .Include(x => x.User)
                .OrderByDescending(x => x.ReviewDate)
                .Select(x => new
                {
                    x.ReviewId,
                    x.ProductId,
                    x.Rating,
                    x.ReviewText,
                    x.ReviewDate,
                    UserLogin = x.User.Login
                })
                .ToListAsync();

            return Results.Ok(reviews);
        });

        group.MapGet("/pickup-points", async (MarketplaceContext db) =>
            await db.PickupPoints.AsNoTracking()
                .Where(x => x.IsActive)
                .OrderBy(x => x.PointName)
                .ToListAsync());

        group.MapGet("/delivery-methods", async (MarketplaceContext db) =>
            await db.DeliveryMethods.AsNoTracking().ToListAsync());
    }

    private static ProductDto ToDto(Product product)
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
            product.Category.CategoryName,
            product.ImagePath,
            product.StockQuantity,
            product.PackageQuantity,
            product.IsAvailable,
            average,
            product.Reviews.Count);
    }
}
