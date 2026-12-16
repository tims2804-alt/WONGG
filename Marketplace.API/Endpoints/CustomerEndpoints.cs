using System.Security.Claims;
using Marketplace.API.Data;
using Marketplace.API.DTOs;
using Marketplace.API.Models;
using Marketplace.API.Services;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.API.Endpoints;

public static class CustomerEndpoints
{
    public static void MapCustomerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api").RequireAuthorization();

        // -------------------- КОРЗИНА --------------------
        group.MapGet("/cart", async (ClaimsPrincipal user, MarketplaceContext db) =>
        {
            int? userId = ApiHelpers.GetUserId(user);
            if (userId == null) return Results.Unauthorized();

            var cart = await ApiHelpers.GetOrCreateCartAsync(db, userId.Value);
            var items = await db.CartItems
                .Where(x => x.CartId == cart.CartId)
                .Include(x => x.Product)
                .Select(x => new
                {
                    x.CartItemId,
                    x.ProductId,
                    x.Product.ProductName,
                    x.Product.ImagePath,
                    UnitPrice = x.Product.Price,
                    x.Quantity,
                    LineTotal = x.Product.Price * x.Quantity,
                    x.Product.StockQuantity,
                    x.Product.IsAvailable
                })
                .ToListAsync();

            return Results.Ok(new
            {
                cart.CartId,
                Items = items,
                TotalAmount = items.Sum(x => x.LineTotal)
            });
        });

        group.MapPost("/cart/items", async (
            CartItemRequest request,
            ClaimsPrincipal user,
            MarketplaceContext db) =>
        {
            int? userId = ApiHelpers.GetUserId(user);
            if (userId == null) return Results.Unauthorized();
            if (request.Quantity <= 0)
                return Results.BadRequest(new { message = "Количество должно быть больше нуля." });

            var product = await db.Products.FirstOrDefaultAsync(x => x.ProductId == request.ProductId);
            if (product == null) return Results.NotFound(new { message = "Товар не найден." });
            if (!product.IsAvailable || product.StockQuantity <= 0)
                return Results.BadRequest(new { message = "Товар недоступен для покупки." });

            var cart = await ApiHelpers.GetOrCreateCartAsync(db, userId.Value);
            var item = await db.CartItems.FirstOrDefaultAsync(x =>
                x.CartId == cart.CartId && x.ProductId == request.ProductId);

            int newQuantity = (item?.Quantity ?? 0) + request.Quantity;
            if (newQuantity > product.StockQuantity)
                return Results.BadRequest(new { message = $"На складе доступно только {product.StockQuantity} шт." });

            if (item == null)
            {
                db.CartItems.Add(new CartItem
                {
                    CartId = cart.CartId,
                    ProductId = product.ProductId,
                    Quantity = request.Quantity
                });
            }
            else
            {
                item.Quantity = newQuantity;
            }

            await db.SaveChangesAsync();
            return Results.Ok(new { message = "Товар добавлен в корзину.", quantity = newQuantity });
        });

        group.MapPut("/cart/items/{itemId:int}", async (
            int itemId,
            CartQuantityRequest request,
            ClaimsPrincipal user,
            MarketplaceContext db) =>
        {
            int? userId = ApiHelpers.GetUserId(user);
            if (userId == null) return Results.Unauthorized();
            if (request.Quantity <= 0)
                return Results.BadRequest(new { message = "Количество должно быть больше нуля." });

            var item = await db.CartItems
                .Include(x => x.Cart)
                .Include(x => x.Product)
                .FirstOrDefaultAsync(x => x.CartItemId == itemId && x.Cart.UserId == userId.Value);

            if (item == null) return Results.NotFound(new { message = "Товар в корзине не найден." });
            if (!item.Product.IsAvailable || request.Quantity > item.Product.StockQuantity)
                return Results.BadRequest(new { message = "Товар недоступен или указанное количество превышает остаток." });

            item.Quantity = request.Quantity;
            await db.SaveChangesAsync();
            return Results.Ok(new { message = "Количество изменено." });
        });

