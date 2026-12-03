using System.ComponentModel.DataAnnotations;

namespace MyApi.Models.DTOs;

public sealed class CreateOrderDto
{
    [Required, StringLength(120)]
    public string FirstName { get; set; } = "";

    [StringLength(120)]
    public string? LastName { get; set; }

    [Required, RegularExpression(@"\+?[0-9]{10,15}")]
    public string Phone { get; set; } = "";

    [Required, MinLength(1), MaxLength(20)]
    public int[] ServiceIds { get; set; } = [];

    public Guid RequestId { get; set; }
}

public sealed record OrderDto(
    int Id, string CustomerName, string Phone, IReadOnlyList<int> ServiceIds,
    IReadOnlyList<string> ServiceNames, decimal TotalPrice, string Status, DateTime CreatedAt, DateTime UpdatedAt);

public sealed record UpdateOrderStatusDto([Required] string Status);
