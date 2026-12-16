using Marketplace.API.Data;
using Marketplace.API.DTOs;
using Marketplace.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.API.Endpoints;

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin")
            .WithTags("Администратор")
            .RequireAuthorization(policy => policy.RequireRole("Администратор"));

        // -------------------- ТОВАРЫ --------------------
        group.MapPost("/products", async (ProductRequest request, MarketplaceContext db) =>
        {
            string? validationError = ValidateProduct(request);
            if (validationError != null)
                return Results.BadRequest(new { message = validationError });

            bool categoryExists = await db.Categories.AnyAsync(x => x.CategoryId == request.CategoryId);
            if (!categoryExists)
                return Results.BadRequest(new { message = "Указанная категория не существует." });

            var product = new Product
            {
                ProductName = request.ProductName.Trim(),
                Price = request.Price,
                Description = request.Description?.Trim(),
                CategoryId = request.CategoryId,
                ImagePath = request.ImagePath,
                StockQuantity = request.StockQuantity,
                PackageQuantity = request.PackageQuantity,
                IsAvailable = request.IsAvailable,
                CreatedAt = DateTime.Now
            };

            db.Products.Add(product);
            await db.SaveChangesAsync();
            return Results.Created($"/api/products/{product.ProductId}", new { product.ProductId });
        });

        group.MapPut("/products/{id:int}", async (int id, ProductRequest request, MarketplaceContext db) =>
        {
            string? validationError = ValidateProduct(request);
            if (validationError != null)
                return Results.BadRequest(new { message = validationError });

            var product = await db.Products.FirstOrDefaultAsync(x => x.ProductId == id);
            if (product == null) return Results.NotFound(new { message = "Товар не найден." });

            bool categoryExists = await db.Categories.AnyAsync(x => x.CategoryId == request.CategoryId);
            if (!categoryExists)
                return Results.BadRequest(new { message = "Указанная категория не существует." });

            product.ProductName = request.ProductName.Trim();
            product.Price = request.Price;
            product.Description = request.Description?.Trim();
            product.CategoryId = request.CategoryId;
            product.ImagePath = request.ImagePath;
            product.StockQuantity = request.StockQuantity;
            product.PackageQuantity = request.PackageQuantity;
            product.IsAvailable = request.IsAvailable;

            await db.SaveChangesAsync();
            return Results.Ok(new { message = "Товар обновлён." });
        });

        // Не удаляем товар физически, поскольку он может присутствовать в старых заказах.
        group.MapDelete("/products/{id:int}", async (int id, MarketplaceContext db) =>
        {
            var product = await db.Products.FirstOrDefaultAsync(x => x.ProductId == id);
            if (product == null) return Results.NotFound(new { message = "Товар не найден." });

            product.IsAvailable = false;
            await db.SaveChangesAsync();
            return Results.Ok(new { message = "Товар снят с продажи." });
        });

        group.MapPost("/products/{id:int}/image", async (
            int id,
            IFormFile file,
            MarketplaceContext db,
            IWebHostEnvironment environment) =>
        {
            var product = await db.Products.FirstOrDefaultAsync(x => x.ProductId == id);
            if (product == null) return Results.NotFound(new { message = "Товар не найден." });
            if (file == null || file.Length == 0)
                return Results.BadRequest(new { message = "Выберите файл изображения." });
            if (file.Length > 5 * 1024 * 1024)
                return Results.BadRequest(new { message = "Размер изображения не должен превышать 5 МБ." });

            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            string[] allowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
            if (!allowedExtensions.Contains(extension))
                return Results.BadRequest(new { message = "Допустимые форматы: JPG, JPEG, PNG, WEBP." });

            string webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
            string imagesFolder = Path.Combine(webRoot, "Images");
            Directory.CreateDirectory(imagesFolder);

            string fileName = $"{Guid.NewGuid()}{extension}";
            string fullPath = Path.Combine(imagesFolder, fileName);

            await using (var stream = File.Create(fullPath))
                await file.CopyToAsync(stream);

            product.ImagePath = $"Images/{fileName}";
            await db.SaveChangesAsync();

            return Results.Ok(new { message = "Изображение загружено.", imagePath = product.ImagePath });
        })
        .DisableAntiforgery();

        // -------------------- КАТЕГОРИИ --------------------
        group.MapPost("/categories", async (CategoryRequest request, MarketplaceContext db) =>
        {
            if (string.IsNullOrWhiteSpace(request.CategoryName) || request.CategoryName.Length > 100)
                return Results.BadRequest(new { message = "Название категории обязательно и не должно превышать 100 символов." });

            var category = new Category
            {
                CategoryName = request.CategoryName.Trim(),
                Description = request.Description
            };

            db.Categories.Add(category);
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Results.Conflict(new { message = "Категория с таким названием уже существует." });
            }

            return Results.Ok(new { category.CategoryId, category.CategoryName });
        });

        group.MapPut("/categories/{id:int}", async (int id, CategoryRequest request, MarketplaceContext db) =>
        {
            if (string.IsNullOrWhiteSpace(request.CategoryName) || request.CategoryName.Length > 100)
                return Results.BadRequest(new { message = "Название категории обязательно и не должно превышать 100 символов." });

            var category = await db.Categories.FirstOrDefaultAsync(x => x.CategoryId == id);
            if (category == null) return Results.NotFound(new { message = "Категория не найдена." });

            category.CategoryName = request.CategoryName.Trim();
            category.Description = request.Description;
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Results.Conflict(new { message = "Категория с таким названием уже существует." });
            }

            return Results.Ok(new { message = "Категория обновлена." });
        });

        group.MapDelete("/categories/{id:int}", async (int id, MarketplaceContext db) =>
        {
            var category = await db.Categories.FirstOrDefaultAsync(x => x.CategoryId == id);
            if (category == null) return Results.NotFound(new { message = "Категория не найдена." });

            bool hasProducts = await db.Products.AnyAsync(x => x.CategoryId == id);
            if (hasProducts)
                return Results.Conflict(new { message = "Нельзя удалить категорию, в которой есть товары. Сначала перенесите товары в другую категорию." });

            db.Categories.Remove(category);
            await db.SaveChangesAsync();
            return Results.Ok(new { message = "Категория удалена." });
        });

        // -------------------- ПУНКТЫ ВЫДАЧИ --------------------
        group.MapGet("/pickup-points", async (MarketplaceContext db) =>
            await db.PickupPoints.AsNoTracking().OrderBy(x => x.PointName).ToListAsync());

        group.MapPost("/pickup-points", async (PickupPointRequest request, MarketplaceContext db) =>
        {
            if (string.IsNullOrWhiteSpace(request.PointName) || string.IsNullOrWhiteSpace(request.Address))
                return Results.BadRequest(new { message = "Название и адрес ПВЗ обязательны." });

            var point = new PickupPoint
            {
                PointName = request.PointName.Trim(),
                Address = request.Address.Trim(),
                Phone = request.Phone,
                IsActive = request.IsActive
            };

            db.PickupPoints.Add(point);
            await db.SaveChangesAsync();
            return Results.Ok(new { point.PickupPointId });
        });

        group.MapPut("/pickup-points/{id:int}", async (int id, PickupPointRequest request, MarketplaceContext db) =>
        {
            if (string.IsNullOrWhiteSpace(request.PointName) || string.IsNullOrWhiteSpace(request.Address))
                return Results.BadRequest(new { message = "Название и адрес ПВЗ обязательны." });

            var point = await db.PickupPoints.FirstOrDefaultAsync(x => x.PickupPointId == id);
            if (point == null) return Results.NotFound(new { message = "ПВЗ не найден." });

            point.PointName = request.PointName.Trim();
            point.Address = request.Address.Trim();
            point.Phone = request.Phone;
            point.IsActive = request.IsActive;
            await db.SaveChangesAsync();

            return Results.Ok(new { message = "ПВЗ обновлён." });
        });

        // Если ПВЗ уже использовался в заказе, просто отключаем его.
        group.MapDelete("/pickup-points/{id:int}", async (int id, MarketplaceContext db) =>
        {
            var point = await db.PickupPoints.FirstOrDefaultAsync(x => x.PickupPointId == id);
            if (point == null) return Results.NotFound(new { message = "ПВЗ не найден." });

            point.IsActive = false;
            await db.SaveChangesAsync();
            return Results.Ok(new { message = "ПВЗ отключён." });
        });

        // -------------------- ЗАКАЗЫ --------------------
        group.MapGet("/statuses", async (MarketplaceContext db) =>
            await db.OrderStatuses.AsNoTracking().OrderBy(x => x.OrderStatusId).ToListAsync());

        group.MapGet("/orders", async (MarketplaceContext db) =>
        {
            var orders = await db.Orders.AsNoTracking()
                .Include(x => x.User)
                .Include(x => x.Status)
                .Include(x => x.DeliveryMethod)
                .Include(x => x.PickupPoint)
                .Include(x => x.Items)
                .OrderByDescending(x => x.OrderDate)
                .Select(x => new
                {
                    x.OrderId,
                    x.OrderDate,
                    x.TotalAmount,
                    UserLogin = x.User.Login,
                    Status = x.Status.StatusName,
                    DeliveryMethod = x.DeliveryMethod.MethodName,
                    x.DeliveryAddress,
                    PickupPoint = x.PickupPoint == null ? null : x.PickupPoint.PointName,
                    Items = x.Items.Select(i => new
                    {
                        i.ProductNameSnapshot,
                        i.UnitPrice,
                        i.Quantity,
                        LineTotal = i.UnitPrice * i.Quantity
                    })
                })
                .ToListAsync();

            return Results.Ok(orders);
        });

        group.MapPut("/orders/{id:int}/status", async (
            int id,
            OrderStatusRequest request,
            MarketplaceContext db) =>
        {
            var order = await db.Orders.FirstOrDefaultAsync(x => x.OrderId == id);
            if (order == null) return Results.NotFound(new { message = "Заказ не найден." });

            var status = await db.OrderStatuses.FirstOrDefaultAsync(x => x.OrderStatusId == request.OrderStatusId);
            if (status == null) return Results.BadRequest(new { message = "Указанный статус не найден." });

            order.OrderStatusId = status.OrderStatusId;
            await db.SaveChangesAsync();
            return Results.Ok(new { message = "Статус заказа изменён.", status = status.StatusName });
        });

        // -------------------- ОТЗЫВЫ --------------------
        group.MapGet("/reviews", async (MarketplaceContext db) =>
        {
            var reviews = await db.Reviews.AsNoTracking()
                .Include(x => x.User)
                .Include(x => x.Product)
                .OrderByDescending(x => x.ReviewDate)
                .Select(x => new
                {
                    x.ReviewId,
                    x.Rating,
                    x.ReviewText,
                    x.ReviewDate,
                    UserLogin = x.User.Login,
                    x.ProductId,
                    ProductName = x.Product.ProductName
                })
                .ToListAsync();

            return Results.Ok(reviews);
        });

        group.MapDelete("/reviews/{id:int}", async (int id, MarketplaceContext db) =>
        {
            var review = await db.Reviews.FirstOrDefaultAsync(x => x.ReviewId == id);
            if (review == null) return Results.NotFound(new { message = "Отзыв не найден." });

            db.Reviews.Remove(review);
            await db.SaveChangesAsync();
            return Results.Ok(new { message = "Отзыв удалён." });
        });
    }

    private static string? ValidateProduct(ProductRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ProductName) || request.ProductName.Length > 200)
            return "Название товара обязательно и не должно превышать 200 символов.";
        if (string.IsNullOrWhiteSpace(request.Description))
            return "Заполните описание товара.";
        if (request.Price < 0)
            return "Цена не может быть отрицательной.";
        if (request.StockQuantity < 0)
            return "Остаток на складе не может быть отрицательным.";
        if (request.PackageQuantity.HasValue && request.PackageQuantity.Value <= 0)
            return "Количество в упаковке должно быть больше нуля.";
        return null;
    }
}

