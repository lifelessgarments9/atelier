namespace MyApi.Models;

public sealed class Order
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public User? User { get; set; }
    public Guid? RequestId { get; set; }
    public string CustomerName { get; set; } = "";
    public string TgUsername { get; set; } = "";
    public string Phone { get; set; } = "";
    public List<int> ServiceIds { get; set; } = [];
    public List<string> ServiceNames { get; set; } = [];
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = "New";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
