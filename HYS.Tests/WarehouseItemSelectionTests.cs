using HYS.Controllers;
using HYS.Data;
using HYS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HYS.Tests;

[TestClass]
public sealed class WarehouseItemSelectionTests
{
    [TestMethod]
    public async Task PagedItemPickerSearchesActiveItemsAndReturnsPages()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateContext(connection);
        await AddItemAsync(db, 1, "A-100", "Anchor bolt");
        await AddItemAsync(db, 2, "A-200", "Anchor pin");
        await AddItemAsync(db, 3, "I-300", "Inactive item", isActive: false);

        var result = await new ItemsController(db).GetPagedItems("Anchor", page: 1, pageSize: 1);
        var ok = result.Result as OkObjectResult;
        Assert.IsNotNull(ok);
        var page = (ItemPickerPageDto)ok!.Value!;

        Assert.AreEqual(2, page.TotalCount);
        Assert.AreEqual(1, page.Items.Count);
        Assert.AreEqual(2, page.TotalPages);
    }

    [TestMethod]
    public async Task WarehouseFilterReturnsActiveItemsRecordedInThatWarehouseWithTheirBalance()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateContext(connection);
        await AddItemAsync(db, 1, "A-100", "Anchor bolt");
        await AddItemAsync(db, 2, "B-200", "Washer");
        await AddItemAsync(db, 3, "C-300", "Inactive item", isActive: false);
        await AddMovementAsync(db, 1, 10, ItemMovementType.In, 12);
        await AddMovementAsync(db, 1, 10, ItemMovementType.Out, 3);
        await AddMovementAsync(db, 2, 20, ItemMovementType.In, 7);
        await AddMovementAsync(db, 3, 10, ItemMovementType.In, 5);

        var result = await new ItemsController(db).GetWarehouseItems(10);
        var page = GetPage(result);

        Assert.AreEqual(1, page.TotalCount);
        Assert.AreEqual(1, page.Items.Count);
        Assert.AreEqual(1, page.Items[0].Id);
        Assert.AreEqual(9m, page.Items[0].CurrentStock);
    }

    [TestMethod]
    public async Task WarehouseWithoutMovementRecordsReturnsAnEmptyPage()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateContext(connection);
        await AddItemAsync(db, 1, "A-100", "Anchor bolt");
        await AddMovementAsync(db, 1, 10, ItemMovementType.In, 12);

        var result = await new ItemsController(db).GetWarehouseItems(99);
        var page = GetPage(result);

        Assert.AreEqual(0, page.TotalCount);
        Assert.AreEqual(0, page.TotalPages);
        Assert.AreEqual(0, page.Items.Count);
    }

    [TestMethod]
    public async Task SearchAndPaginationAreAppliedOnTheWarehouseItemQuery()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateContext(connection);
        for (var id = 1; id <= 5; id++)
        {
            await AddItemAsync(db, id, $"M-{id}", id == 5 ? "Washer" : $"Bolt {id}");
            await AddMovementAsync(db, id, 10, ItemMovementType.In, id);
        }

        var result = await new ItemsController(db).GetWarehouseItems(10, "Bolt", page: 2, pageSize: 2);
        var page = GetPage(result);

        Assert.AreEqual(4, page.TotalCount);
        Assert.AreEqual(2, page.TotalPages);
        Assert.AreEqual(2, page.Page);
        Assert.AreEqual(2, page.Items.Count);
        Assert.AreEqual(3, page.Items[0].Id);
        Assert.AreEqual(4, page.Items[1].Id);
    }

    [TestMethod]
    public async Task LargeResultReturnsOnlyTheRequestedPageAndTotalCount()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var db = CreateContext(connection);
        await SeedLargeWarehouseAsync(connection);

        var result = await new ItemsController(db).GetWarehouseItems(10, page: 3, pageSize: 25);
        var page = GetPage(result);

        Assert.AreEqual(1001, page.TotalCount);
        Assert.AreEqual(41, page.TotalPages);
        Assert.AreEqual(25, page.Items.Count);
        Assert.AreEqual(51, page.Items[0].Id);
        Assert.AreEqual(75, page.Items[^1].Id);
    }

    private static WarehouseItemsPageDto GetPage(ActionResult<WarehouseItemsPageDto> result)
    {
        Assert.IsInstanceOfType(result.Result, typeof(OkObjectResult));
        return (WarehouseItemsPageDto)((OkObjectResult)result.Result!).Value!;
    }

    private static async Task<SqliteConnection> CreateDatabaseAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        await using var db = new AppDbContext(options);
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE Items (
                Id INTEGER NOT NULL PRIMARY KEY,
                Code TEXT NOT NULL,
                Name TEXT NOT NULL,
                Unit TEXT NOT NULL,
                IsActive INTEGER NOT NULL
            );
            CREATE TABLE StockMovements (
                Id INTEGER NOT NULL PRIMARY KEY,
                WarehouseId INTEGER NOT NULL,
                ItemId INTEGER NOT NULL,
                MovementType INTEGER NOT NULL,
                Quantity NUMERIC NOT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1
            );
            CREATE INDEX IX_StockMovements_WarehouseId ON StockMovements(WarehouseId);
            CREATE INDEX IX_StockMovements_ItemId ON StockMovements(ItemId);
            """);
        return connection;
    }

    private static AppDbContext CreateContext(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        return new AppDbContext(options);
    }

    private static async Task SeedLargeWarehouseAsync(SqliteConnection connection)
    {
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync();
        await using var itemCommand = connection.CreateCommand();
        itemCommand.Transaction = transaction;
        itemCommand.CommandText = "INSERT INTO Items (Id, Code, Name, Unit, IsActive) VALUES ($id, $code, $name, 'Adet', 1)";
        var itemId = itemCommand.Parameters.AddWithValue("$id", 0);
        var itemCode = itemCommand.Parameters.AddWithValue("$code", "");
        var itemName = itemCommand.Parameters.AddWithValue("$name", "");

        await using var movementCommand = connection.CreateCommand();
        movementCommand.Transaction = transaction;
        movementCommand.CommandText = "INSERT INTO StockMovements (Id, WarehouseId, ItemId, MovementType, Quantity) VALUES ($id, 10, $itemId, 1, 1)";
        var movementId = movementCommand.Parameters.AddWithValue("$id", 0);
        var movementItemId = movementCommand.Parameters.AddWithValue("$itemId", 0);

        for (var id = 1; id <= 1001; id++)
        {
            itemId.Value = id;
            itemCode.Value = $"ITEM-{id:D4}";
            itemName.Value = $"Item {id}";
            await itemCommand.ExecuteNonQueryAsync();

            movementId.Value = id;
            movementItemId.Value = id;
            await movementCommand.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
    }

    private static Task<int> AddItemAsync(AppDbContext db, int id, string code, string name, bool isActive = true)
    {
        const string unit = "Adet";
        return db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO Items (Id, Code, Name, Unit, IsActive) VALUES ({id}, {code}, {name}, {unit}, {isActive})");
    }

    private static Task<int> AddMovementAsync(AppDbContext db, int itemId, int warehouseId, ItemMovementType type, decimal quantity) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO StockMovements (Id, WarehouseId, ItemId, MovementType, Quantity) VALUES ({itemId * 10 + (int)type}, {warehouseId}, {itemId}, {(int)type}, {quantity})");
}
