using System.ComponentModel.DataAnnotations;

namespace HYS.Models;

public sealed class MaterialType
{
    public int Id { get; set; }

    [Required, MaxLength(40)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    [Required, MaxLength(40)]
    public string TypeCode { get; set; } = string.Empty;
}
