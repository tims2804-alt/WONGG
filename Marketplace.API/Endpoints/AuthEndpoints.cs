using Marketplace.API.Data;
using Marketplace.API.DTOs;
using Marketplace.API.Models;
using Marketplace.API.Services;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.API.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Авторизация");

        group.MapPost("/register", async (
            RegisterRequest request,
            MarketplaceContext db,
            TokenService tokenService) =>
        {
            if (string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrWhiteSpace(request.Password))
                return Results.BadRequest(new { message = "Введите логин и пароль." });

            if (request.Login.Length > 50)
                return Results.BadRequest(new { message = "Логин не должен превышать 50 символов." });

            if (request.Password.Length < 6)
                return Results.BadRequest(new { message = "Пароль должен содержать минимум 6 символов." });

            if (request.Password != request.ConfirmPassword)
                return Results.BadRequest(new { message = "Пароли не совпадают." });

            bool loginExists = await db.Users.AnyAsync(x => x.Login == request.Login.Trim());
            if (loginExists)
                return Results.Conflict(new { message = "Пользователь с таким логином уже существует." });

            var role = await db.Roles.FirstOrDefaultAsync(x => x.RoleName == "Пользователь");
            if (role == null)
                return Results.Problem("В таблице Roles отсутствует роль «Пользователь».");

            var user = new User
            {
                Login = request.Login.Trim(),
                PasswordHash = PasswordService.HashPassword(request.Password),
                RoleId = role.RoleId,
                RegistrationDate = DateTime.Now
            };

            db.Users.Add(user);
            await db.SaveChangesAsync();

            db.Carts.Add(new Cart
            {
                UserId = user.UserId,
                CreatedAt = DateTime.Now
            });
            await db.SaveChangesAsync();

            user.Role = role;
            string token = tokenService.CreateToken(user);

            return Results.Ok(new
            {
                message = "Регистрация прошла успешно.",
                token,
                user = new { user.UserId, user.Login, Role = role.RoleName }
            });
        });

        group.MapPost("/login", async (
            LoginRequest request,
            MarketplaceContext db,
            TokenService tokenService) =>
        {
            var user = await db.Users
                .Include(x => x.Role)
                .FirstOrDefaultAsync(x => x.Login == request.Login.Trim());

            if (user == null || !PasswordService.VerifyPassword(request.Password, user.PasswordHash, out bool needsRehash))
                return Results.Unauthorized();

            if (needsRehash)
            {
                user.PasswordHash = PasswordService.HashPassword(request.Password);
                await db.SaveChangesAsync();
            }

            string token = tokenService.CreateToken(user);

            return Results.Ok(new
            {
                message = "Вход выполнен.",
                token,
                user = new { user.UserId, user.Login, Role = user.Role.RoleName }
            });
        });
    }
}
