using System.ComponentModel.DataAnnotations;

namespace MyApi.Models.DTOs;

public sealed class RegisterDto
{
    [Required, RegularExpression("@?[A-Za-z0-9_]{5,32}")]
    public string TgUsername { get; set; } = "";

    [Required, StringLength(72)]
    public string Password { get; set; } = "";
}
