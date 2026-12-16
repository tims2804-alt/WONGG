using Marketplace.API.Models;
using Marketplace.API.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace Marketplace.API.Data;

internal static class DemoDatabase
{
    private static readonly Dictionary<string, string> Descriptions = new()
    {
        ["Блокнот А5"] = "Зелёный блокнот формата А5 для конспектов, списков и быстрых зарисовок. Резинка удерживает обложку закрытой в сумке.",
        ["Пенал"] = "Оранжевый тканевый пенал на молнии. В одном отделении удобно хранить ручки, карандаши и ластик.",
        ["Беспроводная мышь"] = "Белая беспроводная мышь с колёсиком прокрутки. Подходит для работы с документами и учёбы за ноутбуком.",
        ["Наушники"] = "Чёрные полноразмерные наушники с мягкими амбушюрами и широким оголовьем для музыки и видеолекций.",
        ["Кружка"] = "Жёлтая керамическая кружка с округлой ручкой для чая, кофе или какао.",
        ["Настольная лампа"] = "Зелёная лампа с шарнирной стойкой и круглым основанием. Наклон плафона можно менять, чтобы направить свет на книгу или рабочую поверхность."
    };

    private static async Task FillDescriptionsAsync(MarketplaceContext db)
    {
        foreach (var (name, description) in Descriptions)
            await db.Products.Where(p => p.ProductName == name &&
                (p.Description == null || p.Description.Trim() == ""))
                .ExecuteUpdateAsync(set => set.SetProperty(p => p.Description, description));
    }
    internal static async Task InitializeAsync(MarketplaceContext db, IConfiguration config)
    {
        var c = db.Database.GetDbConnection();
        if (c.Database != "WONGG" || c.DataSource != @"localhost\SQLEXPRESS") return;
        await LocalDatabase.PrepareAsync(db, config.GetValue<bool>("ImportLegacyDatabase"));
        var creator = db.GetService<IRelationalDatabaseCreator>();
        if (await creator.ExistsAsync())
        {
            await FillDescriptionsAsync(db);
            return;
        }
        if (string.IsNullOrWhiteSpace(config["InitialAdmin:Password"]))
            throw new InvalidOperationException("Перед созданием WONGG задайте пароль администратора по инструкции в README.md.");
        await creator.CreateAsync();
        await using var tx = await db.Database.BeginTransactionAsync();
        await creator.CreateTablesAsync();
        var admin = new Role { RoleName = "Администратор" };
        db.Roles.AddRange(admin, new Role { RoleName = "Пользователь" });
        if (config["InitialAdmin:Login"] is { Length: > 0 } login &&
            config["InitialAdmin:Password"] is { Length: > 0 } password)
            db.Users.Add(new User { Login = login, PasswordHash = PasswordService.HashPassword(password),
                Role = admin, RegistrationDate = DateTime.Now });
        foreach (var name in new[] { "Оформлен", "В обработке", "Передан в доставку", "Готов к выдаче", "Получен", "Отменён" })
            db.OrderStatuses.Add(new OrderStatus { StatusName = name });
        db.DeliveryMethods.Add(new DeliveryMethod { MethodName = "Доставка" });
        await db.SaveChangesAsync();
        db.DeliveryMethods.Add(new DeliveryMethod { MethodName = "Самовывоз" });
        db.PickupPoints.Add(new PickupPoint { PointName = "Центральный", Address = "ул. Центральная, 10", IsActive = true });
        var office = new Category { CategoryName = "Канцтовары" };
        var tech = new Category { CategoryName = "Электроника" };
        var home = new Category { CategoryName = "Для дома" };
        void Add(Category category, string name, decimal price, int stock) =>
            db.Products.Add(new Product { Category = category, ProductName = name, Description = Descriptions[name], Price = price,
                StockQuantity = stock, IsAvailable = true, CreatedAt = DateTime.Now, PackageQuantity = 1 });
        Add(office, "Блокнот А5", 190, 25);
        Add(office, "Пенал", 410, 14);
        Add(tech, "Беспроводная мышь", 990, 12);
        Add(tech, "Наушники", 1490, 7);
        Add(home, "Кружка", 350, 16);
        Add(home, "Настольная лампа", 1250, 5);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}

