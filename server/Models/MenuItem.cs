using System.ComponentModel.DataAnnotations;

namespace Restaurant.Models;

public sealed class MenuItem
{
    public int Id { get; set; }

    [MaxLength(80)]
    public string Name { get; set; } = "";

    [MaxLength(40)]
    public string Category { get; set; } = "";

    [MaxLength(400)]
    public string Description { get; set; } = "";

    public decimal Price { get; set; }

    [MaxLength(600)]
    public string ImageUrl { get; set; } = "";

    public bool IsAvailable { get; set; } = true;

    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedUtc { get; set; } = DateTimeOffset.UtcNow;
}
