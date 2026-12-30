namespace Restaurant.Models;

public enum OrderStatus
{
    Received,
    Confirmed,
    Preparing,
    Ready,
    Completed,
    Cancelled
}

public sealed class CustomerOrder
{
    public Guid Id { get; set; }

    public string OrderNumber { get; set; } = "";

    public string CustomerName { get; set; } = "";

    public string Phone { get; set; } = "";

    public string? Email { get; set; }

    public string Fulfillment { get; set; } = "Pickup";

    public string? Address { get; set; }

    public string? Notes { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Received;

    public decimal TotalAmount { get; set; }

    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;

    public List<OrderLine> Items { get; set; } = [];
}

public sealed class OrderLine
{
    public int Id { get; set; }

    public Guid CustomerOrderId { get; set; }

    public CustomerOrder CustomerOrder { get; set; } = null!;

    public int? MenuItemId { get; set; }

    public MenuItem? MenuItem { get; set; }

    public string ItemName { get; set; } = "";

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }
}
