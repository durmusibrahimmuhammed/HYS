using HYS.Data;
using HYS.Models;
using HYS.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HYS.Controllers;

[ApiController]
[Route("api/work-orders")]
public sealed class WorkOrdersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<WorkOrderDto>>> GetAll(CancellationToken cancellationToken)
    {
        var orders = await db.WorkOrders
            .AsNoTracking()
            .Include(order => order.Asset)
                .ThenInclude(asset => asset!.OwnerCurrent)
            .Include(order => order.Status)
            .Include(order => order.Priority)
            .Include(order => order.Type)
            .Include(order => order.WorkType)
            .Include(order => order.WaitingReason)
            .OrderByDescending(order => order.RequestedAtUtc)
            .ThenByDescending(order => order.Id)
            .ToListAsync(cancellationToken);

        return Ok(orders.Select(ToDto));
    }

    [HttpGet("lookups")]
    public async Task<ActionResult<WorkOrderLookupsDto>> GetLookups(CancellationToken cancellationToken)
    {
        var definitions = await db.WorkOrderDefinitions
            .AsNoTracking()
            .Where(definition => definition.IsActive)
            .OrderBy(definition => definition.Code)
            .Select(definition => new WorkOrderDefinitionDto(definition.Id, definition.Kind, definition.Code, definition.Name, definition.IsClosed, definition.IsDefault))
            .ToListAsync(cancellationToken);
        var assets = await db.FixedAssets
            .AsNoTracking()
            .Include(asset => asset.OwnerCurrent)
            .Where(asset => asset.IsActive && asset.RequiresMaintenance)
            .OrderBy(asset => asset.Code)
            .Select(asset => ToAssetDto(asset))
            .ToListAsync(cancellationToken);

        return Ok(new WorkOrderLookupsDto(definitions, assets));
    }

    [HttpGet("material-issue-policy")]
    public async Task<ActionResult<WorkOrderMaterialIssuePolicyDto>> GetMaterialIssuePolicy(CancellationToken cancellationToken)
    {
        var policy = await db.WorkOrderMaterialIssuePolicies
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == WorkOrderMaterialIssuePolicy.SingletonId, cancellationToken);
        return Ok(new WorkOrderMaterialIssuePolicyDto(ToPolicyName(policy?.Timing ?? WorkOrderMaterialIssueTiming.OnSave)));
    }

    [HttpPut("material-issue-policy")]
    public async Task<IActionResult> UpdateMaterialIssuePolicy(
        [FromBody] SaveWorkOrderMaterialIssuePolicyRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.HasClaim("permission", "work-orders.material-issue-policy.manage"))
            return Forbid();
        if (!TryParsePolicy(request.Timing, out var timing))
            return BadRequest("Stok düşüm zamanı geçersiz.");

        var policy = await db.WorkOrderMaterialIssuePolicies
            .FirstOrDefaultAsync(item => item.Id == WorkOrderMaterialIssuePolicy.SingletonId, cancellationToken);
        if (policy is null)
        {
            policy = new WorkOrderMaterialIssuePolicy { Id = WorkOrderMaterialIssuePolicy.SingletonId };
            db.WorkOrderMaterialIssuePolicies.Add(policy);
        }

        policy.Timing = timing;
        policy.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new WorkOrderMaterialIssuePolicyDto(ToPolicyName(policy.Timing)));
    }

    [HttpPost]
    public async Task<ActionResult<WorkOrderDto>> Create(
        [FromBody] SaveWorkOrderRequest request,
        CancellationToken cancellationToken)
    {
        var error = await ValidateAsync(request, cancellationToken);
        if (error is not null) return BadRequest(error);

        var policy = await db.WorkOrderMaterialIssuePolicies
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == WorkOrderMaterialIssuePolicy.SingletonId, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var order = new WorkOrder();
        ApplyRequest(order, request);
        order.MaterialIssueTiming = policy?.Timing ?? WorkOrderMaterialIssueTiming.OnSave;
        order.CreatedAtUtc = DateTime.UtcNow;
        order.UpdatedAtUtc = order.CreatedAtUtc;
        db.WorkOrders.Add(order);
        await db.SaveChangesAsync(cancellationToken);

        foreach (var line in request.MaterialLines ?? [])
        {
            if (line.Quantity <= 0) return BadRequest(new { message = "Malzeme miktarı 0'dan büyük olmalıdır." });
            if (!await db.Items.AnyAsync(item => item.Id == line.ItemId && item.IsActive, cancellationToken))
                return BadRequest(new { message = "Etkin bir malzeme seçilmelidir." });
            if (!await db.Warehouses.AnyAsync(warehouse => warehouse.Id == line.WarehouseId && warehouse.IsActive, cancellationToken))
                return BadRequest(new { message = "Etkin bir depo seçilmelidir." });
            db.WorkOrderMaterialLines.Add(new WorkOrderMaterialLine
            {
                WorkOrderId = order.Id,
                ItemId = line.ItemId,
                WarehouseId = line.WarehouseId,
                Quantity = line.Quantity,
                UnitPrice = User.HasClaim("permission", "work-orders.cost.read") ? line.UnitPrice : 0,
                Description = Clean(line.Description),
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow,
            });
        }
        foreach (var line in request.ServiceLines ?? [])
        {
            if (string.IsNullOrWhiteSpace(line.Name)) return BadRequest(new { message = "Hizmet adı zorunludur." });
            if (line.Quantity <= 0) return BadRequest(new { message = "Hizmet miktarı 0'dan büyük olmalıdır." });
            if (line.UnitPrice < 0) return BadRequest(new { message = "Hizmet birim fiyatı negatif olamaz." });
            db.WorkOrderServiceLines.Add(new WorkOrderServiceLine
            {
                WorkOrderId = order.Id,
                Name = line.Name.Trim(),
                Description = Clean(line.Description),
                Quantity = line.Quantity,
                UnitPrice = User.HasClaim("permission", "work-orders.cost.read") ? line.UnitPrice : 0,
                TotalPrice = line.Quantity * (User.HasClaim("permission", "work-orders.cost.read") ? line.UnitPrice : 0),
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow,
            });
        }
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await LoadReferencesAsync(order, cancellationToken);
        return CreatedAtAction(nameof(GetAll), new { id = order.Id }, ToDto(order));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<WorkOrderDto>> Update(
        int id,
        [FromBody] SaveWorkOrderRequest request,
        CancellationToken cancellationToken)
    {
        var order = await db.WorkOrders.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (order is null) return NotFound("İş emri bulunamadı.");

        var wasClosed = await db.WorkOrderDefinitions
            .Where(definition => definition.Id == order.StatusId)
            .Select(definition => definition.IsClosed)
            .SingleAsync(cancellationToken);
        var error = await ValidateAsync(request, cancellationToken);
        if (error is not null) return BadRequest(error);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        ApplyRequest(order, request);
        order.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        await LoadReferencesAsync(order, cancellationToken);
        var isClosed = order.Status.IsClosed;
        if (isClosed && !wasClosed &&
            order.MaterialIssueTiming == WorkOrderMaterialIssueTiming.OnClose &&
            await db.WorkOrderMaterialLines.AnyAsync(line => line.WorkOrderId == order.Id && line.IsActive, cancellationToken))
        {
            if (!User.HasClaim("permission", "work-orders.material-issue"))
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "İş emri malzemelerini stoktan düşme izniniz yok." });
            var stockError = await new WorkOrderMaterialIssueService(db).SynchronizeAsync(order, cancellationToken);
            if (stockError is not null) return BadRequest(new { message = stockError });
        }
        else if (!isClosed && wasClosed && order.MaterialIssueTiming == WorkOrderMaterialIssueTiming.OnClose)
        {
            var movementLines = await db.WorkOrderMaterialLines
                .Include(line => line.ItemMovement)
                .Where(line => line.WorkOrderId == order.Id && line.IsActive)
                .ToListAsync(cancellationToken);
            foreach (var line in movementLines)
                if (line.ItemMovement is { IsActive: true } movement)
                    movement.IsActive = false;
            await db.SaveChangesAsync(cancellationToken);
        }

        await LoadReferencesAsync(order, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(ToDto(order));
    }

    private async Task<string?> ValidateAsync(
        SaveWorkOrderRequest request,
        CancellationToken cancellationToken)
    {
        var title = request.Title?.Trim();
        if (string.IsNullOrWhiteSpace(title)) return "İş emri başlığı zorunludur.";
        if (title.Length > 150) return "İş emri başlığı en fazla 150 karakter olabilir.";
        if (request.Description?.Length > 2000) return "Açıklama en fazla 2000 karakter olabilir.";
        if (request.PlannedStartAtUtc is not null && request.PlannedEndAtUtc is not null &&
            request.PlannedEndAtUtc < request.PlannedStartAtUtc)
            return "Planlanan bitiş tarihi başlangıç tarihinden önce olamaz.";

        if (request.StatusId <= 0)
            return "İş emri durumu seçilmelidir.";

        var status = await db.WorkOrderDefinitions.FirstOrDefaultAsync(
            definition => definition.Id == request.StatusId && definition.Kind == "status",
            cancellationToken);
        if (status is null)
            return $"Seçilen iş emri durumu bulunamadı (Durum ID: {request.StatusId}).";
        if (!status.IsActive)
            return $"Seçilen iş emri durumu etkin değil: {status.Name}.";

        if (request.AssetId is not null &&
            !await db.FixedAssets.AnyAsync(
                asset => asset.Id == request.AssetId && asset.IsActive && asset.RequiresMaintenance,
                cancellationToken))
            return "Seçilen varlık bulunamadı, kullanım dışı veya bakım gerektirmiyor.";

        if (!await IsActiveDefinitionAsync(request.PriorityId, "priority", cancellationToken))
            return "Seçilen öncelik bulunamadı veya kullanım dışı.";
        if (!await IsActiveDefinitionAsync(request.TypeId, "type", cancellationToken))
            return "Seçilen iş emri türü bulunamadı veya kullanım dışı.";
        if (!await IsActiveDefinitionAsync(request.WorkTypeId, "work-type", cancellationToken))
            return "Seçilen iş tipi bulunamadı veya kullanım dışı.";
        if (!await IsActiveDefinitionAsync(request.WaitingReasonId, "waiting-reason", cancellationToken))
            return "Seçilen bekleme nedeni bulunamadı veya kullanım dışı.";

        return null;
    }

    private async Task<bool> IsActiveDefinitionAsync(int? id, string kind, CancellationToken cancellationToken) =>
        id is null || await db.WorkOrderDefinitions.AnyAsync(
            definition => definition.Id == id && definition.Kind == kind && definition.IsActive,
            cancellationToken);

    private static void ApplyRequest(WorkOrder order, SaveWorkOrderRequest request)
    {
        order.Title = request.Title!.Trim();
        order.Description = Clean(request.Description);
        order.AssetId = request.AssetId;
        order.StatusId = request.StatusId;
        order.PriorityId = request.PriorityId;
        order.TypeId = request.TypeId;
        order.WorkTypeId = request.WorkTypeId;
        order.WaitingReasonId = request.WaitingReasonId;
        order.RequestedAtUtc = DateTime.SpecifyKind(request.RequestedAtUtc.Date, DateTimeKind.Utc);
        order.PlannedStartAtUtc = ToUtcDate(request.PlannedStartAtUtc);
        order.PlannedEndAtUtc = ToUtcDate(request.PlannedEndAtUtc);
    }

    private async Task LoadReferencesAsync(WorkOrder order, CancellationToken cancellationToken)
    {
        await db.Entry(order).Reference(item => item.Asset).LoadAsync(cancellationToken);
        if (order.Asset is not null)
            await db.Entry(order.Asset).Reference(asset => asset.OwnerCurrent).LoadAsync(cancellationToken);
        await db.Entry(order).Reference(item => item.Status).LoadAsync(cancellationToken);
        await db.Entry(order).Reference(item => item.Priority).LoadAsync(cancellationToken);
        await db.Entry(order).Reference(item => item.Type).LoadAsync(cancellationToken);
        await db.Entry(order).Reference(item => item.WorkType).LoadAsync(cancellationToken);
        await db.Entry(order).Reference(item => item.WaitingReason).LoadAsync(cancellationToken);
    }

    private static WorkOrderDto ToDto(WorkOrder order)
    {
        var status = ToDefinitionDto(order.Status)
            ?? throw new InvalidOperationException("İş emri durumu yüklenemedi.");

        return new WorkOrderDto(
            order.Id,
            order.Number,
            order.Title,
            order.Description,
            order.AssetId,
            order.Asset is null ? null : ToAssetDto(order.Asset),
            order.StatusId,
            status,
            order.PriorityId,
            ToDefinitionDto(order.Priority),
            order.TypeId,
            ToDefinitionDto(order.Type),
            order.WorkTypeId,
            ToDefinitionDto(order.WorkType),
            order.WaitingReasonId,
            ToDefinitionDto(order.WaitingReason),
            order.RequestedAtUtc,
            order.PlannedStartAtUtc,
            order.PlannedEndAtUtc,
            order.CreatedAtUtc,
            order.UpdatedAtUtc,
            ToPolicyName(order.MaterialIssueTiming));
    }

    private static WorkOrderDefinitionDto? ToDefinitionDto(WorkOrderDefinition? definition) =>
        definition is null ? null : new WorkOrderDefinitionDto(definition.Id, definition.Kind, definition.Code, definition.Name, definition.IsClosed, definition.IsDefault);

    private static WorkOrderAssetDto ToAssetDto(FixedAsset asset) =>
        new(
            asset.Id,
            asset.Code,
            asset.Name,
            asset.Category,
            asset.Brand,
            asset.Model,
            asset.SerialNumber,
            asset.PlateNumber,
            asset.OwnerCurrent?.Name ?? asset.OwnerName,
            asset.ChassisNumber,
            asset.EngineNumber,
            asset.Color,
            asset.ResponsibleName,
            asset.ResponsiblePhone);

    private static DateTime? ToUtcDate(DateTime? value) =>
        value is null ? null : DateTime.SpecifyKind(value.Value.Date, DateTimeKind.Utc);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string ToPolicyName(WorkOrderMaterialIssueTiming timing) =>
        timing == WorkOrderMaterialIssueTiming.OnSave ? "on-save" : "on-close";

    private static bool TryParsePolicy(string? value, out WorkOrderMaterialIssueTiming timing)
    {
        timing = value?.Trim().ToLowerInvariant() switch
        {
            "on-save" => WorkOrderMaterialIssueTiming.OnSave,
            "on-close" => WorkOrderMaterialIssueTiming.OnClose,
            _ => (WorkOrderMaterialIssueTiming)0,
        };
        return Enum.IsDefined(timing);
    }
}

