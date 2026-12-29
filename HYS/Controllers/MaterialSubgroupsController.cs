using HYS.Data;
using HYS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HYS.Controllers;

[ApiController]
[Route("api/material-subgroups")]
public sealed class MaterialSubgroupsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<MaterialSubgroupDto>>> GetAll(CancellationToken cancellationToken) =>
        await db.MaterialSubgroups
            .OrderBy(subgroup => subgroup.Code)
            .Select(subgroup => new MaterialSubgroupDto(
                subgroup.Id,
                subgroup.Code,
                subgroup.Name,
                subgroup.IsActive,
                subgroup.MaterialGroupId,
                subgroup.MaterialGroup.Code,
                subgroup.MaterialGroup.Name,
                subgroup.MaterialGroup.MaterialScope.Code,
                subgroup.MaterialGroup.MaterialScope.Name))
            .ToListAsync(cancellationToken);

    [HttpPost]
    public async Task<ActionResult<MaterialSubgroupDto>> Create(
        [FromBody] SaveMaterialSubgroupRequest request,
        CancellationToken cancellationToken)
    {
        var (code, name, error) = Validate(request);
        if (error is not null) return BadRequest(error);
        if (!await IsActiveGroupAsync(request.MaterialGroupId, cancellationToken))
            return BadRequest("Aktif bir grup seçin.");
        if (await db.MaterialSubgroups.AnyAsync(
                subgroup => subgroup.MaterialGroupId == request.MaterialGroupId && subgroup.Code == code,
                cancellationToken))
            return Conflict("Bu grupta aynı alt grup kodu zaten kullanılıyor.");

        var subgroup = new MaterialSubgroup
        {
            Code = code!,
            Name = name!,
            IsActive = request.IsActive,
            MaterialGroupId = request.MaterialGroupId,
        };
        db.MaterialSubgroups.Add(subgroup);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetAll), new { }, await ToDtoAsync(subgroup.Id, cancellationToken));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<MaterialSubgroupDto>> Update(
        int id,
        [FromBody] SaveMaterialSubgroupRequest request,
        CancellationToken cancellationToken)
    {
        var subgroup = await db.MaterialSubgroups.FindAsync([id], cancellationToken);
        if (subgroup is null) return NotFound("Alt grup bulunamadı.");

        var (code, name, error) = Validate(request);
        if (error is not null) return BadRequest(error);
        if (!await IsActiveGroupAsync(request.MaterialGroupId, cancellationToken))
            return BadRequest("Aktif bir grup seçin.");
        if (await db.MaterialSubgroups.AnyAsync(
                item => item.Id != id &&
                        item.MaterialGroupId == request.MaterialGroupId &&
                        item.Code == code,
                cancellationToken))
            return Conflict("Bu grupta aynı alt grup kodu zaten kullanılıyor.");

        subgroup.Code = code!;
        subgroup.Name = name!;
        subgroup.IsActive = request.IsActive;
        subgroup.MaterialGroupId = request.MaterialGroupId;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(await ToDtoAsync(subgroup.Id, cancellationToken));
    }

    private Task<bool> IsActiveGroupAsync(int groupId, CancellationToken cancellationToken) =>
        db.MaterialGroups.AnyAsync(group => group.Id == groupId && group.IsActive, cancellationToken);

    private Task<MaterialSubgroupDto?> ToDtoAsync(int id, CancellationToken cancellationToken) =>
        db.MaterialSubgroups
            .Where(subgroup => subgroup.Id == id)
            .Select(subgroup => new MaterialSubgroupDto(
                subgroup.Id,
                subgroup.Code,
                subgroup.Name,
                subgroup.IsActive,
                subgroup.MaterialGroupId,
                subgroup.MaterialGroup.Code,
                subgroup.MaterialGroup.Name,
                subgroup.MaterialGroup.MaterialScope.Code,
                subgroup.MaterialGroup.MaterialScope.Name))
            .SingleOrDefaultAsync(cancellationToken);

    private static (string? Code, string? Name, string? Error) Validate(SaveMaterialSubgroupRequest request)
    {
        var code = request.Code?.Trim();
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(code)) return (null, null, "Kod zorunludur.");
        if (code.Length > 40) return (null, null, "Kod en fazla 40 karakter olabilir.");
        if (string.IsNullOrWhiteSpace(name)) return (null, null, "Tanım zorunludur.");
        if (name.Length > 150) return (null, null, "Tanım en fazla 150 karakter olabilir.");
        if (request.MaterialGroupId <= 0) return (null, null, "Grup zorunludur.");
        return (code, name, null);
    }
}

public sealed record SaveMaterialSubgroupRequest(
    string? Code,
    string? Name,
    bool IsActive,
    int MaterialGroupId);

public sealed record MaterialSubgroupDto(
    int Id,
    string Code,
    string Name,
    bool IsActive,
    int MaterialGroupId,
    string GroupCode,
    string GroupName,
    string ScopeCode,
    string ScopeName);
