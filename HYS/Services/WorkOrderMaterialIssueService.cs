using HYS.Data;
using HYS.Models;
using Microsoft.EntityFrameworkCore;

namespace HYS.Services;

public sealed class WorkOrderMaterialIssueService(AppDbContext db)
{
    public async Task<string?> SynchronizeAsync(WorkOrder order, CancellationToken cancellationToken)
    {
        var lines = await db.WorkOrderMaterialLines
            .Include(line => line.ItemMovement)
            .Where(line => line.WorkOrderId == order.Id && line.IsActive)
            .OrderBy(line => line.Id)
            .ToListAsync(cancellationToken);

        var shouldIssue = order.MaterialIssueTiming == WorkOrderMaterialIssueTiming.OnSave || order.Status.IsClosed;
        if (!shouldIssue)
        {
            foreach (var line in lines)
                if (line.ItemMovement is { IsActive: true } movement)
                    movement.IsActive = false;
            await db.SaveChangesAsync(cancellationToken);
            return null;
        }

        foreach (var line in lines)
        {
            if (!await db.Items.AnyAsync(item => item.Id == line.ItemId && item.IsActive, cancellationToken))
                return "İş emrindeki bir malzeme kullanım dışı; stok çıkışı yapılamadı.";
            if (!await db.Warehouses.AnyAsync(warehouse => warehouse.Id == line.WarehouseId && warehouse.IsActive, cancellationToken))
                return "İş emrindeki bir depo kullanım dışı; stok çıkışı yapılamadı.";
        }

        var oldMovementIds = lines
            .Select(line => line.ItemMovementId)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToArray();

        foreach (var group in lines.GroupBy(line => new { line.WarehouseId, line.ItemId }))
        {
            var available = await GetStockAsync(group.Key.WarehouseId, group.Key.ItemId, oldMovementIds, cancellationToken);
            var requested = group.Sum(line => line.Quantity);
            if (available < requested)
            {
                var itemName = await db.Items
                    .Where(item => item.Id == group.Key.ItemId)
                    .Select(item => item.Name)
                    .FirstAsync(cancellationToken);
                return $"{itemName}: yetersiz stok. Mevcut miktar: {available}, iş emrinde istenen: {requested}.";
            }
        }

        foreach (var line in lines)
        {
            var movement = line.ItemMovement;
            if (movement is null || !movement.IsActive ||
                movement.ItemId != line.ItemId || movement.WarehouseId != line.WarehouseId)
            {
                if (movement is { IsActive: true }) movement.IsActive = false;
                movement = new ItemMovement
                {
                    DocumentNo = $"WO-{order.Id:D6}-{line.Id:D4}",
                    MovementDate = DateTime.UtcNow,
                    MovementType = ItemMovementType.Out,
                    WarehouseId = line.WarehouseId,
                    ItemId = line.ItemId,
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    Description = BuildMovementDescription(order, line),
                    SourceType = DataSourceType.WorkOrder,
                    ExternalReferenceId = line.Id.ToString(),
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true,
                };
                db.ItemMovements.Add(movement);
                line.ItemMovement = movement;
            }
            else
            {
                movement.Quantity = line.Quantity;
                movement.UnitPrice = line.UnitPrice;
                movement.Description = BuildMovementDescription(order, line);
                movement.MovementDate = DateTime.UtcNow;
            }
            line.UpdatedAtUtc = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken);
        return null;
    }

    public static void Deactivate(WorkOrderMaterialLine line)
    {
        line.IsActive = false;
        line.UpdatedAtUtc = DateTime.UtcNow;
        if (line.ItemMovement is { IsActive: true } movement)
            movement.IsActive = false;
    }

    private async Task<decimal> GetStockAsync(
        int warehouseId,
        int itemId,
        int[] excludeMovementIds,
        CancellationToken cancellationToken)
    {
        var movements = db.ItemMovements
            .Where(movement => movement.IsActive &&
                movement.WarehouseId == warehouseId &&
                movement.ItemId == itemId &&
                !excludeMovementIds.Contains(movement.Id));
        var totalIn = await movements
            .Where(movement => movement.MovementType == ItemMovementType.In)
            .SumAsync(movement => (decimal?)movement.Quantity, cancellationToken) ?? 0;
        var totalOut = await movements
            .Where(movement => movement.MovementType == ItemMovementType.Out)
            .SumAsync(movement => (decimal?)movement.Quantity, cancellationToken) ?? 0;
        return totalIn - totalOut;
    }

    private static string BuildMovementDescription(WorkOrder order, WorkOrderMaterialLine line)
    {
        var description = $"İş Emri {order.Number}";
        return string.IsNullOrWhiteSpace(line.Description)
            ? description
            : $"{description} - {line.Description.Trim()}";
    }
}
