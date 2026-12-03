using System.ComponentModel.DataAnnotations;

namespace MyApi.Models;

public sealed class Service
{
    public int Id { get; set; }
    [Required, StringLength(150)]
    public string Name { get; set; } = "";
    [Range(typeof(decimal), "0.01", "9999999.99")]
    public decimal Price { get; set; }
    [StringLength(1000)]
    public string? Description { get; set; }
    [StringLength(120), RegularExpression(@"[a-zA-Z0-9_-]+\.(fbx|glb)")]
    public string? ModelFile { get; set; }
    [StringLength(120), RegularExpression(@"[a-zA-Z0-9_-]+\.(png|jpg|webp)")]
    public string? PreviewFile { get; set; }
}
