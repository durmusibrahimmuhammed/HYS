using HYS.Data;
using HYS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HYS.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ItemsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ItemsController(AppDbContext context)
        {
            _context = context;
        }

        // 1. Tüm malzemeleri Toplam Stok ve Depo Dağılımı ile listele (GET: api/items)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> GetItems()
        {
            var items = await _context.Items
                .OrderByDescending(i => i.Id)
                .ToListAsync();

            var stockGroups = await _context.ItemMovements
                .GroupBy(m => new { m.ItemId, m.WarehouseId })
                .Select(g => new
                {
                    g.Key.ItemId,
                    g.Key.WarehouseId,
                    Stock = (g.Where(x => x.MovementType == ItemMovementType.In).Sum(x => (decimal?)x.Quantity) ?? 0)
                          - (g.Where(x => x.MovementType == ItemMovementType.Out).Sum(x => (decimal?)x.Quantity) ?? 0)
                })
                .ToListAsync();

            var warehouses = await _context.Warehouses.ToDictionaryAsync(w => w.Id);

            var result = items.Select(item =>
            {
                var whStocks = stockGroups
                    .Where(s => s.ItemId == item.Id && s.Stock != 0)
                    .Select(s =>
                    {
                        warehouses.TryGetValue(s.WarehouseId, out var wh);
                        return new
                        {
                            s.WarehouseId,
                            WarehouseCode = wh?.Code ?? "",
                            WarehouseName = wh?.Name ?? "",
                            s.Stock
                        };
                    })
                    .OrderBy(w => w.WarehouseCode)
                    .ToList();

                var totalStock = whStocks.Sum(w => w.Stock);

                return new
                {
                    item.Id,
                    item.Code,
                    item.Name,
                    item.Unit,
                    item.Category,
                    item.MinimumStockLevel,
                    TotalStock = totalStock,
                    WarehouseStocks = whStocks,
                    item.IsActive,
                    item.IsDefault,
                    item.SourceType,
                    item.ExternalReferenceId,
                    item.CreatedAt
                };
            }).ToList();

            return Ok(result);
        }

        [HttpGet("paged")]
        public async Task<ActionResult<ItemPickerPageDto>> GetPagedItems(
            [FromQuery] string? search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);
            search = search?.Trim();

            var query = _context.Items
                .AsNoTracking()
                .Where(i => i.IsActive);

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(i => i.Code.Contains(search) || i.Name.Contains(search));
            }

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            page = totalPages == 0 ? 1 : Math.Min(page, totalPages);

            var items = await query
                .OrderBy(i => i.Code)
                .ThenBy(i => i.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(i => new ItemPickerItemDto(i.Id, i.Code, i.Name, i.Unit, 0))
                .ToListAsync();

            return Ok(new ItemPickerPageDto(totalCount, page, pageSize, totalPages, items));
        }

        [HttpGet("warehouse-stock")]
        public async Task<ActionResult<WarehouseItemsPageDto>> GetWarehouseItems(
            [FromQuery] int warehouseId,
            [FromQuery] string? search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);
            search = search?.Trim();

            var itemIds = _context.ItemMovements
                .AsNoTracking()
                .Where(m => m.WarehouseId == warehouseId)
                .Select(m => m.ItemId)
                .Distinct();

            var query = _context.Items
                .AsNoTracking()
                .Where(i => i.IsActive && itemIds.Contains(i.Id));

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(i => i.Code.Contains(search) || i.Name.Contains(search));
            }

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            page = totalPages == 0 ? 1 : Math.Min(page, totalPages);
            var items = await query
                .OrderBy(i => i.Code)
                .ThenBy(i => i.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(i => new WarehouseStockItemDto(
                    i.Id,
                    i.Code,
                    i.Name,
                    i.Unit,
                    (_context.ItemMovements
                        .Where(m => m.WarehouseId == warehouseId && m.ItemId == i.Id && m.MovementType == ItemMovementType.In)
                        .Sum(m => (decimal?)m.Quantity) ?? 0)
                    - (_context.ItemMovements
                        .Where(m => m.WarehouseId == warehouseId && m.ItemId == i.Id && m.MovementType == ItemMovementType.Out)
                        .Sum(m => (decimal?)m.Quantity) ?? 0)))
                .ToListAsync();

            return Ok(new WarehouseItemsPageDto(totalCount, page, pageSize, totalPages, items));
        }

        // 2. Yeni malzeme ekle (POST: api/items)
        [HttpPost]
        public async Task<ActionResult<Item>> CreateItem(Item item)
        {
            item.CreatedAt = DateTime.UtcNow;
            if (item.IsDefault)
            {
                var existingDefaults = await _context.Items.Where(existing => existing.IsDefault).ToListAsync();
                foreach (var existing in existingDefaults) existing.IsDefault = false;
            }
            _context.Items.Add(item);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetItems), new { id = item.Id }, item);
        }

        // 3. Var olan malzemeyi güncelle (PUT: api/items/5)
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateItem(int id, Item updatedItem)
        {
            var existing = await _context.Items.FindAsync(id);
            if (existing == null)
            {
                return NotFound("Malzeme bulunamadı.");
            }

            existing.Code = updatedItem.Code;
            existing.Name = updatedItem.Name;
            existing.Unit = updatedItem.Unit;
            existing.Category = updatedItem.Category;
            existing.MinimumStockLevel = updatedItem.MinimumStockLevel;
            existing.IsActive = updatedItem.IsActive;
            existing.IsDefault = existing.IsActive && updatedItem.IsDefault;
            if (existing.IsDefault)
            {
                var existingDefaults = await _context.Items.Where(item => item.IsDefault && item.Id != id).ToListAsync();
                foreach (var item in existingDefaults) item.IsDefault = false;
            }
            existing.SourceType = updatedItem.SourceType;
            existing.ExternalReferenceId = updatedItem.ExternalReferenceId;

            await _context.SaveChangesAsync();
            return Ok(existing);
        }
    }

    public sealed record WarehouseItemsPageDto(
        int TotalCount,
        int Page,
        int PageSize,
        int TotalPages,
        IReadOnlyList<WarehouseStockItemDto> Items);

    public sealed record WarehouseStockItemDto(
        int Id,
        string Code,
        string Name,
        string Unit,
        decimal CurrentStock);

    public sealed record ItemPickerPageDto(
        int TotalCount,
        int Page,
        int PageSize,
        int TotalPages,
        IReadOnlyList<ItemPickerItemDto> Items);

    public sealed record ItemPickerItemDto(
        int Id,
        string Code,
        string Name,
        string Unit,
        decimal CurrentStock);
}