        group.MapDelete("/cart/items/{itemId:int}", async (
            int itemId,
            ClaimsPrincipal user,
            MarketplaceContext db) =>
        {
            int? userId = ApiHelpers.GetUserId(user);
            if (userId == null) return Results.Unauthorized();

            var item = await db.CartItems
                .Include(x => x.Cart)
                .FirstOrDefaultAsync(x => x.CartItemId == itemId && x.Cart.UserId == userId.Value);

            if (item == null) return Results.NotFound(new { message = "Товар в корзине не найден." });

            db.CartItems.Remove(item);
            await db.SaveChangesAsync();
            return Results.Ok(new { message = "Товар удалён из корзины." });
        });

        // -------------------- ИЗБРАННОЕ --------------------
        group.MapGet("/favorites", async (ClaimsPrincipal user, MarketplaceContext db) =>
        {
            int? userId = ApiHelpers.GetUserId(user);
            if (userId == null) return Results.Unauthorized();

            var favorites = await db.Favorites
                .Where(x => x.UserId == userId.Value)
                .Include(x => x.Product)
                    .ThenInclude(x => x.Category)
                .Include(x => x.Product)
                    .ThenInclude(x => x.Reviews)
                .OrderByDescending(x => x.AddedAt)
                .ToListAsync();

            return Results.Ok(favorites.Select(x => new
            {
                x.AddedAt,
                Product = ApiHelpers.ToProductDto(x.Product)
            }));
        });

        group.MapPost("/favorites/{productId:int}", async (
            int productId,
            ClaimsPrincipal user,
            MarketplaceContext db) =>
        {
            int? userId = ApiHelpers.GetUserId(user);
            if (userId == null) return Results.Unauthorized();

            bool productExists = await db.Products.AnyAsync(x => x.ProductId == productId);
            if (!productExists) return Results.NotFound(new { message = "Товар не найден." });

            bool alreadyAdded = await db.Favorites.AnyAsync(x =>
                x.UserId == userId.Value && x.ProductId == productId);
            if (alreadyAdded) return Results.Ok(new { message = "Товар уже находится в избранном." });

            db.Favorites.Add(new Favorite
            {
                UserId = userId.Value,
                ProductId = productId,
                AddedAt = DateTime.Now
            });
            await db.SaveChangesAsync();
            return Results.Ok(new { message = "Товар добавлен в избранное." });
        });

        group.MapDelete("/favorites/{productId:int}", async (
            int productId,
            ClaimsPrincipal user,
            MarketplaceContext db) =>
        {
            int? userId = ApiHelpers.GetUserId(user);
            if (userId == null) return Results.Unauthorized();

            var favorite = await db.Favorites.FirstOrDefaultAsync(x =>
                x.UserId == userId.Value && x.ProductId == productId);
            if (favorite == null) return Results.NotFound(new { message = "Товар не найден в избранном." });

            db.Favorites.Remove(favorite);
            await db.SaveChangesAsync();
            return Results.Ok(new { message = "Товар удалён из избранного." });
        });

        group.MapPost("/favorites/{productId:int}/to-cart", async (
            int productId,
            ClaimsPrincipal user,
            MarketplaceContext db) =>
        {
            int? userId = ApiHelpers.GetUserId(user);
            if (userId == null) return Results.Unauthorized();

            var favorite = await db.Favorites.FirstOrDefaultAsync(x =>
                x.UserId == userId.Value && x.ProductId == productId);
            if (favorite == null) return Results.NotFound(new { message = "Товар не найден в избранном." });

            var product = await db.Products.FirstOrDefaultAsync(x => x.ProductId == productId);
            if (product == null) return Results.NotFound(new { message = "Товар не найден." });
            if (!product.IsAvailable || product.StockQuantity <= 0)
                return Results.BadRequest(new { message = "Товар недоступен для покупки." });

            var cart = await ApiHelpers.GetOrCreateCartAsync(db, userId.Value);
            var cartItem = await db.CartItems.FirstOrDefaultAsync(x =>
                x.CartId == cart.CartId && x.ProductId == productId);

            if (cartItem == null)
            {
                db.CartItems.Add(new CartItem
                {
                    CartId = cart.CartId,
                    ProductId = productId,
                    Quantity = 1
                });
            }
            else if (cartItem.Quantity < product.StockQuantity)
            {
                cartItem.Quantity++;
            }
            else
            {
                return Results.BadRequest(new { message = "В корзине уже максимальное доступное количество товара." });
            }

            db.Favorites.Remove(favorite);
            await db.SaveChangesAsync();
            return Results.Ok(new { message = "Товар перенесён в корзину." });
        });

