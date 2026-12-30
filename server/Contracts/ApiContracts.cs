using System.ComponentModel.DataAnnotations;
using Restaurant.Models;

namespace Restaurant.Contracts;

public sealed record MenuItemRequest(
    [property: Required, StringLength(80, MinimumLength = 2)] string Name,
    [property: Required, StringLength(40, MinimumLength = 2)] string Category,
    [property: Required, StringLength(400, MinimumLength = 5)] string Description,
    [property: Range(typeof(decimal), "0.01", "1000.00")] decimal Price,
    [property: Required, StringLength(600)] string ImageUrl,
    bool IsAvailable = true);

public sealed record ManagerLoginRequest(
    [property: Required, StringLength(80)] string Username,
    [property: Required, StringLength(200)] string Password,
    bool RememberMe = false);

public sealed record CreateOrderRequest(
    [property: Required, StringLength(100, MinimumLength = 2)] string CustomerName,
    [property: Required, Phone, StringLength(30)] string Phone,
    [property: EmailAddress, StringLength(254)] string? Email,
    [property: Required, RegularExpression("^(Pickup|Delivery)$")] string Fulfillment,
    [property: StringLength(300)] string? Address,
    [property: StringLength(1000)] string? Notes,
    [property: Required, MinLength(1), MaxLength(25)] List<CreateOrderLineRequest> Items);

public sealed record CreateOrderLineRequest(
    [property: Range(1, int.MaxValue)] int MenuItemId,
    [property: Range(1, 20)] int Quantity);

public sealed record UpdateOrderStatusRequest(
    [property: Required, StringLength(24)] string Status);

public sealed record MenuItemResponse(
    int Id,
    string Name,
    string Category,
    string Description,
    decimal Price,
    string ImageUrl,
    bool IsAvailable,
    DateTimeOffset UpdatedUtc)
{
    public static MenuItemResponse From(MenuItem item) =>
        new(item.Id, item.Name, item.Category, item.Description, item.Price, item.ImageUrl, item.IsAvailable, item.UpdatedUtc);
}
