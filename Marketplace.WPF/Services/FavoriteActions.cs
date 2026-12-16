using Marketplace.WPF.Models;
using System.Threading;

namespace Marketplace.WPF.Services;

internal static class FavoriteActions
{
    // Do not reload the list halfway through a pending change.
    private static readonly SemaphoreSlim Gate = new(1, 1);

    internal static async Task<List<ProductDto>> ReadAsync()
    {
        if (Session.CurrentUser == null) return new();
        await Gate.WaitAsync();
        try
        {
            var list = (await App.Api.GetFavoritesAsync()).Select(f => f.Product).ToList();
            foreach (var item in list) item.IsFavorite = true;
            return list;
        }
        finally { Gate.Release(); }
    }

    internal static async Task ChangeAsync(ProductDto item, bool moveToCart = false)
    {
        var user = Session.CurrentUser;
        await Gate.WaitAsync();
        try
        {
            if (user == null || user != Session.CurrentUser) return;
            if (moveToCart) await App.Api.MoveFavoriteToCartAsync(item.ProductId);
            else if (item.IsFavorite) await App.Api.RemoveFavoriteAsync(item.ProductId);
            else await App.Api.AddFavoriteAsync(item.ProductId);
            item.IsFavorite = !moveToCart && !item.IsFavorite;
        }
        finally { Gate.Release(); }
    }
}
