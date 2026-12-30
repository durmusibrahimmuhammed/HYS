using HYS.Data;
using HYS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HYS.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ItemMovementsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ItemMovementsController(AppDbContext context)
        {
            _context = context;
        }

        private async Task<decimal> GetStockExcludingIdsAsync(int warehouseId, int itemId, params int[] excludeIds)
        {
            var query = _context.ItemMovements
                .Where(m => m.WarehouseId == warehouseId && m.ItemId == itemId && !excludeIds.Contains(m.Id));

            var totalIn = await query
                .Where(m => m.MovementType == ItemMovementType.In)
                .SumAsync(m => (decimal?)m.Quantity) ?? 0;

            var totalOut = await query
                .Where(m => m.MovementType == ItemMovementType.Out)
                .SumAsync(m => (decimal?)m.Quantity) ?? 0;

            return totalIn - totalOut;
        }

        // 1. Depo ve Malzeme adlarıyla sunucu taraflı sayfalı hareket listesi
        [HttpGet]
        public async Task<ActionResult<object>> GetMovements(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50,
            [FromQuery] string? search = null,
            [FromQuery] int? warehouseId = null,
            [FromQuery] int? itemId = null,
            [FromQuery] int? movementType = null,
            [FromQuery] string? operationType = null,
            [FromQuery] DateTime? dateFrom = null,
            [FromQuery] DateTime? dateTo = null,
            [FromQuery] string? sortBy = null,
            [FromQuery] string? sortDirection = null,
            [FromQuery] int? id = null,
            [FromQuery] string? documentNo = null)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);
            search = search?.Trim();
            documentNo = documentNo?.Trim();

            var query = _context.ItemMovements
                .AsNoTracking()
                .Include(m => m.Warehouse)
                .Include(m => m.Item)
                .AsQueryable();

            if (id.HasValue) query = query.Where(m => m.Id == id.Value);
            if (!string.IsNullOrEmpty(documentNo)) query = query.Where(m => m.DocumentNo == documentNo);
            if (warehouseId.HasValue) query = query.Where(m => m.WarehouseId == warehouseId.Value);
            if (itemId.HasValue) query = query.Where(m => m.ItemId == itemId.Value);
            if (movementType.HasValue) query = query.Where(m => m.MovementType == (ItemMovementType)movementType.Value);
            if (string.Equals(operationType, "warehouse-transfer", StringComparison.OrdinalIgnoreCase))
                query = query.Where(m => m.DocumentNo.StartsWith("TRF-"));
            if (dateFrom.HasValue) query = query.Where(m => m.MovementDate >= dateFrom.Value);
            if (dateTo.HasValue) query = query.Where(m => m.MovementDate < dateTo.Value.Date.AddDays(1));
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(m =>
                    m.DocumentNo.Contains(search) ||
                    (m.Description ?? "").Contains(search) ||
                    (m.Item != null && (m.Item.Code.Contains(search) || m.Item.Name.Contains(search))) ||
                    (m.Warehouse != null && (m.Warehouse.Code.Contains(search) || m.Warehouse.Name.Contains(search))));
            }

            var descending = string.Equals(sortDirection, "desc", StringComparison.OrdinalIgnoreCase);
            IOrderedQueryable<ItemMovement> ordered = sortBy?.ToLowerInvariant() switch
            {
                "id" => descending ? query.OrderByDescending(m => m.Id) : query.OrderBy(m => m.Id),
                "documentno" => descending ? query.OrderByDescending(m => m.DocumentNo) : query.OrderBy(m => m.DocumentNo),
                "movementdate" => descending ? query.OrderByDescending(m => m.MovementDate).ThenByDescending(m => m.Id) : query.OrderBy(m => m.MovementDate).ThenBy(m => m.Id),
                "movementtype" => descending ? query.OrderByDescending(m => m.MovementType) : query.OrderBy(m => m.MovementType),
                "warehouse" => descending ? query.OrderByDescending(m => m.Warehouse!.Name).ThenByDescending(m => m.Id) : query.OrderBy(m => m.Warehouse!.Name).ThenBy(m => m.Id),
                "item" => descending ? query.OrderByDescending(m => m.Item!.Name).ThenByDescending(m => m.Id) : query.OrderBy(m => m.Item!.Name).ThenBy(m => m.Id),
                "quantity" => descending ? query.OrderByDescending(m => m.Quantity) : query.OrderBy(m => m.Quantity),
                "unitprice" => descending ? query.OrderByDescending(m => m.UnitPrice) : query.OrderBy(m => m.UnitPrice),
                "sourcetype" => descending ? query.OrderByDescending(m => m.SourceType) : query.OrderBy(m => m.SourceType),
                "description" => descending ? query.OrderByDescending(m => m.Description) : query.OrderBy(m => m.Description),
                _ => query.OrderByDescending(m => m.MovementDate).ThenByDescending(m => m.Id)
            };

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            page = totalPages == 0 ? 1 : Math.Min(page, totalPages);

            var movements = await ordered
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(m => new
                {
                    m.Id,
                    m.DocumentNo,
                    m.MovementDate,
                    m.MovementType,
                    m.WarehouseId,
                    WarehouseCode = m.Warehouse != null ? m.Warehouse.Code : "",
                    WarehouseName = m.Warehouse != null ? m.Warehouse.Name : "",
                    m.ItemId,
                    ItemCode = m.Item != null ? m.Item.Code : "",
                    ItemName = m.Item != null ? m.Item.Name : "",
                    ItemUnit = m.Item != null ? m.Item.Unit : "",
                    m.Quantity,
                    m.UnitPrice,
                    TotalAmount = m.Quantity * m.UnitPrice,
                    m.Description,
                    m.SourceType,
                    m.ExternalReferenceId,
                    m.CreatedAt
                })
                .ToListAsync();

            var transferDocuments = movements
                .Where(m => m.DocumentNo.StartsWith("TRF-", StringComparison.OrdinalIgnoreCase))
                .Select(m => m.DocumentNo)
                .Distinct()
                .ToList();

            var transferPairs = await _context.ItemMovements
                .AsNoTracking()
                .Include(m => m.Warehouse)
                .Where(m => transferDocuments.Contains(m.DocumentNo))
                .Select(m => new
                {
                    m.DocumentNo,
                    m.MovementType,
                    m.WarehouseId,
                    m.ItemId,
                    WarehouseCode = m.Warehouse != null ? m.Warehouse.Code : "",
                    WarehouseName = m.Warehouse != null ? m.Warehouse.Name : ""
                })
                .ToListAsync();

            var items = movements.Select(m =>
            {
                var pair = transferPairs.Where(t => t.DocumentNo == m.DocumentNo && t.ItemId == m.ItemId).ToList();
                var outMov = pair.FirstOrDefault(t => t.MovementType == ItemMovementType.Out);
                var inMov = pair.FirstOrDefault(t => t.MovementType == ItemMovementType.In);
                var isTransfer = m.DocumentNo.StartsWith("TRF-", StringComparison.OrdinalIgnoreCase);
                return new
                {
                    m.Id,
                    m.DocumentNo,
                    m.MovementDate,
                    m.MovementType,
                    m.WarehouseId,
                    m.WarehouseCode,
                    m.WarehouseName,
                    m.ItemId,
                    m.ItemCode,
                    m.ItemName,
                    m.ItemUnit,
                    m.Quantity,
                    m.UnitPrice,
                    m.TotalAmount,
                    m.Description,
                    m.SourceType,
                    m.ExternalReferenceId,
                    m.CreatedAt,
                    OperationType = isTransfer ? "warehouse-transfer" : (m.MovementType == ItemMovementType.In ? "stock-in" : "stock-out"),
                    OperationLabel = isTransfer ? "Depo Transferi" : (m.MovementType == ItemMovementType.In ? "+ Stok Girişi" : "- Stok Çıkışı"),
                    FromWarehouseId = isTransfer ? outMov?.WarehouseId : (m.MovementType == ItemMovementType.Out ? m.WarehouseId : (int?)null),
                    FromWarehouseCode = isTransfer ? outMov?.WarehouseCode : (m.MovementType == ItemMovementType.Out ? m.WarehouseCode : ""),
                    FromWarehouseName = isTransfer ? outMov?.WarehouseName : (m.MovementType == ItemMovementType.Out ? m.WarehouseName : ""),
                    ToWarehouseId = isTransfer ? inMov?.WarehouseId : (m.MovementType == ItemMovementType.In ? m.WarehouseId : (int?)null),
                    ToWarehouseCode = isTransfer ? inMov?.WarehouseCode : (m.MovementType == ItemMovementType.In ? m.WarehouseCode : ""),
                    ToWarehouseName = isTransfer ? inMov?.WarehouseName : (m.MovementType == ItemMovementType.In ? m.WarehouseName : "")
                };
            }).ToList();

            return Ok(new
            {
                totalCount,
                page,
                pageSize,
                totalPages,
                items
            });
        }

        // 2. Depo + Malzeme bazlı Anlık Stok Bakiyelerini hesapla
        [HttpGet("balances")]
        public async Task<ActionResult<IEnumerable<object>>> GetBalances()
        {
            var grouped = await _context.ItemMovements
                .GroupBy(m => new { m.WarehouseId, m.ItemId })
                .Select(g => new
                {
                    g.Key.WarehouseId,
                    g.Key.ItemId,
                    TotalIn = g.Where(x => x.MovementType == ItemMovementType.In).Sum(x => (decimal?)x.Quantity) ?? 0,
                    TotalOut = g.Where(x => x.MovementType == ItemMovementType.Out).Sum(x => (decimal?)x.Quantity) ?? 0
                })
                .ToListAsync();

            var warehouses = await _context.Warehouses.ToDictionaryAsync(w => w.Id);
            var items = await _context.Items.ToDictionaryAsync(i => i.Id);

            var result = grouped
                .Select(g =>
                {
                    warehouses.TryGetValue(g.WarehouseId, out var wh);
                    items.TryGetValue(g.ItemId, out var item);
                    var currentStock = g.TotalIn - g.TotalOut;
                    var minLevel = item?.MinimumStockLevel ?? 0;

                    return new
                    {
                        g.WarehouseId,
                        WarehouseCode = wh?.Code ?? "",
                        WarehouseName = wh?.Name ?? "",
                        g.ItemId,
                        ItemCode = item?.Code ?? "",
                        ItemName = item?.Name ?? "",
                        ItemUnit = item?.Unit ?? "",
                        g.TotalIn,
                        g.TotalOut,
                        CurrentStock = currentStock,
                        MinimumStockLevel = minLevel,
                        IsBelowMinimum = currentStock <= minLevel
                    };
                })
                .OrderBy(x => x.WarehouseCode)
                .ThenBy(x => x.ItemCode)
                .ToList();

            return Ok(result);
        }

        [HttpGet("stock")]
        public async Task<ActionResult<object>> GetStock([FromQuery] int warehouseId, [FromQuery] int itemId)
        {
            var currentStock = await GetStockExcludingIdsAsync(warehouseId, itemId);
            return Ok(new { warehouseId, itemId, currentStock });
        }

        [HttpPost("batch")]
        public async Task<ActionResult<object>> CreateMovementBatch([FromBody] ItemMovementBatchRequest request, CancellationToken cancellationToken)
        {
            if (request.Lines is null || request.Lines.Count == 0)
                return BadRequest(new { message = "En az bir malzeme satırı eklenmelidir." });
            if (request.MovementDate == default)
                return BadRequest(new { message = "İşlem tarihi zorunludur." });

            var isTransfer = string.Equals(request.OperationType, "warehouse-transfer", StringComparison.OrdinalIgnoreCase);
            if (!isTransfer && request.MovementType is not (ItemMovementType.In or ItemMovementType.Out))
                return BadRequest(new { message = "Geçerli bir stok hareket türü seçilmelidir." });
            if (isTransfer && request.FromWarehouseId == request.ToWarehouseId)
                return BadRequest(new { message = "Kaynak depo ile hedef depo aynı olamaz." });

            var warehouseIds = isTransfer
                ? new[] { request.FromWarehouseId, request.ToWarehouseId }
                : new[] { request.WarehouseId };
            if (warehouseIds.Any(id => id <= 0) ||
                !await _context.Warehouses.AnyAsync(w => w.Id == warehouseIds[0] && w.IsActive, cancellationToken) ||
                (isTransfer && !await _context.Warehouses.AnyAsync(w => w.Id == warehouseIds[1] && w.IsActive, cancellationToken)))
                return BadRequest(new { message = "Etkin bir depo seçilmelidir." });

            foreach (var line in request.Lines)
            {
                if (line.ItemId <= 0 || line.Quantity <= 0 || line.UnitPrice < 0)
                    return BadRequest(new { message = "Her malzeme satırında geçerli bir malzeme, sıfırdan büyük miktar ve negatif olmayan birim fiyat girilmelidir." });
                if (line.Description?.Length > 2000)
                    return BadRequest(new { message = "Satır açıklaması en fazla 2000 karakter olabilir." });
                if (!await _context.Items.AnyAsync(item => item.Id == line.ItemId && item.IsActive, cancellationToken))
                    return BadRequest(new { message = $"Satırdaki malzeme ({line.ItemId}) bulunamadı veya kullanım dışı." });
            }

            var stockOut = isTransfer || request.MovementType == ItemMovementType.Out;
            if (stockOut)
            {
                var warehouseId = isTransfer ? request.FromWarehouseId : request.WarehouseId;
                foreach (var group in request.Lines.GroupBy(line => line.ItemId))
                {
                    var currentStock = await GetStockExcludingIdsAsync(warehouseId, group.Key);
                    var requestedQuantity = group.Sum(line => line.Quantity);
                    if (currentStock < requestedQuantity)
                    {
                        var itemName = await _context.Items.Where(item => item.Id == group.Key).Select(item => item.Name).FirstAsync(cancellationToken);
                        return BadRequest(new { message = $"{itemName}: yetersiz stok. Mevcut miktar: {currentStock}, istenen: {requestedQuantity}." });
                    }
                }
            }

            var documentNo = string.IsNullOrWhiteSpace(request.DocumentNo)
                ? $"{(isTransfer ? "TRF" : "FIS")}-{DateTime.UtcNow:yyyyMMddHHmmssfff}"
                : request.DocumentNo.Trim();
            if (isTransfer)
            {
                if (!documentNo.StartsWith("TRF-", StringComparison.OrdinalIgnoreCase)) documentNo = $"TRF-{documentNo}";
                if (await _context.ItemMovements.AnyAsync(movement => movement.DocumentNo == documentNo, cancellationToken))
                    return BadRequest(new { message = $"'{documentNo}' belge numarası daha önce kullanılmış." });
            }

            var createdAt = DateTime.UtcNow;
            var movements = request.Lines.SelectMany(line =>
            {
                var description = string.IsNullOrWhiteSpace(line.Description) ? request.Description : line.Description;
                var from = new ItemMovement
                {
                    DocumentNo = documentNo,
                    MovementDate = request.MovementDate,
                    MovementType = isTransfer ? ItemMovementType.Out : request.MovementType,
                    WarehouseId = isTransfer ? request.FromWarehouseId : request.WarehouseId,
                    ItemId = line.ItemId,
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    Description = description,
                    SourceType = request.SourceType,
                    ExternalReferenceId = request.ExternalReferenceId,
                    CreatedAt = createdAt,
                };
                if (!isTransfer) return new[] { from };

                var to = new ItemMovement
                {
                    DocumentNo = documentNo,
                    MovementDate = request.MovementDate,
                    MovementType = ItemMovementType.In,
                    WarehouseId = request.ToWarehouseId,
                    ItemId = line.ItemId,
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    Description = description,
                    SourceType = request.SourceType,
                    ExternalReferenceId = request.ExternalReferenceId,
                    CreatedAt = createdAt,
                };
                return new[] { from, to };
            }).ToList();

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            _context.ItemMovements.AddRange(movements);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Ok(new { documentNo, count = request.Lines.Count });
        }

        // 3. Yeni stok giriş / çıkış hareketi ekle
        [HttpPost]
        public async Task<ActionResult<ItemMovement>> CreateMovement(ItemMovement movement)
        {
            if (movement.Quantity <= 0)
                return BadRequest("Miktar 0'dan büyük olmalıdır.");

            var warehouseExists = await _context.Warehouses.AnyAsync(w => w.Id == movement.WarehouseId);
            var itemExists = await _context.Items.AnyAsync(i => i.Id == movement.ItemId);
            if (!warehouseExists || !itemExists)
                return BadRequest("Geçerli bir Depo ve Malzeme seçilmelidir.");

            if (movement.MovementType == ItemMovementType.Out)
            {
                var currentStock = await GetStockExcludingIdsAsync(movement.WarehouseId, movement.ItemId);
                if (currentStock < movement.Quantity)
                    return BadRequest($"Yetersiz stok! Bu depodaki mevcut miktar: {currentStock}");
            }

            if (string.IsNullOrWhiteSpace(movement.DocumentNo))
                movement.DocumentNo = $"FIS-{DateTime.UtcNow:yyyyMMddHHmmss}";

            movement.CreatedAt = DateTime.UtcNow;
            _context.ItemMovements.Add(movement);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetMovements), new { id = movement.Id }, movement);
        }

        // 4. Var olan stok hareketini güncelle
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateMovement(int id, ItemMovement updated)
        {
            var existing = await _context.ItemMovements.FindAsync(id);
            if (existing == null || !existing.IsActive)
                return NotFound("Stok hareketi bulunamadı.");

            if (updated.Quantity <= 0)
                return BadRequest("Miktar 0'dan büyük olmalıdır.");

            if (existing.WarehouseId != updated.WarehouseId || existing.ItemId != updated.ItemId)
            {
                var oldRemaining = await GetStockExcludingIdsAsync(existing.WarehouseId, existing.ItemId, id);
                if (oldRemaining < 0)
                    return BadRequest("Bu hareketin deposu/malzemesi değiştirilirse eski depodaki stok eksiye düşüyor.");
            }

            var netWithoutThis = await GetStockExcludingIdsAsync(updated.WarehouseId, updated.ItemId, id);
            var delta = updated.MovementType == ItemMovementType.In ? updated.Quantity : -updated.Quantity;

            if (netWithoutThis + delta < 0)
                return BadRequest($"Yetersiz stok! Bu değişiklik yapılırsa stok eksiye düşer (Mevcut: {netWithoutThis}).");

            existing.DocumentNo = string.IsNullOrWhiteSpace(updated.DocumentNo)
                ? existing.DocumentNo
                : updated.DocumentNo.Trim();
            existing.MovementDate = updated.MovementDate;
            existing.MovementType = updated.MovementType;
            existing.WarehouseId = updated.WarehouseId;
            existing.ItemId = updated.ItemId;
            existing.Quantity = updated.Quantity;
            existing.UnitPrice = updated.UnitPrice;
            existing.Description = updated.Description;
            existing.SourceType = updated.SourceType;
            existing.ExternalReferenceId = updated.ExternalReferenceId;

            await _context.SaveChangesAsync();
            return Ok(existing);
        }

        // 5. Depo Transfer kayıtlarını listele (GET: api/itemmovements/transfers)
        [HttpGet("transfers")]
        public async Task<ActionResult<IEnumerable<object>>> GetTransfers()
        {
            var trfMovements = await _context.ItemMovements
                .Include(m => m.Warehouse)
                .Include(m => m.Item)
                .Where(m => m.DocumentNo.StartsWith("TRF-"))
                .OrderByDescending(m => m.MovementDate)
                .ThenByDescending(m => m.Id)
                .ToListAsync();

            var transfers = trfMovements
                .GroupBy(m => new { m.DocumentNo, m.ItemId })
                .Select(g =>
                {
                    var outMov = g.FirstOrDefault(x => x.MovementType == ItemMovementType.Out);
                    var inMov = g.FirstOrDefault(x => x.MovementType == ItemMovementType.In);
                    var refMov = outMov ?? inMov!;

                    return new
                    {
                        DocumentNo = g.Key.DocumentNo,
                        MovementDate = refMov.MovementDate,
                        FromWarehouseId = outMov?.WarehouseId ?? 0,
                        FromWarehouseCode = outMov?.Warehouse?.Code ?? "",
                        FromWarehouseName = outMov?.Warehouse?.Name ?? "",
                        ToWarehouseId = inMov?.WarehouseId ?? 0,
                        ToWarehouseCode = inMov?.Warehouse?.Code ?? "",
                        ToWarehouseName = inMov?.Warehouse?.Name ?? "",
                        ItemId = refMov.ItemId,
                        ItemCode = refMov.Item?.Code ?? "",
                        ItemName = refMov.Item?.Name ?? "",
                        ItemUnit = refMov.Item?.Unit ?? "",
                        Quantity = g.Where(x => x.MovementType == ItemMovementType.Out).Sum(x => x.Quantity),
                        UnitPrice = refMov.UnitPrice,
                        Description = refMov.Description,
                        SourceType = refMov.SourceType,
                        ExternalReferenceId = refMov.ExternalReferenceId
                    };
                })
                .ToList();

            return Ok(transfers);
        }

        // 6. Yeni Depo Transferi yap (POST: api/itemmovements/transfer)
        [HttpPost("transfer")]
        public async Task<IActionResult> CreateTransfer(TransferRequest req)
        {
            if (req.Quantity <= 0)
                return BadRequest("Transfer miktarı 0'dan büyük olmalıdır.");

            if (req.FromWarehouseId == req.ToWarehouseId)
                return BadRequest("Kaynak depo ile hedef depo aynı olamaz.");

            var fromExists = await _context.Warehouses.AnyAsync(w => w.Id == req.FromWarehouseId);
            var toExists = await _context.Warehouses.AnyAsync(w => w.Id == req.ToWarehouseId);
            var itemExists = await _context.Items.AnyAsync(i => i.Id == req.ItemId);

            if (!fromExists || !toExists || !itemExists)
                return BadRequest("Geçerli Kaynak Depo, Hedef Depo ve Malzeme seçilmelidir.");

            var currentStock = await GetStockExcludingIdsAsync(req.FromWarehouseId, req.ItemId);
            if (currentStock < req.Quantity)
                return BadRequest($"Kaynak depoda yetersiz stok! Mevcut miktar: {currentStock}");

            var docNo = string.IsNullOrWhiteSpace(req.DocumentNo)
                ? $"TRF-{DateTime.UtcNow:yyyyMMddHHmmssfff}"
                : (req.DocumentNo.Trim().StartsWith("TRF-") ? req.DocumentNo.Trim() : $"TRF-{req.DocumentNo.Trim()}");

            if (await _context.ItemMovements.AnyAsync(m => m.DocumentNo == docNo))
                return BadRequest($"'{docNo}' belge numarası daha önce kullanılmış.");

            using var transaction = await _context.Database.BeginTransactionAsync();

            var outMovement = new ItemMovement
            {
                DocumentNo = docNo,
                MovementDate = req.MovementDate,
                MovementType = ItemMovementType.Out,
                WarehouseId = req.FromWarehouseId,
                ItemId = req.ItemId,
                Quantity = req.Quantity,
                UnitPrice = req.UnitPrice,
                Description = req.Description,
                SourceType = req.SourceType,
                ExternalReferenceId = req.ExternalReferenceId,
                CreatedAt = DateTime.UtcNow
            };

            var inMovement = new ItemMovement
            {
                DocumentNo = docNo,
                MovementDate = req.MovementDate,
                MovementType = ItemMovementType.In,
                WarehouseId = req.ToWarehouseId,
                ItemId = req.ItemId,
                Quantity = req.Quantity,
                UnitPrice = req.UnitPrice,
                Description = req.Description,
                SourceType = req.SourceType,
                ExternalReferenceId = req.ExternalReferenceId,
                CreatedAt = DateTime.UtcNow
            };

            _context.ItemMovements.AddRange(outMovement, inMovement);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new { DocumentNo = docNo });
        }

        // 7. Var olan Depo Transferini güncelle (PUT: api/itemmovements/transfer/{documentNo})
        [HttpPut("transfer/{documentNo}")]
        public async Task<IActionResult> UpdateTransfer(string documentNo, TransferRequest req)
        {
            if (req.Quantity <= 0)
                return BadRequest("Transfer miktarı 0'dan büyük olmalıdır.");

            if (req.FromWarehouseId == req.ToWarehouseId)
                return BadRequest("Kaynak depo ile hedef depo aynı olamaz.");

            var outMov = await _context.ItemMovements
                .FirstOrDefaultAsync(m => m.DocumentNo == documentNo && m.MovementType == ItemMovementType.Out);
            var inMov = await _context.ItemMovements
                .FirstOrDefaultAsync(m => m.DocumentNo == documentNo && m.MovementType == ItemMovementType.In);

            if (outMov == null || inMov == null)
                return NotFound("Transfer kaydı bulunamadı.");

            var affectedPairs = new HashSet<(int WarehouseId, int ItemId)>
            {
                (outMov.WarehouseId, outMov.ItemId),
                (inMov.WarehouseId, inMov.ItemId),
                (req.FromWarehouseId, req.ItemId),
                (req.ToWarehouseId, req.ItemId)
            };

            foreach (var pair in affectedPairs)
            {
                var baseStock = await GetStockExcludingIdsAsync(pair.WarehouseId, pair.ItemId, outMov.Id, inMov.Id);
                decimal delta = 0;
                if (pair.WarehouseId == req.FromWarehouseId && pair.ItemId == req.ItemId) delta -= req.Quantity;
                if (pair.WarehouseId == req.ToWarehouseId && pair.ItemId == req.ItemId) delta += req.Quantity;

                if (baseStock + delta < 0)
                    return BadRequest($"Yetersiz stok! Bu değişiklik yapılırsa depodaki stok eksiye düşer (Mevcut: {baseStock}).");
            }

            using var transaction = await _context.Database.BeginTransactionAsync();

            outMov.MovementDate = req.MovementDate;
            outMov.WarehouseId = req.FromWarehouseId;
            outMov.ItemId = req.ItemId;
            outMov.Quantity = req.Quantity;
            outMov.UnitPrice = req.UnitPrice;
            outMov.Description = req.Description;
            outMov.SourceType = req.SourceType;
            outMov.ExternalReferenceId = req.ExternalReferenceId;

            inMov.MovementDate = req.MovementDate;
            inMov.WarehouseId = req.ToWarehouseId;
            inMov.ItemId = req.ItemId;
            inMov.Quantity = req.Quantity;
            inMov.UnitPrice = req.UnitPrice;
            inMov.Description = req.Description;
            inMov.SourceType = req.SourceType;
            inMov.ExternalReferenceId = req.ExternalReferenceId;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new { DocumentNo = documentNo });
        }

        [HttpPut("transfer/{documentNo}/{itemId:int}")]
        public async Task<IActionResult> UpdateTransferLine(
            string documentNo,
            int itemId,
            [FromBody] TransferRequest request,
            CancellationToken cancellationToken)
        {
            if (request.Quantity <= 0)
                return BadRequest(new { message = "Transfer miktarı 0'dan büyük olmalıdır." });
            if (request.FromWarehouseId == request.ToWarehouseId)
                return BadRequest(new { message = "Kaynak depo ile hedef depo aynı olamaz." });

            var oldLines = await _context.ItemMovements
                .Where(movement => movement.DocumentNo == documentNo && movement.ItemId == itemId)
                .ToListAsync(cancellationToken);
            if (!oldLines.Any(movement => movement.MovementType == ItemMovementType.Out) ||
                !oldLines.Any(movement => movement.MovementType == ItemMovementType.In))
                return NotFound(new { message = "Transfer malzeme satırı bulunamadı." });

            if (!await _context.Warehouses.AnyAsync(warehouse => warehouse.Id == request.FromWarehouseId && warehouse.IsActive, cancellationToken) ||
                !await _context.Warehouses.AnyAsync(warehouse => warehouse.Id == request.ToWarehouseId && warehouse.IsActive, cancellationToken) ||
                !await _context.Items.AnyAsync(item => item.Id == request.ItemId && item.IsActive, cancellationToken))
                return BadRequest(new { message = "Etkin bir kaynak depo, hedef depo ve malzeme seçilmelidir." });

            var oldIds = oldLines.Select(movement => movement.Id).ToArray();
            var stock = await GetStockExcludingIdsAsync(request.FromWarehouseId, request.ItemId, oldIds);
            if (stock < request.Quantity)
                return BadRequest(new { message = $"Kaynak depoda yetersiz stok! Mevcut miktar: {stock}" });

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            foreach (var movement in oldLines)
                movement.IsActive = false;
            var description = request.Description;
            var createdAt = DateTime.UtcNow;
            _context.ItemMovements.AddRange(
                new ItemMovement
                {
                    DocumentNo = documentNo,
                    MovementDate = request.MovementDate,
                    MovementType = ItemMovementType.Out,
                    WarehouseId = request.FromWarehouseId,
                    ItemId = request.ItemId,
                    Quantity = request.Quantity,
                    UnitPrice = request.UnitPrice,
                    Description = description,
                    SourceType = request.SourceType,
                    ExternalReferenceId = request.ExternalReferenceId,
                    CreatedAt = createdAt,
                },
                new ItemMovement
                {
                    DocumentNo = documentNo,
                    MovementDate = request.MovementDate,
                    MovementType = ItemMovementType.In,
                    WarehouseId = request.ToWarehouseId,
                    ItemId = request.ItemId,
                    Quantity = request.Quantity,
                    UnitPrice = request.UnitPrice,
                    Description = description,
                    SourceType = request.SourceType,
                    ExternalReferenceId = request.ExternalReferenceId,
                    CreatedAt = createdAt,
                });
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { DocumentNo = documentNo });
        }

        // 8. Belirli bir malzemenin hareketlerini SAYFA SAYFA getir (Sunucu Taraflı Pagination)
        [HttpGet("by-item/{itemId}")]
        public async Task<ActionResult<object>> GetMovementsByItem(
            int itemId,
            [FromQuery] int? warehouseId = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 10;

            var query = _context.ItemMovements
                .Include(m => m.Warehouse)
                .Where(m => m.ItemId == itemId);

            if (warehouseId.HasValue)
            {
                query = query.Where(m => m.WarehouseId == warehouseId.Value);
            }

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            var items = await query
                .OrderByDescending(m => m.MovementDate)
                .ThenByDescending(m => m.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(m => new
                {
                    m.Id,
                    m.DocumentNo,
                    m.MovementDate,
                    m.MovementType,
                    m.WarehouseId,
                    WarehouseCode = m.Warehouse != null ? m.Warehouse.Code : "",
                    WarehouseName = m.Warehouse != null ? m.Warehouse.Name : "",
                    m.ItemId,
                    m.Quantity,
                    m.UnitPrice,
                    TotalAmount = m.Quantity * m.UnitPrice,
                    m.Description,
                    m.SourceType
                })
                .ToListAsync();

            return Ok(new
            {
                totalCount,
                page,
                pageSize,
                totalPages,
                items
            });
        }
    }

    public class TransferRequest
    {
        public string? DocumentNo { get; set; }
        public DateTime MovementDate { get; set; } = DateTime.UtcNow;
        public int FromWarehouseId { get; set; }
        public int ToWarehouseId { get; set; }
        public int ItemId { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; } = 0;
        public string? Description { get; set; }
        public DataSourceType SourceType { get; set; } = DataSourceType.Manual;
        public string? ExternalReferenceId { get; set; }
    }

    public sealed class ItemMovementBatchRequest
    {
        public string? DocumentNo { get; set; }
        public DateTime MovementDate { get; set; } = DateTime.UtcNow;
        public string? OperationType { get; set; }
        public ItemMovementType MovementType { get; set; } = ItemMovementType.In;
        public int WarehouseId { get; set; }
        public int FromWarehouseId { get; set; }
        public int ToWarehouseId { get; set; }
        public string? Description { get; set; }
        public DataSourceType SourceType { get; set; } = DataSourceType.Manual;
        public string? ExternalReferenceId { get; set; }
        public List<ItemMovementBatchLineRequest>? Lines { get; set; }
    }

    public sealed class ItemMovementBatchLineRequest
    {
        public int ItemId { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public string? Description { get; set; }
    }
}