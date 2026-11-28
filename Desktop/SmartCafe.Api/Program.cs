using SmartCafe.Core.Data;
using SmartCafe.Core.Logic;
using SmartCafe.Core.Models;

var builder = WebApplication.CreateBuilder(args);

var connStr = builder.Configuration.GetConnectionString("SmartCafeDb")
    ?? DbConnectionFactory.DefaultConnectionString;

builder.Services.AddSingleton(new DbConnectionFactory(connStr));
builder.Services.AddScoped<KategoriRepository>();
builder.Services.AddScoped<MenuRepository>();
builder.Services.AddScoped<PesananRepository>();
builder.Services.AddScoped<TransaksiRepository>();
builder.Services.AddScoped<MenuService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<PosService>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader());
});

builder.WebHost.UseUrls("http://0.0.0.0:5150");

var app = builder.Build();
app.UseCors();

app.MapGet("/api/health", async (DbConnectionFactory factory) =>
{
    try
    {
        await using var conn = factory.CreateConnection();
        await conn.OpenAsync();
        return Results.Ok(new
        {
            status = "ok",
            database = conn.Database,
            timestamp = DateTime.Now
        });
    }
    catch (Exception ex)
    {
        return Results.Problem($"Database connection failed: {ex.Message}", statusCode: 500);
    }
});

app.MapGet("/api/categories", async (MenuService menuService) =>
{
    var categories = await menuService.GetCategoriesAsync();
    return Results.Ok(categories);
});

app.MapGet("/api/menus", async (
    string? keyword,
    string? idKategori,
    bool? onlyAvailable,
    MenuService menuService) =>
{
    var menus = await menuService.GetMenusAsync(keyword, idKategori, onlyAvailable ?? false);
    return Results.Ok(menus);
});

app.MapGet("/api/orders/{idPesanan}", async (string idPesanan, OrderService orderService) =>
{
    var order = await orderService.GetOrderWithDetailsAsync(idPesanan);
    return order is null
        ? Results.NotFound(new { message = $"Pesanan '{idPesanan}' tidak ditemukan." })
        : Results.Ok(order);
});

app.MapPost("/api/orders", async (CreateOrderRequest request, OrderService orderService) =>
{
    try
    {
        var created = await orderService.PlaceOrderAsync(request);
        return Results.Created($"/api/orders/{created.IdPesanan}", created);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
});

app.Run();
