using HYS.Data;
using HYS.Models;
using HYS.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HYS.Controllers;

[ApiController]
[Route("api/work-orders/{workOrderId:int}/material-issue")]
public sealed class WorkOrderMaterialsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<WorkOrderMaterialLineDto>>> GetAll(
        int workOrderId,
        CancellationToken cancellationToken)
    {
        if (!await db.WorkOrders.AnyAsync(order => order.Id == workOrderId, cancellationToken))
            return NotFound("İş emri bulunamadı.");

        var canReadCosts = User.HasClaim("permission", "work-orders.cost.read");
        var lines = await db.WorkOrderMaterialLines
            .AsNoTracking()
            .Include(line => line.Item)
            .Include(line => line.Warehouse)
            .Where(line => line.WorkOrderId == workOrderId && line.IsActive)
            .OrderBy(line => line.Id)
            .ToListAsync(cancellationToken);

        return Ok(lines.Select(line => ToDto(line, canReadCosts)));
    }

    [HttpPost]
    public async Task<ActionResult<WorkOrderMaterialLineDto>> Create(
        int workOrderId,
        [FromBody] SaveWorkOrderMaterialLineRequest request,
        CancellationToken cancellationToken)
    {
        var order = await LoadWorkOrderAsync(workOrderId, cancellationToken);
        if (order is null) return NotFound("İş emri bulunamadı.");
        var error = await ValidateAsync(request, cancellationToken);
        if (error is not null) return BadRequest(new { message = error });

        var line = new WorkOrderMaterialLine
        {
            WorkOrderId = workOrderId,
            ItemId = request.ItemId,
            WarehouseId = request.WarehouseId,
            Quantity = request.Quantity,
            UnitPrice = User.HasClaim("permission", "work-orders.cost.read") ? request.UnitPrice : 0,
            Description = Clean(request.Description),
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
        };
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.WorkOrderMaterialLines.Add(line);
        await db.SaveChangesAsync(cancellationToken);

        var stockError = await SynchronizeIfNeededAsync(order, cancellationToken);
        if (stockError is not null) return BadRequest(new { message = stockError });
        await transaction.CommitAsync(cancellationToken);

        await LoadReferencesAsync(line, cancellationToken);
        return CreatedAtAction(nameof(GetAll), new { workOrderId }, ToDto(line, User.HasClaim("permission", "work-orders.cost.read")));
    }

    [HttpPut("{lineId:int}")]
    public async Task<ActionResult<WorkOrderMaterialLineDto>> Update(
        int workOrderId,
        int lineId,
        [FromBody] SaveWorkOrderMaterialLineRequest request,
        CancellationToken cancellationToken)
    {
        var order = await LoadWorkOrderAsync(workOrderId, cancellationToken);
        if (order is null) return NotFound("İş emri bulunamadı.");
        var line = await db.WorkOrderMaterialLines
            .FirstOrDefaultAsync(item => item.Id == lineId && item.WorkOrderId == workOrderId && item.IsActive, cancellationToken);
        if (line is null) return NotFound("İş emri malzeme satırı bulunamadı.");
        var error = await ValidateAsync(request, cancellationToken);
        if (error is not null) return BadRequest(new { message = error });

        line.ItemId = request.ItemId;
        line.WarehouseId = request.WarehouseId;
        line.Quantity = request.Quantity;
        if (User.HasClaim("permission", "work-orders.cost.read"))
            line.UnitPrice = request.UnitPrice;
        line.Description = Clean(request.Description);
        line.UpdatedAtUtc = DateTime.UtcNow;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        var stockError = await SynchronizeIfNeededAsync(order, cancellationToken);
        if (stockError is not null) return BadRequest(new { message = stockError });
        await transaction.CommitAsync(cancellationToken);

        await LoadReferencesAsync(line, cancellationToken);
        return Ok(ToDto(line, User.HasClaim("permission", "work-orders.cost.read")));
    }

    [HttpDelete("{lineId:int}")]
    public async Task<IActionResult> Delete(
        int workOrderId,
        int lineId,
        CancellationToken cancellationToken)
    {
        var line = await db.WorkOrderMaterialLines
            .Include(item => item.ItemMovement)
            .FirstOrDefaultAsync(item => item.Id == lineId && item.WorkOrderId == workOrderId && item.IsActive, cancellationToken);
        if (line is null) return NotFound("İş emri malzeme satırı bulunamadı.");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        WorkOrderMaterialIssueService.Deactivate(line);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    private async Task<WorkOrder?> LoadWorkOrderAsync(int workOrderId, CancellationToken cancellationToken)
    {
        var order = await db.WorkOrders.FirstOrDefaultAsync(item => item.Id == workOrderId, cancellationToken);
        if (order is not null)
            await db.Entry(order).Reference(item => item.Status).LoadAsync(cancellationToken);
        return order;
    }

    private async Task<string?> SynchronizeIfNeededAsync(WorkOrder order, CancellationToken cancellationToken)
    {
        if (order.MaterialIssueTiming == WorkOrderMaterialIssueTiming.OnSave || order.Status.IsClosed)
            return await new WorkOrderMaterialIssueService(db).SynchronizeAsync(order, cancellationToken);
        return null;
    }

    private async Task<string?> ValidateAsync(SaveWorkOrderMaterialLineRequest request, CancellationToken cancellationToken)
    {
        if (request.Quantity <= 0) return "Malzeme miktarı 0'dan büyük olmalıdır.";
        if (request.UnitPrice < 0) return "Birim maliyet negatif olamaz.";
        if (request.Description?.Length > 500) return "Açıklama en fazla 500 karakter olabilir.";
        if (!await db.Items.AnyAsync(item => item.Id == request.ItemId && item.IsActive, cancellationToken))
            return "Etkin bir malzeme seçilmelidir.";
        if (!await db.Warehouses.AnyAsync(warehouse => warehouse.Id == request.WarehouseId && warehouse.IsActive, cancellationToken))
            return "Etkin bir depo seçilmelidir.";
        return null;
    }

    private async Task LoadReferencesAsync(WorkOrderMaterialLine line, CancellationToken cancellationToken)
    {
        await db.Entry(line).Reference(item => item.Item).LoadAsync(cancellationToken);
        await db.Entry(line).Reference(item => item.Warehouse).LoadAsync(cancellationToken);
    }

    private static WorkOrderMaterialLineDto ToDto(WorkOrderMaterialLine line, bool canReadCosts) =>
        new(line.Id, line.ItemId, line.Item.Code, line.Item.Name, line.WarehouseId, line.Warehouse.Code,
            line.Warehouse.Name, line.Quantity, canReadCosts ? line.UnitPrice : null, line.Description);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed record SaveWorkOrderMaterialLineRequest(
    int ItemId,
    int WarehouseId,
    decimal Quantity,
    decimal UnitPrice,
    string? Description);

public sealed record WorkOrderMaterialLineDto(
    int Id,
    int ItemId,
    string ItemCode,
    string ItemName,
    int WarehouseId,
    string WarehouseCode,
    string WarehouseName,
    decimal Quantity,
    decimal? UnitPrice,
    string? Description);
