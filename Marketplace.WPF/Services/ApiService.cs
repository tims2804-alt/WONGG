using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using Marketplace.WPF.Models;

namespace Marketplace.WPF.Services;

public class ApiService
{
    private readonly HttpClient _http;
    private string? _token;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public ApiService(string baseUrl)
    {
        // Для локальной учебной разработки разрешается сертификат localhost.
        // Для реального сервера проверку сертификата отключать нельзя.
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (request, certificate, chain, errors) =>
                request?.RequestUri?.IsLoopback == true || errors == System.Net.Security.SslPolicyErrors.None
        };
        _http = new HttpClient(handler) { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(30) };
    }

    public void SetToken(string? token) => _token = token;

    private HttpRequestMessage CreateRequest(HttpMethod method, string url, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (!string.IsNullOrWhiteSpace(_token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        if (body != null)
            request.Content = JsonContent.Create(body, options: JsonOptions);
        return request;
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string url, object? body = null)
    {
        using var request = CreateRequest(method, url, body);
        using var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            throw await CreateApiException(response);

        if (response.StatusCode == HttpStatusCode.NoContent)
            return default!;

        var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        return result!;
    }

    private async Task SendAsync(HttpMethod method, string url, object? body = null)
    {
        using var request = CreateRequest(method, url, body);
        using var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            throw await CreateApiException(response);
    }

    private static async Task<Exception> CreateApiException(HttpResponseMessage response)
    {
        string message = $"Ошибка API: {(int)response.StatusCode} {response.ReasonPhrase}";
        try
        {
            string content = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(content);
            if (document.RootElement.TryGetProperty("message", out var errorMessage))
                message = errorMessage.GetString() ?? message;
            else if (document.RootElement.TryGetProperty("title", out var title))
                message = title.GetString() ?? message;
        }
        catch { }
        return new InvalidOperationException(message);
    }

    private static string BuildQuery(Dictionary<string, string?> values)
    {
        var parts = values.Where(x => !string.IsNullOrWhiteSpace(x.Value))
            .Select(x => $"{Uri.EscapeDataString(x.Key)}={Uri.EscapeDataString(x.Value!)}");
        string query = string.Join("&", parts);
        return query.Length == 0 ? "" : "?" + query;
    }

    public Task<AuthResponse> LoginAsync(string login, string password) =>
        SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/login", new LoginRequest(login, password));

    public Task<AuthResponse> RegisterAsync(string login, string password, string confirmPassword) =>
        SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/register", new RegisterRequest(login, password, confirmPassword));

    public Task<List<CategoryDto>> GetCategoriesAsync() => SendAsync<List<CategoryDto>>(HttpMethod.Get, "api/categories");

    public Task<List<ProductDto>> GetProductsAsync(string? search = null, int? categoryId = null, decimal? minPrice = null, decimal? maxPrice = null, bool availableOnly = false)
    {
        var values = new Dictionary<string, string?>
        {
            ["search"] = search,
            ["categoryId"] = categoryId?.ToString(CultureInfo.InvariantCulture),
            ["minPrice"] = minPrice?.ToString(CultureInfo.InvariantCulture),
            ["maxPrice"] = maxPrice?.ToString(CultureInfo.InvariantCulture),
            ["availableOnly"] = availableOnly ? "true" : null
        };
        return SendAsync<List<ProductDto>>(HttpMethod.Get, "api/products" + BuildQuery(values));
    }

    public Task<ProductDto> GetProductAsync(int id) => SendAsync<ProductDto>(HttpMethod.Get, $"api/products/{id}");
    public Task<List<ReviewDto>> GetReviewsAsync(int productId) => SendAsync<List<ReviewDto>>(HttpMethod.Get, $"api/products/{productId}/reviews");
    public Task<CartResponse> GetCartAsync() => SendAsync<CartResponse>(HttpMethod.Get, "api/cart");
    public Task AddCartItemAsync(int productId, int quantity) => SendAsync(HttpMethod.Post, "api/cart/items", new CartItemRequest(productId, quantity));
    public Task UpdateCartItemAsync(int itemId, int quantity) => SendAsync(HttpMethod.Put, $"api/cart/items/{itemId}", new CartQuantityRequest(quantity));
    public Task RemoveCartItemAsync(int itemId) => SendAsync(HttpMethod.Delete, $"api/cart/items/{itemId}");
    public Task<List<FavoriteDto>> GetFavoritesAsync() => SendAsync<List<FavoriteDto>>(HttpMethod.Get, "api/favorites");
    public Task AddFavoriteAsync(int productId) => SendAsync(HttpMethod.Post, $"api/favorites/{productId}");
    public Task RemoveFavoriteAsync(int productId) => SendAsync(HttpMethod.Delete, $"api/favorites/{productId}");
    public Task MoveFavoriteToCartAsync(int productId) => SendAsync(HttpMethod.Post, $"api/favorites/{productId}/to-cart");
    public Task AddReviewAsync(int productId, int rating, string? text) => SendAsync(HttpMethod.Post, $"api/products/{productId}/reviews", new ReviewRequest(rating, text));
    public Task<OrderCreateResponse> BuyNowAsync(BuyNowRequest request) => SendAsync<OrderCreateResponse>(HttpMethod.Post, "api/orders/buy-now", request);
    public Task<OrderCreateResponse> CheckoutCartAsync(CheckoutRequest request) => SendAsync<OrderCreateResponse>(HttpMethod.Post, "api/orders/from-cart", request);
    public Task<List<OrderDto>> GetOrdersAsync(string sort = "new") => SendAsync<List<OrderDto>>(HttpMethod.Get, "api/orders?sort=" + sort);
    public Task<OrderDto> GetOrderAsync(int id) => SendAsync<OrderDto>(HttpMethod.Get, $"api/orders/{id}");
    public Task CancelOrderAsync(int id) => SendAsync(HttpMethod.Post, $"api/orders/{id}/cancel");
    public Task<List<PickupPointDto>> GetPickupPointsAsync() => SendAsync<List<PickupPointDto>>(HttpMethod.Get, "api/pickup-points");
    public Task<List<DeliveryMethodDto>> GetDeliveryMethodsAsync() => SendAsync<List<DeliveryMethodDto>>(HttpMethod.Get, "api/delivery-methods");

    public Task<List<ProductDto>> GetAdminProductsAsync() => GetProductsAsync();
    public async Task<int> CreateProductAsync(ProductRequest request) => (await SendAsync<CreatedProductResponse>(HttpMethod.Post, "api/admin/products", request)).ProductId;
    public Task UpdateProductAsync(int id, ProductRequest request) => SendAsync(HttpMethod.Put, $"api/admin/products/{id}", request);
    public Task DisableProductAsync(int id) => SendAsync(HttpMethod.Delete, $"api/admin/products/{id}");

    public async Task UploadProductImageAsync(int id, string filePath)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"api/admin/products/{id}/image");
        if (!string.IsNullOrWhiteSpace(_token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        using var form = new MultipartFormDataContent();
        await using var file = File.OpenRead(filePath);
        var streamContent = new StreamContent(file);
        streamContent.Headers.ContentType = new MediaTypeHeaderValue(GetMimeType(filePath));
        form.Add(streamContent, "file", Path.GetFileName(filePath));
        request.Content = form;
        using var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode) throw await CreateApiException(response);
    }

    private static string GetMimeType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".png" => "image/png", ".webp" => "image/webp", _ => "image/jpeg"
    };

    public Task<List<CategoryDto>> GetAdminCategoriesAsync() => SendAsync<List<CategoryDto>>(HttpMethod.Get, "api/categories");
    public Task CreateCategoryAsync(CategoryRequest request) => SendAsync(HttpMethod.Post, "api/admin/categories", request);
    public Task UpdateCategoryAsync(int id, CategoryRequest request) => SendAsync(HttpMethod.Put, $"api/admin/categories/{id}", request);
    public Task DeleteCategoryAsync(int id) => SendAsync(HttpMethod.Delete, $"api/admin/categories/{id}");
    public Task<List<PickupPointDto>> GetAdminPickupPointsAsync() => SendAsync<List<PickupPointDto>>(HttpMethod.Get, "api/admin/pickup-points");
    public Task CreatePickupPointAsync(PickupPointRequest request) => SendAsync(HttpMethod.Post, "api/admin/pickup-points", request);
    public Task UpdatePickupPointAsync(int id, PickupPointRequest request) => SendAsync(HttpMethod.Put, $"api/admin/pickup-points/{id}", request);
    public Task DeletePickupPointAsync(int id) => SendAsync(HttpMethod.Delete, $"api/admin/pickup-points/{id}");
    public Task<List<OrderStatusDto>> GetStatusesAsync() => SendAsync<List<OrderStatusDto>>(HttpMethod.Get, "api/admin/statuses");
    public Task<List<AdminOrderDto>> GetAdminOrdersAsync() => SendAsync<List<AdminOrderDto>>(HttpMethod.Get, "api/admin/orders");
    public Task UpdateOrderStatusAsync(int orderId, int statusId) => SendAsync(HttpMethod.Put, $"api/admin/orders/{orderId}/status", new OrderStatusRequest(statusId));
    public Task<List<AdminReviewDto>> GetAdminReviewsAsync() => SendAsync<List<AdminReviewDto>>(HttpMethod.Get, "api/admin/reviews");
    public Task DeleteReviewAsync(int id) => SendAsync(HttpMethod.Delete, $"api/admin/reviews/{id}");

    public async Task<BitmapImage?> LoadImageAsync(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath)) return null;
        string relative = imagePath.Replace('\\', '/').TrimStart('/');
        try
        {
            using var response = await _http.GetAsync(relative);
            if (!response.IsSuccessStatusCode) return null;
            byte[] bytes = await response.Content.ReadAsByteArrayAsync();
            using var stream = new MemoryStream(bytes);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch { return null; }
    }
}
