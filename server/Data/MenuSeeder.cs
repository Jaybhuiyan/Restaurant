using Microsoft.EntityFrameworkCore;
using Restaurant.Models;

namespace Restaurant.Data;

public static class MenuSeeder
{
    private static readonly (string Name, string Category, string Description, decimal Price, string Photo)[] Items =
    [
        ("Tanzi's Smash Burger", "Mains", "Smashed beef, sharp cheddar, crisp lettuce, tomato, and house sauce.", 13.50m, "photo-1568901346375-23c9450c58cd"),
        ("Crispy Falafel Bowl", "Mains", "Herb falafel, warm grains, cucumber, tomato, and lemon tahini.", 12.00m, "photo-1547592180-85f173990554"),
        ("Pepperoni Pizza", "Mains", "Stone-baked dough, mozzarella, tomato, and spicy pepperoni.", 16.00m, "photo-1574071318508-1cdbab80d002"),
        ("Chicken Alfredo", "Mains", "Fettuccine tossed in creamy parmesan sauce with grilled chicken.", 17.50m, "photo-1473093295043-cdd812d0e601"),
        ("Grilled Salmon Plate", "Mains", "Grilled salmon with seasonal vegetables and herbed rice.", 21.00m, "photo-1467003909585-2f8a72700288"),
        ("Crispy Chicken Wings", "Mains", "Golden wings tossed in your choice of tangy or smoky sauce.", 15.00m, "photo-1527477396000-e27163b481c2"),
        ("Garden Market Salad", "Sides", "Seasonal greens, avocado, tomatoes, seeds, and citrus vinaigrette.", 10.50m, "photo-1512621776951-a57141f2eefd"),
        ("Truffle Parmesan Fries", "Sides", "Hand-cut fries finished with parmesan and a touch of truffle.", 7.00m, "photo-1573080496219-bb080dd4f877"),
        ("Roasted Tomato Soup", "Sides", "Slow-roasted tomatoes blended with basil and a swirl of cream.", 8.00m, "photo-1547592180-85f173990554"),
        ("Chocolate Fudge Cake", "Desserts", "Rich chocolate cake layered with silky fudge frosting.", 8.50m, "photo-1578985545062-69928b1d9587"),
        ("Classic Tiramisu", "Desserts", "Espresso-soaked sponge, mascarpone cream, and cocoa.", 8.00m, "photo-1571877227200-a0d98ea607e9"),
        ("Fresh Lemonade", "Drinks", "Freshly squeezed lemons, a hint of mint, and sparkling water.", 4.50m, "photo-1600271886742-f049cd451bba"),
        ("House Cold Brew", "Drinks", "Slow-steeped coffee served chilled over ice.", 5.00m, "photo-1517701604599-bb29b565090c")
    ];

    public static async Task SeedAsync(RestaurantDbContext db, CancellationToken cancellationToken = default)
    {
        if (await db.MenuItems.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        db.MenuItems.AddRange(Items.Select(item => new MenuItem
        {
            Name = item.Name,
            Category = item.Category,
            Description = item.Description,
            Price = item.Price,
            ImageUrl = $"https://images.unsplash.com/{item.Photo}?auto=format&fit=crop&w=960&q=82",
            CreatedUtc = now,
            UpdatedUtc = now
        }));

        await db.SaveChangesAsync(cancellationToken);
    }
}
