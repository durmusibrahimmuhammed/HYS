using HYS.Data;
using HYS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HYS.Controllers;

[ApiController]
[Route("api/work-orders/{workOrderId:int}/services")]
public sealed class WorkOrderServicesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<WorkOrderServiceLineDto>>> GetAll(
        int workOrderId,
        CancellationToken cancellationToken)
    {
        if (!await db.WorkOrders.AnyAsync(order => order.Id == workOrderId, cancellationToken))
            return NotFound("İş emri bulunamadı.");

        var lines = await db.WorkOrderServiceLines
            .AsNoTracking()
            .Where(line => line.WorkOrderId == workOrderId && line.IsActive)
            .OrderBy(line => line.Id)
            .ToListAsync(cancellationToken);
        return Ok(lines.Select(ToDto));
    }

    [HttpPost]
    public async Task<ActionResult<WorkOrderServiceLineDto>> Add(
        int workOrderId,
        [FromBody] SaveWorkOrderServiceLineRequest request,
        CancellationToken cancellationToken)
    {
        var error = await ValidateAsync(workOrderId, request, cancellationToken);
        if (error is not null) return BadRequest(new { message = error });

        var line = new WorkOrderServiceLine
        {
            WorkOrderId = workOrderId,
            Name = request.Name!.Trim(),
            Description = Clean(request.Description),
            Quantity = request.Quantity,
            UnitPrice = request.UnitPrice,
            TotalPrice = request.Quantity * request.UnitPrice,
        };
        db.WorkOrderServiceLines.Add(line);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetAll), new { workOrderId }, ToDto(line));
    }

    [HttpPut("{lineId:int}")]
    public async Task<IActionResult> Update(
        int workOrderId,
        int lineId,
        [FromBody] SaveWorkOrderServiceLineRequest request,
        CancellationToken cancellationToken)
    {
        var error = await ValidateAsync(workOrderId, request, cancellationToken);
        if (error is not null) return BadRequest(new { message = error });

        var line = await db.WorkOrderServiceLines.FirstOrDefaultAsync(
            item => item.Id == lineId && item.WorkOrderId == workOrderId && item.IsActive,
            cancellationToken);
        if (line is null) return NotFound("İş emri hizmet satırı bulunamadı.");

        line.Name = request.Name!.Trim();
        line.Description = Clean(request.Description);
        line.Quantity = request.Quantity;
        line.UnitPrice = request.UnitPrice;
        line.TotalPrice = request.Quantity * request.UnitPrice;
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
        var line = await db.WorkOrderServiceLines.FirstOrDefaultAsync(
            item => item.Id == lineId && item.WorkOrderId == workOrderId && item.IsActive,
            cancellationToken);
        if (line is null) return NotFound("İş emri hizmet satırı bulunamadı.");

        line.IsActive = false;
        line.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<string?> ValidateAsync(
        int workOrderId,
        SaveWorkOrderServiceLineRequest request,
        CancellationToken cancellationToken)
    {
        if (!await db.WorkOrders.AnyAsync(order => order.Id == workOrderId, cancellationToken))
            return "İş emri bulunamadı.";
        if (string.IsNullOrWhiteSpace(request.Name))
            return "Hizmet adı zorunludur.";
        if (request.Name.Length > 150)
            return "Hizmet adı en fazla 150 karakter olabilir.";
        if (request.Quantity <= 0)
            return "Hizmet miktarı 0'dan büyük olmalıdır.";
        if (request.UnitPrice < 0)
            return "Hizmet birim fiyatı negatif olamaz.";
        if (request.Description?.Length > 500)
            return "Açıklama en fazla 500 karakter olabilir.";
        return null;
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static WorkOrderServiceLineDto ToDto(WorkOrderServiceLine line) =>
        new(line.Id, line.Name, line.Description, line.Quantity, line.UnitPrice, line.TotalPrice);
}

public sealed record SaveWorkOrderServiceLineRequest(
    string? Name,
    decimal Quantity,
    decimal UnitPrice,
    string? Description);

public sealed record WorkOrderServiceLineDto(
    int Id,
    string Name,
    string? Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal TotalPrice);
