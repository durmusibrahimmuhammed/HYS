using HYS.Data;
using HYS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HYS.Controllers;

[ApiController]
[Route("api/material-scopes")]
public sealed class MaterialScopesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<MaterialScope>>> GetAll(CancellationToken cancellationToken) =>
        await db.MaterialScopes.OrderBy(scope => scope.Code).ToListAsync(cancellationToken);

    [HttpPost]
    public async Task<ActionResult<MaterialScope>> Create(
        [FromBody] SaveMaterialScopeRequest request,
        CancellationToken cancellationToken)
    {
        var (code, name, error) = Validate(request);
        if (error is not null) return BadRequest(error);
        if (await db.MaterialScopes.AnyAsync(scope => scope.Code == code, cancellationToken))
            return Conflict("Bu kapsam kodu zaten kullanılıyor.");

        var scope = new MaterialScope { Code = code!, Name = name!, IsActive = request.IsActive };
        db.MaterialScopes.Add(scope);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetAll), new { }, scope);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] SaveMaterialScopeRequest request,
        CancellationToken cancellationToken)
    {
        var scope = await db.MaterialScopes.FindAsync([id], cancellationToken);
        if (scope is null) return NotFound("Kapsam bulunamadı.");

        var (code, name, error) = Validate(request);
        if (error is not null) return BadRequest(error);
        if (await db.MaterialScopes.AnyAsync(
                item => item.Id != id && item.Code == code,
                cancellationToken))
            return Conflict("Bu kapsam kodu zaten kullanılıyor.");

        scope.Code = code!;
        scope.Name = name!;
        scope.IsActive = request.IsActive;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(scope);
    }

    private static (string? Code, string? Name, string? Error) Validate(SaveMaterialScopeRequest request)
    {
        var code = request.Code?.Trim();
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(code)) return (null, null, "Kod zorunludur.");
        if (code.Length > 40) return (null, null, "Kod en fazla 40 karakter olabilir.");
        if (string.IsNullOrWhiteSpace(name)) return (null, null, "Tanım zorunludur.");
        if (name.Length > 150) return (null, null, "Tanım en fazla 150 karakter olabilir.");
        return (code, name, null);
    }
}

public sealed record SaveMaterialScopeRequest(string? Code, string? Name, bool IsActive);
