using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HYS.Models;

public sealed class MaterialRecipe
{
    public int Id { get; set; }

    [Required]
    public int OutputItemId { get; set; }

    [ForeignKey(nameof(OutputItemId))]
    public Item? OutputItem { get; set; }

    [MaxLength(150)]
    public string? Name { get; set; }

    [Column(TypeName = "decimal(18,6)")]
    public decimal OutputQuantity { get; set; } = 1;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<MaterialRecipeLine> Lines { get; set; } = new List<MaterialRecipeLine>();
}

public sealed class MaterialRecipeLine
{
    public int Id { get; set; }

    [Required]
    public int RecipeId { get; set; }

    [ForeignKey(nameof(RecipeId))]
    public MaterialRecipe? Recipe { get; set; }

    [Required]
    public int ComponentItemId { get; set; }

    [ForeignKey(nameof(ComponentItemId))]
    public Item? ComponentItem { get; set; }

    [Column(TypeName = "decimal(18,6)")]
    public decimal Quantity { get; set; }

    [MaxLength(30)]
    public string Unit { get; set; } = "Adet";

    public int SortOrder { get; set; }
}
