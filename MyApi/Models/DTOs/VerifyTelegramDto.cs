using System.ComponentModel.DataAnnotations;

namespace MyApi.Models.DTOs;

public sealed class VerifyTelegramDto
{
    [Required, RegularExpression("[a-f0-9]{48}")]
    public string Challenge { get; set; } = "";

    [Required, RegularExpression("[0-9]{6}")]
    public string Code { get; set; } = "";
}