        // -------------------- ОТЗЫВЫ --------------------
        group.MapPost("/products/{productId:int}/reviews", async (
            int productId,
            ReviewRequest request,
            ClaimsPrincipal user,
            MarketplaceContext db) =>
        {
            int? userId = ApiHelpers.GetUserId(user);
            if (userId == null) return Results.Unauthorized();
            if (request.Rating < 1 || request.Rating > 5)
                return Results.BadRequest(new { message = "Оценка должна быть от 1 до 5." });

            bool productExists = await db.Products.AnyAsync(x => x.ProductId == productId);
            if (!productExists) return Results.NotFound(new { message = "Товар не найден." });

            if (request.ReviewText?.Length > 2000)
                return Results.BadRequest(new { message = "Максимальная длина отзыва — 2000 символов." });

            bool received = await db.OrderItems.AnyAsync(i =>
                i.ProductId == productId && i.Order.UserId == userId.Value &&
                i.Order.Status.StatusName == "Получен");
            if (!received)
                return Results.BadRequest(new { message = "Оставить отзыв можно только после получения товара." });

            bool alreadyReviewed = await db.Reviews.AnyAsync(x =>
                x.UserId == userId.Value && x.ProductId == productId);
            if (alreadyReviewed)
                return Results.Conflict(new { message = "Вы уже оставили отзыв на этот товар." });

            db.Reviews.Add(new Review
            {
                UserId = userId.Value,
                ProductId = productId,
                Rating = request.Rating,
                ReviewText = string.IsNullOrWhiteSpace(request.ReviewText) ? null : request.ReviewText.Trim(),
                ReviewDate = DateTime.Now
            });

            await db.SaveChangesAsync();
            return Results.Ok(new { message = "Отзыв добавлен." });
        });

        // -------------------- ЗАКАЗЫ --------------------
        group.MapPost("/orders/buy-now", async (
            BuyNowRequest request,
            ClaimsPrincipal user,
            OrderService orderService) =>
        {
            int? userId = ApiHelpers.GetUserId(user);
            if (userId == null) return Results.Unauthorized();

            var checkout = new CheckoutRequest(
                request.DeliveryMethodId,
                request.DeliveryAddress,
                request.PickupPointId);

            var result = await orderService.CreateAsync(
                userId.Value,
                checkout,
                new List<OrderLineRequest> { new(request.ProductId, request.Quantity) },
                clearCart: false);

            if (!result.Success)
                return Results.BadRequest(new { message = result.Error });

            return Results.Ok(new
            {
                message = "Заказ оформлен.",
                orderId = result.OrderId,
                totalAmount = result.TotalAmount
            });
        });

        group.MapPost("/orders/from-cart", async (
            CheckoutRequest request,
            ClaimsPrincipal user,
            MarketplaceContext db,
            OrderService orderService) =>
        {
            int? userId = ApiHelpers.GetUserId(user);
            if (userId == null) return Results.Unauthorized();

            var cart = await db.Carts.FirstOrDefaultAsync(x => x.UserId == userId.Value);
            if (cart == null) return Results.BadRequest(new { message = "Корзина пуста." });

            var cartItems = await db.CartItems
                .Where(x => x.CartId == cart.CartId)
                .Select(x => new OrderLineRequest(x.ProductId, x.Quantity))
                .ToListAsync();

            var result = await orderService.CreateAsync(
                userId.Value,
                request,
                cartItems,
                clearCart: true);

            if (!result.Success)
                return Results.BadRequest(new { message = result.Error });

            return Results.Ok(new
            {
                message = "Заказ из корзины оформлен.",
                orderId = result.OrderId,
                totalAmount = result.TotalAmount
            });
        });