public sealed record SaveWorkOrderRequest(
    string? Title,
    string? Description,
    int? AssetId,
    int StatusId,
    int? PriorityId,
    int? TypeId,
    int? WorkTypeId,
    int? WaitingReasonId,
    DateTime RequestedAtUtc,
    DateTime? PlannedStartAtUtc,
    DateTime? PlannedEndAtUtc,
    IReadOnlyList<SaveWorkOrderMaterialLineRequest>? MaterialLines = null,
    IReadOnlyList<SaveWorkOrderServiceLineRequest>? ServiceLines = null);

public sealed record WorkOrderDefinitionDto(int Id, string Kind, string Code, string Name, bool IsClosed = false, bool IsDefault = false);
public sealed record WorkOrderAssetDto(
    int Id,
    string Code,
    string Name,
    string Category,
    string? Brand,
    string? Model,
    string? SerialNumber,
    string? PlateNumber,
    string? OwnerName,
    string? ChassisNumber,
    string? EngineNumber,
    string? Color,
    string? ResponsibleName,
    string? ResponsiblePhone);
public sealed record WorkOrderLookupsDto(
    IReadOnlyList<WorkOrderDefinitionDto> Definitions,
    IReadOnlyList<WorkOrderAssetDto> Assets);
public sealed record SaveWorkOrderMaterialIssuePolicyRequest(string? Timing);
public sealed record WorkOrderMaterialIssuePolicyDto(string Timing);
public sealed record WorkOrderDto(
    int Id,
    string Number,
    string Title,
    string? Description,
    int? AssetId,
    WorkOrderAssetDto? Asset,
    int StatusId,
    WorkOrderDefinitionDto Status,
    int? PriorityId,
    WorkOrderDefinitionDto? Priority,
    int? TypeId,
    WorkOrderDefinitionDto? Type,
    int? WorkTypeId,
    WorkOrderDefinitionDto? WorkType,
    int? WaitingReasonId,
    WorkOrderDefinitionDto? WaitingReason,
    DateTime RequestedAtUtc,
    DateTime? PlannedStartAtUtc,
    DateTime? PlannedEndAtUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    string MaterialIssueTiming);
