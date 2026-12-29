using HYS.Data;
using HYS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HYS.Controllers;

[ApiController]
[Route("api/material-types")]
public sealed class MaterialTypesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<MaterialType>>> GetAll(CancellationToken cancellationToken) =>
        await db.MaterialTypes.OrderBy(item => item.Code).ToListAsync(cancellationToken);

    [HttpPost]
    public async Task<ActionResult<MaterialType>> Create(
        [FromBody] SaveMaterialTypeRequest request,
        CancellationToken cancellationToken)
    {
        var (code, name, typeCode, error) = Validate(request);
        if (error is not null) return BadRequest(error);
        if (await db.MaterialTypes.AnyAsync(item => item.Code == code, cancellationToken))
            return Conflict("Bu malzeme türü kodu zaten kullanılıyor.");

        var materialType = new MaterialType
        {
            Code = code!,
            Name = name!,
            IsActive = request.IsActive,
            TypeCode = typeCode!,
        };
        db.MaterialTypes.Add(materialType);
        await db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetAll), new { }, materialType);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] SaveMaterialTypeRequest request,
        CancellationToken cancellationToken)
    {
        var materialType = await db.MaterialTypes.FindAsync([id], cancellationToken);
        if (materialType is null) return NotFound("Malzeme türü bulunamadı.");

        var (code, name, typeCode, error) = Validate(request);
        if (error is not null) return BadRequest(error);
        if (await db.MaterialTypes.AnyAsync(
                item => item.Id != id && item.Code == code,
                cancellationToken))
            return Conflict("Bu malzeme türü kodu zaten kullanılıyor.");

        materialType.Code = code!;
        materialType.Name = name!;
        materialType.IsActive = request.IsActive;
        materialType.TypeCode = typeCode!;
        await db.SaveChangesAsync(cancellationToken);

        return Ok(materialType);
    }

    private static (string? Code, string? Name, string? TypeCode, string? Error) Validate(
        SaveMaterialTypeRequest request)
    {
        var code = request.Code?.Trim();
        var name = request.Name?.Trim();
        var typeCode = request.TypeCode?.Trim();
        if (string.IsNullOrWhiteSpace(code)) return (null, null, null, "Kod zorunludur.");
        if (code.Length > 40) return (null, null, null, "Kod en fazla 40 karakter olabilir.");
        if (string.IsNullOrWhiteSpace(name)) return (null, null, null, "Tanım zorunludur.");
        if (name.Length > 150) return (null, null, null, "Tanım en fazla 150 karakter olabilir.");
        if (string.IsNullOrWhiteSpace(typeCode)) return (null, null, null, "Tipkodu zorunludur.");
        if (typeCode.Length > 40) return (null, null, null, "Tipkodu en fazla 40 karakter olabilir.");
        return (code, name, typeCode, null);
    }
}

public sealed record SaveMaterialTypeRequest(string? Code, string? Name, bool IsActive, string? TypeCode);