        group.MapGet("/orders", async (
            ClaimsPrincipal user,
            MarketplaceContext db,
            string? sort) =>
        {
            int? userId = ApiHelpers.GetUserId(user);
            if (userId == null) return Results.Unauthorized();

            var query = db.Orders.AsNoTracking()
                .Where(x => x.UserId == userId.Value)
                .Include(x => x.Status)
                .Include(x => x.DeliveryMethod)
                .Include(x => x.PickupPoint)
                .Include(x => x.Items)
                .AsQueryable();

            query = sort?.ToLower() == "old"
                ? query.OrderBy(x => x.OrderDate)
                : query.OrderByDescending(x => x.OrderDate);

            var orders = await query.Select(x => new
            {
                x.OrderId,
                x.OrderDate,
                x.TotalAmount,
                Status = x.Status.StatusName,
                DeliveryMethod = x.DeliveryMethod.MethodName,
                x.DeliveryAddress,
                PickupPoint = x.PickupPoint == null ? null : x.PickupPoint.PointName,
                Items = x.Items.Select(i => new
                {
                    i.ProductId,
                    HasReview = db.Reviews.Any(r => r.ProductId == i.ProductId && r.UserId == userId.Value),
                    i.ProductNameSnapshot,
                    i.UnitPrice,
                    i.Quantity,
                    LineTotal = i.UnitPrice * i.Quantity
                })
            }).ToListAsync();

            return Results.Ok(orders);
        });

        group.MapGet("/orders/{orderId:int}", async (
            int orderId,
            ClaimsPrincipal user,
            MarketplaceContext db) =>
        {
            int? userId = ApiHelpers.GetUserId(user);
            if (userId == null) return Results.Unauthorized();

            var order = await db.Orders.AsNoTracking()
                .Where(x => x.OrderId == orderId && x.UserId == userId.Value)
                .Include(x => x.Status)
                .Include(x => x.DeliveryMethod)
                .Include(x => x.PickupPoint)
                .Include(x => x.Items)
                .Select(x => new
                {
                    x.OrderId,
                    x.OrderDate,
                    x.TotalAmount,
                    Status = x.Status.StatusName,
                    DeliveryMethod = x.DeliveryMethod.MethodName,
                    x.DeliveryAddress,
                    PickupPoint = x.PickupPoint == null ? null : x.PickupPoint.PointName,
                    Items = x.Items.Select(i => new
                    {
                        i.ProductId,
                        HasReview = db.Reviews.Any(r => r.ProductId == i.ProductId && r.UserId == userId.Value),
                        i.ProductNameSnapshot,
                        i.UnitPrice,
                        i.Quantity,
                        LineTotal = i.UnitPrice * i.Quantity
                    })
                })
                .FirstOrDefaultAsync();

            return order == null ? Results.NotFound(new { message = "Заказ не найден." }) : Results.Ok(order);
        });

        group.MapPost("/orders/{orderId:int}/cancel", async (
            int orderId,
            ClaimsPrincipal user,
            MarketplaceContext db) =>
        {
            int? userId = ApiHelpers.GetUserId(user);
            if (userId == null) return Results.Unauthorized();

            var order = await db.Orders
                .Include(x => x.Status)
                .Include(x => x.Items)
                .FirstOrDefaultAsync(x => x.OrderId == orderId && x.UserId == userId.Value);

            if (order == null) return Results.NotFound(new { message = "Заказ не найден." });
            if (order.Status.StatusName != "Оформлен" && order.Status.StatusName != "В обработке")
                return Results.BadRequest(new { message = "Этот заказ уже нельзя отменить." });

            var cancelledStatus = await db.OrderStatuses.FirstOrDefaultAsync(x => x.StatusName == "Отменён");
            if (cancelledStatus == null)
                return Results.Problem("В таблице OrderStatuses отсутствует статус «Отменён».");

            var productIds = order.Items.Select(x => x.ProductId).ToList();
            var products = await db.Products.Where(x => productIds.Contains(x.ProductId)).ToListAsync();
            foreach (var item in order.Items)
            {
                var product = products.FirstOrDefault(x => x.ProductId == item.ProductId);
                if (product != null) product.StockQuantity += item.Quantity;
            }

            order.OrderStatusId = cancelledStatus.OrderStatusId;
            await db.SaveChangesAsync();
            return Results.Ok(new { message = "Заказ отменён." });
        });
    }
}

