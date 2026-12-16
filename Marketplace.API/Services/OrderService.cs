using Marketplace.API.Data;
using Marketplace.API.DTOs;
using Marketplace.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.API.Services;

public class OrderService
{
    private readonly MarketplaceContext _db;

    public OrderService(MarketplaceContext db)
    {
        _db = db;
    }

    public async Task<(bool Success, string? Error, int OrderId, decimal TotalAmount)> CreateAsync(
        int userId,
        CheckoutRequest checkout,
        List<OrderLineRequest> requestedItems,
        bool clearCart)
    {
        if (requestedItems.Count == 0)
            return (false, "В заказе нет товаров.", 0, 0);

        if (requestedItems.Any(x => x.Quantity <= 0))
            return (false, "Количество товара должно быть больше нуля.", 0, 0);

        // Объединяем одинаковые товары, чтобы не создавать дубли в заказе.
        var lines = requestedItems
            .GroupBy(x => x.ProductId)
            .Select(g => new OrderLineRequest(g.Key, g.Sum(x => x.Quantity)))
            .ToList();

        await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var productIds = lines.Select(x => x.ProductId).ToList();
        var products = await _db.Products
            .Where(x => productIds.Contains(x.ProductId))
            .ToListAsync();

        if (products.Count != productIds.Count)
            return (false, "Один или несколько товаров не найдены.", 0, 0);

        foreach (var line in lines)
        {
            var product = products.First(x => x.ProductId == line.ProductId);

            if (!product.IsAvailable)
                return (false, $"Товар «{product.ProductName}» недоступен для покупки.", 0, 0);

            if (product.StockQuantity <= 0)
                return (false, $"Товара «{product.ProductName}» нет на складе.", 0, 0);

            if (line.Quantity > product.StockQuantity)
                return (false, $"Недостаточно товара «{product.ProductName}» на складе. Остаток: {product.StockQuantity}.", 0, 0);
        }

        decimal total = lines.Sum(line =>
        {
            var product = products.First(x => x.ProductId == line.ProductId);
            return product.Price * line.Quantity;
        });

        if (checkout.DeliveryMethodId == 1)
        {
            if (total <= 600)
                return (false, "При сумме заказа 600 рублей или меньше доступен только самовывоз.", 0, 0);

            if (string.IsNullOrWhiteSpace(checkout.DeliveryAddress) || checkout.PickupPointId != null)
                return (false, "Для доставки укажите адрес и не выбирайте ПВЗ.", 0, 0);
        }
        else if (checkout.DeliveryMethodId == 2)
        {
            if (!string.IsNullOrWhiteSpace(checkout.DeliveryAddress) || checkout.PickupPointId == null)
                return (false, "Для самовывоза выберите ПВЗ и не указывайте адрес доставки.", 0, 0);

            bool pickupPointExists = await _db.PickupPoints.AnyAsync(x =>
                x.PickupPointId == checkout.PickupPointId && x.IsActive);

            if (!pickupPointExists)
                return (false, "Выбранный пункт выдачи не найден или неактивен.", 0, 0);
        }
        else
        {
            return (false, "Неизвестный способ получения заказа.", 0, 0);
        }

        var deliveryMethodExists = await _db.DeliveryMethods
            .AnyAsync(x => x.DeliveryMethodId == checkout.DeliveryMethodId);
        if (!deliveryMethodExists)
            return (false, "Способ получения не найден в базе данных.", 0, 0);

        var newStatus = await _db.OrderStatuses
            .FirstOrDefaultAsync(x => x.StatusName == "Оформлен");
        if (newStatus == null)
            return (false, "В таблице OrderStatuses отсутствует статус «Оформлен».", 0, 0);

        var order = new Order
        {
            UserId = userId,
            OrderDate = DateTime.Now,
            TotalAmount = total,
            DeliveryMethodId = checkout.DeliveryMethodId,
            DeliveryAddress = checkout.DeliveryMethodId == 1 ? checkout.DeliveryAddress!.Trim() : null,
            PickupPointId = checkout.DeliveryMethodId == 2 ? checkout.PickupPointId : null,
            OrderStatusId = newStatus.OrderStatusId
        };

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        foreach (var line in lines)
        {
            var product = products.First(x => x.ProductId == line.ProductId);

            _db.OrderItems.Add(new OrderItem
            {
                OrderId = order.OrderId,
                ProductId = product.ProductId,
                ProductNameSnapshot = product.ProductName,
                UnitPrice = product.Price,
                Quantity = line.Quantity
            });

            product.StockQuantity -= line.Quantity;
        }

        if (clearCart)
        {
            var cart = await _db.Carts.FirstOrDefaultAsync(x => x.UserId == userId);
            if (cart != null)
            {
                var cartItems = await _db.CartItems.Where(x => x.CartId == cart.CartId).ToListAsync();
                _db.CartItems.RemoveRange(cartItems);
            }
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return (true, null, order.OrderId, total);
    }
}

