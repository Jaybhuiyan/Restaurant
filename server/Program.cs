using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Restaurant.Contracts;
using Restaurant.Data;
using Restaurant.Models;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("RestaurantDb")
    ?? throw new InvalidOperationException("Set the ConnectionStrings:RestaurantDb configuration value.");

builder.Services.AddDbContext<RestaurantDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "TanzisRestaurant.Manager";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("manager-login", limiter =>
    {
        limiter.PermitLimit = 5;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });
});

var managerUsername = builder.Configuration["Manager:Username"]?.Trim();
if (string.IsNullOrWhiteSpace(managerUsername))
{
    managerUsername = "manager";
}

var configuredManagerPassword = builder.Configuration["Manager:Password"];
var passwordHasher = new PasswordHasher<string>();
var managerPasswordHash = string.IsNullOrWhiteSpace(configuredManagerPassword)
    ? null
    : passwordHasher.HashPassword(managerUsername, configuredManagerPassword);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
    app.UseHsts();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<RestaurantDbContext>();
    await db.Database.MigrateAsync();
    await MenuSeeder.SeedAsync(db);
}

app.MapGet("/api/menu", async (RestaurantDbContext db, CancellationToken cancellationToken) =>
{
    var items = await db.MenuItems
        .AsNoTracking()
        .Where(item => item.IsAvailable)
        .OrderBy(item => item.Category)
        .ThenBy(item => item.Name)
        .Select(item => new MenuItemResponse(
            item.Id,
            item.Name,
            item.Category,
            item.Description,
            item.Price,
            item.ImageUrl,
            item.IsAvailable,
            item.UpdatedUtc))
        .ToListAsync(cancellationToken);

    return Results.Ok(items);
});

app.MapPost("/api/orders", async (
    CreateOrderRequest request,
    RestaurantDbContext db,
    CancellationToken cancellationToken) =>
{
    var errors = Validate(request);
    if (errors is not null)
    {
        return Results.ValidationProblem(errors);
    }

    foreach (var line in request.Items)
    {
        var lineErrors = Validate(line);
        if (lineErrors is not null)
        {
            foreach (var (field, messages) in lineErrors)
            {
                errors ??= new Dictionary<string, string[]>();
                errors[$"Items.{field}"] = messages;
            }
        }
    }

    if (errors is not null)
    {
        return Results.ValidationProblem(errors);
    }

    if (request.Fulfillment == "Delivery" && string.IsNullOrWhiteSpace(request.Address))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            [nameof(request.Address)] = ["Enter a delivery address."]
        });
    }

    var quantities = request.Items
        .GroupBy(line => line.MenuItemId)
        .Select(group => new { MenuItemId = group.Key, Quantity = group.Sum(line => line.Quantity) })
        .ToArray();

    if (quantities.Any(line => line.Quantity > 20))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            [nameof(request.Items)] = ["The quantity for each menu item cannot exceed 20."]
        });
    }

    var itemIds = quantities.Select(line => line.MenuItemId).ToArray();
    var menuItems = await db.MenuItems
        .Where(item => itemIds.Contains(item.Id) && item.IsAvailable)
        .ToDictionaryAsync(item => item.Id, cancellationToken);

    if (menuItems.Count != itemIds.Length)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            [nameof(request.Items)] = ["One or more selected items are no longer available."]
        });
    }

    var orderId = Guid.NewGuid();
    var order = new CustomerOrder
    {
        Id = orderId,
        OrderNumber = $"TZ-{DateTime.UtcNow:yyMMdd}-{orderId.ToString("N")[..6].ToUpperInvariant()}",
        CustomerName = request.CustomerName.Trim(),
        Phone = request.Phone.Trim(),
        Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
        Fulfillment = request.Fulfillment,
        Address = request.Fulfillment == "Delivery" ? request.Address?.Trim() : null,
        Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
        Status = OrderStatus.Received
    };

    foreach (var selection in quantities)
    {
        var menuItem = menuItems[selection.MenuItemId];
        order.Items.Add(new OrderLine
        {
            MenuItemId = menuItem.Id,
            ItemName = menuItem.Name,
            UnitPrice = menuItem.Price,
            Quantity = selection.Quantity
        });
        order.TotalAmount += menuItem.Price * selection.Quantity;
    }

    db.Orders.Add(order);
    await db.SaveChangesAsync(cancellationToken);

    return Results.Created($"/api/orders/{order.OrderNumber}", new
    {
        order.OrderNumber,
        order.TotalAmount,
        Status = order.Status.ToString()
    });
});

app.MapPost("/api/manager/login", async (
    ManagerLoginRequest request,
    HttpContext context) =>
{
    var errors = Validate(request);
    if (errors is not null)
    {
        return Results.ValidationProblem(errors);
    }

    if (managerPasswordHash is null)
    {
        return Results.Problem(
            detail: "Manager login is not configured. Set Manager:Password with .NET User Secrets.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    var passwordMatches = string.Equals(request.Username, managerUsername, StringComparison.OrdinalIgnoreCase)
        && passwordHasher.VerifyHashedPassword(managerUsername, managerPasswordHash, request.Password)
            != PasswordVerificationResult.Failed;

    if (!passwordMatches)
    {
        return Results.Problem(
            detail: "The username or password is incorrect.",
            statusCode: StatusCodes.Status401Unauthorized);
    }

    var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Name, managerUsername),
            new Claim(ClaimTypes.Role, "Manager")
        ],
        CookieAuthenticationDefaults.AuthenticationScheme);

    await context.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(identity),
        new AuthenticationProperties { IsPersistent = request.RememberMe });

    return Results.Ok(new { Username = managerUsername });
}).RequireRateLimiting("manager-login");

var managerApi = app.MapGroup("/api/manager").RequireAuthorization();

