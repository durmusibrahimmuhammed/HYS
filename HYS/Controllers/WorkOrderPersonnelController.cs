using HYS.Data;
using HYS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HYS.Controllers;

[ApiController]
[Route("api/work-orders/{workOrderId:int}/personnel")]
public sealed class WorkOrderPersonnelController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<WorkOrderPersonnelLineDto>>> GetAll(
        int workOrderId,
        CancellationToken cancellationToken)
    {
        if (!await db.WorkOrders.AnyAsync(order => order.Id == workOrderId, cancellationToken))
            return NotFound("İş emri bulunamadı.");
        var lines = await db.WorkOrderPersonnelLines
            .AsNoTracking()
            .Include(line => line.Personnel)
            .Where(line => line.WorkOrderId == workOrderId && line.IsActive)
            .OrderBy(line => line.Personnel.Name)
            .ThenBy(line => line.Id)
            .ToListAsync(cancellationToken);
        return Ok(lines.Select(line => ToDto(line)));
    }

    [HttpPost]
    public async Task<ActionResult<WorkOrderPersonnelLineDto>> Add(
        int workOrderId,
        [FromBody] AddWorkOrderPersonnelRequest request,
        CancellationToken cancellationToken)
    {
        if (!await db.WorkOrders.AnyAsync(order => order.Id == workOrderId, cancellationToken))
            return NotFound("İş emri bulunamadı.");
        if (request.HoursWorked is < 0 or > 10000)
            return BadRequest(new { message = "Çalışma saati 0 ile 10000 arasında olmalıdır." });
        if (request.Description?.Length > 500)
            return BadRequest(new { message = "Açıklama en fazla 500 karakter olabilir." });
        if (!await db.Personnel.AnyAsync(person => person.Id == request.PersonnelId && person.IsActive, cancellationToken))
            return BadRequest(new { message = "Etkin bir personel seçilmelidir." });

        var line = await db.WorkOrderPersonnelLines.FirstOrDefaultAsync(
            item => item.WorkOrderId == workOrderId && item.PersonnelId == request.PersonnelId,
            cancellationToken);
        if (line is { IsActive: true })
            return Conflict(new { message = "Bu personel iş emrine zaten eklenmiş." });
        if (line is null)
        {
            line = new WorkOrderPersonnelLine
            {
                WorkOrderId = workOrderId,
                PersonnelId = request.PersonnelId,
                CreatedAtUtc = DateTime.UtcNow,
            };
            db.WorkOrderPersonnelLines.Add(line);
        }

        line.HoursWorked = request.HoursWorked;
        line.Description = Clean(request.Description);
        line.IsActive = true;
        line.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await db.Entry(line).Reference(item => item.Personnel).LoadAsync(cancellationToken);
        return CreatedAtAction(nameof(GetAll), new { workOrderId }, ToDto(line));
    }

    [HttpPut("{lineId:int}")]
    public async Task<ActionResult<WorkOrderPersonnelLineDto>> Update(
        int workOrderId,
        int lineId,
        [FromBody] UpdateWorkOrderPersonnelRequest request,
        CancellationToken cancellationToken)
    {
        if (request.HoursWorked is < 0 or > 10000)
            return BadRequest(new { message = "Çalışma saati 0 ile 10000 arasında olmalıdır." });
        if (request.Description?.Length > 500)
            return BadRequest(new { message = "Açıklama en fazla 500 karakter olabilir." });
        var line = await db.WorkOrderPersonnelLines
            .Include(item => item.Personnel)
            .FirstOrDefaultAsync(item => item.Id == lineId && item.WorkOrderId == workOrderId && item.IsActive, cancellationToken);
        if (line is null) return NotFound(new { message = "İş emri personel satırı bulunamadı." });
        line.HoursWorked = request.HoursWorked;
        line.Description = Clean(request.Description);
        line.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToDto(line));
    }

    [HttpDelete("{lineId:int}")]
    public async Task<IActionResult> Remove(
        int workOrderId,
        int lineId,
        CancellationToken cancellationToken)
    {
        var line = await db.WorkOrderPersonnelLines.FirstOrDefaultAsync(
            item => item.Id == lineId && item.WorkOrderId == workOrderId && item.IsActive,
            cancellationToken);
        if (line is null) return NotFound(new { message = "İş emri personel satırı bulunamadı." });
        line.IsActive = false;
        line.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static WorkOrderPersonnelLineDto ToDto(WorkOrderPersonnelLine line) =>
        new(line.Id, line.PersonnelId, line.Personnel.Name, line.HoursWorked, line.Description);
}

public sealed record AddWorkOrderPersonnelRequest(int PersonnelId, decimal? HoursWorked, string? Description);
public sealed record UpdateWorkOrderPersonnelRequest(decimal? HoursWorked, string? Description);
public sealed record WorkOrderPersonnelLineDto(
    int Id,
    int PersonnelId,
    string PersonnelName,
    decimal? HoursWorked,
    string? Description);
