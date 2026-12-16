using System.Security.Claims;
using System.Text;
using Marketplace.API.Data;
using Marketplace.API.Endpoints;
using Marketplace.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    // Development keys never go into the repository.
    if (string.IsNullOrWhiteSpace(builder.Configuration["Jwt:Key"]))
        builder.Configuration["Jwt:Key"] = Convert.ToBase64String(
            System.Security.Cryptography.RandomNumberGenerator.GetBytes(64));
}

builder.Services.AddDbContext<MarketplaceContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<OrderService>();

string jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Не задан Jwt:Key в appsettings.json.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Введите JWT-токен в формате: Bearer ваш_токен"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapGet("/api/ready/wongg-reviews", () => Results.Ok("WONGG")).ExcludeFromDescription();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapCatalogEndpoints();
app.MapCustomerEndpoints();
app.MapAdminEndpoints();

// В SQL-файле тестовый администратор имеет временное значение PasswordHash.
// При первом запуске оно заменяется на PBKDF2-хеш пароля из appsettings.json.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MarketplaceContext>();
    if (app.Environment.IsDevelopment()) await DemoDatabase.InitializeAsync(db, app.Configuration);
    string? adminLogin = app.Configuration["InitialAdmin:Login"];
    string? adminPassword = app.Configuration["InitialAdmin:Password"];

    if (!string.IsNullOrWhiteSpace(adminLogin) && !string.IsNullOrWhiteSpace(adminPassword))
    {
        var admin = await db.Users.FirstOrDefaultAsync(x => x.Login == adminLogin);
        if (admin != null && admin.PasswordHash == "TEST_HASH_ADMIN_REPLACE_WITH_REAL_HASH")
        {
            admin.PasswordHash = PasswordService.HashPassword(adminPassword);
            await db.SaveChangesAsync();
        }
    }
}

app.Run();