managerApi.MapGet("/session", (ClaimsPrincipal user) =>
    user.Identity?.IsAuthenticated == true
        ? Results.Ok(new { Authenticated = true, Username = user.Identity.Name })
        : Results.Ok(new { Authenticated = false, Username = (string?)null }))
    .AllowAnonymous();

managerApi.MapPost("/logout", async (HttpContext context) =>
{
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.NoContent();
});

managerApi.MapGet("/menu", async (RestaurantDbContext db, CancellationToken cancellationToken) =>
{
    var items = await db.MenuItems
        .AsNoTracking()
        .OrderBy(item => item.Category)
        .ThenBy(item => item.Name)
        .Select(item => new MenuItemResponse(
            item.Id,
            item.Name,
            item.Category,
            item.Description,
            item.Price,
            item.ImageUrl,
            item.IsAvailable,
            item.UpdatedUtc))
        .ToListAsync(cancellationToken);

    return Results.Ok(items);
});

managerApi.MapPost("/menu", async (
    MenuItemRequest request,
    RestaurantDbContext db,
    CancellationToken cancellationToken) =>
{
    var errors = Validate(request);
    if (errors is not null)
    {
        return Results.ValidationProblem(errors);
    }

    if (!IsHttpsUrl(request.ImageUrl))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            [nameof(request.ImageUrl)] = ["Use a valid HTTPS image URL."]
        });
    }

    var item = new MenuItem
    {
        Name = request.Name.Trim(),
        Category = request.Category.Trim(),
        Description = request.Description.Trim(),
        Price = request.Price,
        ImageUrl = request.ImageUrl.Trim(),
        IsAvailable = request.IsAvailable
    };

    db.MenuItems.Add(item);
    await db.SaveChangesAsync(cancellationToken);
    return Results.Created($"/api/manager/menu/{item.Id}", MenuItemResponse.From(item));
});

managerApi.MapPut("/menu/{id:int}", async (
    int id,
    MenuItemRequest request,
    RestaurantDbContext db,
    CancellationToken cancellationToken) =>
{
    var errors = Validate(request);
    if (errors is not null)
    {
        return Results.ValidationProblem(errors);
    }

    if (!IsHttpsUrl(request.ImageUrl))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            [nameof(request.ImageUrl)] = ["Use a valid HTTPS image URL."]
        });
    }

    var item = await db.MenuItems.FindAsync([id], cancellationToken);
    if (item is null)
    {
        return Results.NotFound();
    }

    item.Name = request.Name.Trim();
    item.Category = request.Category.Trim();
    item.Description = request.Description.Trim();
    item.Price = request.Price;
    item.ImageUrl = request.ImageUrl.Trim();
    item.IsAvailable = request.IsAvailable;
    item.UpdatedUtc = DateTimeOffset.UtcNow;

    await db.SaveChangesAsync(cancellationToken);
    return Results.Ok(MenuItemResponse.From(item));
});

managerApi.MapDelete("/menu/{id:int}", async (
    int id,
    RestaurantDbContext db,
    CancellationToken cancellationToken) =>
{
    var item = await db.MenuItems.FindAsync([id], cancellationToken);
    if (item is null)
    {
        return Results.NotFound();
    }

    item.IsAvailable = false;
    item.UpdatedUtc = DateTimeOffset.UtcNow;
    await db.SaveChangesAsync(cancellationToken);
    return Results.NoContent();
});

managerApi.MapGet("/orders", async (RestaurantDbContext db, CancellationToken cancellationToken) =>
{
    var orders = await db.Orders
        .AsNoTracking()
        .Include(order => order.Items)
        .OrderByDescending(order => order.CreatedUtc)
        .Take(100)
        .Select(order => new
        {
            order.Id,
            order.OrderNumber,
            order.CustomerName,
            order.Phone,
            order.Email,
            order.Fulfillment,
            order.Address,
            order.Notes,
            Status = order.Status.ToString(),
            order.TotalAmount,
            order.CreatedUtc,
            Items = order.Items.Select(line => new
            {
                line.ItemName,
                line.UnitPrice,
                line.Quantity
            })
        })
        .ToListAsync(cancellationToken);

    return Results.Ok(orders);
});

managerApi.MapPatch("/orders/{id:guid}/status", async (
    Guid id,
    UpdateOrderStatusRequest request,
    RestaurantDbContext db,
    CancellationToken cancellationToken) =>
{
    var errors = Validate(request);
    if (errors is not null)
    {
        return Results.ValidationProblem(errors);
    }

    if (!Enum.TryParse<OrderStatus>(request.Status, ignoreCase: true, out var status)
        || !Enum.IsDefined(status))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            [nameof(request.Status)] = ["Choose a valid order status."]
        });
    }

    var order = await db.Orders.FindAsync([id], cancellationToken);
    if (order is null)
    {
        return Results.NotFound();
    }

    order.Status = status;
    await db.SaveChangesAsync(cancellationToken);
    return Results.Ok(new { order.OrderNumber, Status = order.Status.ToString() });
});

app.Run();

static Dictionary<string, string[]>? Validate(object model)
{
    var results = new List<ValidationResult>();
    if (Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true))
    {
        return null;
    }

    var errors = new Dictionary<string, List<string>>(StringComparer.Ordinal);
    foreach (var result in results)
    {
        foreach (var member in result.MemberNames.DefaultIfEmpty(string.Empty))
        {
            if (!errors.TryGetValue(member, out var messages))
            {
                messages = [];
                errors.Add(member, messages);
            }

            messages.Add(result.ErrorMessage ?? "The value is invalid.");
        }
    }

    return errors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray(), StringComparer.Ordinal);
}

static bool IsHttpsUrl(string value) =>
    Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;
