using HYS.Data;
using HYS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HYS.Controllers;

[ApiController]
[Route("api/material-groups")]
public sealed class MaterialGroupsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<MaterialGroupDto>>> GetAll(CancellationToken cancellationToken) =>
        await db.MaterialGroups
            .OrderBy(group => group.Code)
            .Select(group => new MaterialGroupDto(
                group.Id,
                group.Code,
                group.Name,
                group.IsActive,
                group.MaterialScopeId,
                group.MaterialScope.Code,
                group.MaterialScope.Name))
            .ToListAsync(cancellationToken);

    [HttpPost]
    public async Task<ActionResult<MaterialGroupDto>> Create(
        [FromBody] SaveMaterialGroupRequest request,
        CancellationToken cancellationToken)
    {
        var (code, name, error) = Validate(request);
        if (error is not null) return BadRequest(error);
        if (!await IsActiveScopeAsync(request.MaterialScopeId, cancellationToken))
            return BadRequest("Aktif bir kapsam seçin.");
        if (await db.MaterialGroups.AnyAsync(
                group => group.MaterialScopeId == request.MaterialScopeId && group.Code == code,
                cancellationToken))
            return Conflict("Bu kapsamda aynı grup kodu zaten kullanılıyor.");

        var group = new MaterialGroup
        {
            Code = code!,
            Name = name!,
            IsActive = request.IsActive,
            MaterialScopeId = request.MaterialScopeId,
        };
        db.MaterialGroups.Add(group);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetAll), new { }, await ToDtoAsync(group.Id, cancellationToken));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<MaterialGroupDto>> Update(
        int id,
        [FromBody] SaveMaterialGroupRequest request,
        CancellationToken cancellationToken)
    {
        var group = await db.MaterialGroups.FindAsync([id], cancellationToken);
        if (group is null) return NotFound("Malzeme grubu bulunamadı.");

        var (code, name, error) = Validate(request);
        if (error is not null) return BadRequest(error);
        if (!await IsActiveScopeAsync(request.MaterialScopeId, cancellationToken))
            return BadRequest("Aktif bir kapsam seçin.");
        if (await db.MaterialGroups.AnyAsync(
                item => item.Id != id &&
                        item.MaterialScopeId == request.MaterialScopeId &&
                        item.Code == code,
                cancellationToken))
            return Conflict("Bu kapsamda aynı grup kodu zaten kullanılıyor.");

        group.Code = code!;
        group.Name = name!;
        group.IsActive = request.IsActive;
        group.MaterialScopeId = request.MaterialScopeId;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(await ToDtoAsync(group.Id, cancellationToken));
    }

    private Task<bool> IsActiveScopeAsync(int scopeId, CancellationToken cancellationToken) =>
        db.MaterialScopes.AnyAsync(scope => scope.Id == scopeId && scope.IsActive, cancellationToken);

    private Task<MaterialGroupDto?> ToDtoAsync(int id, CancellationToken cancellationToken) =>
        db.MaterialGroups
            .Where(group => group.Id == id)
            .Select(group => new MaterialGroupDto(
                group.Id,
                group.Code,
                group.Name,
                group.IsActive,
                group.MaterialScopeId,
                group.MaterialScope.Code,
                group.MaterialScope.Name))
            .SingleOrDefaultAsync(cancellationToken);

    private static (string? Code, string? Name, string? Error) Validate(SaveMaterialGroupRequest request)
    {
        var code = request.Code?.Trim();
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(code)) return (null, null, "Kod zorunludur.");
        if (code.Length > 40) return (null, null, "Kod en fazla 40 karakter olabilir.");
        if (string.IsNullOrWhiteSpace(name)) return (null, null, "Tanım zorunludur.");
        if (name.Length > 150) return (null, null, "Tanım en fazla 150 karakter olabilir.");
        if (request.MaterialScopeId <= 0) return (null, null, "Kapsam zorunludur.");
        return (code, name, null);
    }
}

public sealed record SaveMaterialGroupRequest(
    string? Code,
    string? Name,
    bool IsActive,
    int MaterialScopeId);

public sealed record MaterialGroupDto(
    int Id,
    string Code,
    string Name,
    bool IsActive,
    int MaterialScopeId,
    string ScopeCode,
    string ScopeName);
