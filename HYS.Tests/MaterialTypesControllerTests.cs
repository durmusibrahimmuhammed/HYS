using HYS.Controllers;
using HYS.Data;
using HYS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HYS.Tests;

[TestClass]
public sealed class MaterialTypesControllerTests
{
    [TestMethod]
    public async Task CreateAndUpdatePersistAllMaterialTypeFields()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        await using var db = new AppDbContext(options);
        await CreateSchemaAsync(db);
        var controller = new MaterialTypesController(db);

        var created = await controller.Create(
            new SaveMaterialTypeRequest(" RAW ", " Hammadde ", true, " MAT "),
            CancellationToken.None);
        Assert.IsInstanceOfType(created.Result, typeof(CreatedAtActionResult));
        var createdValue = (MaterialType)((CreatedAtActionResult)created.Result!).Value!;
        Assert.AreEqual("RAW", createdValue.Code);
        Assert.AreEqual("Hammadde", createdValue.Name);
        Assert.AreEqual("MAT", createdValue.TypeCode);

        var updated = await controller.Update(
            createdValue.Id,
            new SaveMaterialTypeRequest("FIN", "Mamül", false, "URUN"),
            CancellationToken.None);
        Assert.IsInstanceOfType(updated, typeof(OkObjectResult));
        var persisted = await db.MaterialTypes.AsNoTracking().SingleAsync();
        Assert.AreEqual("FIN", persisted.Code);
        Assert.AreEqual("Mamül", persisted.Name);
        Assert.IsFalse(persisted.IsActive);
        Assert.AreEqual("URUN", persisted.TypeCode);
    }

    [TestMethod]
    public async Task CreateRejectsDuplicateCodes()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        await using var db = new AppDbContext(options);
        await CreateSchemaAsync(db);
        var controller = new MaterialTypesController(db);
        var request = new SaveMaterialTypeRequest("RAW", "Hammadde", true, "MAT");

        await controller.Create(request, CancellationToken.None);
        var duplicate = await controller.Create(request, CancellationToken.None);

        Assert.IsInstanceOfType(duplicate.Result, typeof(ConflictObjectResult));
        Assert.AreEqual(1, await db.MaterialTypes.CountAsync());
    }

    private static Task<int> CreateSchemaAsync(AppDbContext db) =>
        db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE MaterialTypes (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                Code TEXT NOT NULL,
                Name TEXT NOT NULL,
                IsActive INTEGER NOT NULL,
                TypeCode TEXT NOT NULL
            );
            CREATE UNIQUE INDEX IX_MaterialTypes_Code ON MaterialTypes (Code);
            CREATE TABLE AuditLogs (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                EntityName TEXT NOT NULL,
                EntityId TEXT NOT NULL,
                Action TEXT NOT NULL,
                ChangedAtUtc TEXT NOT NULL,
                ChangedByUserId INTEGER NULL,
                ChangedByUserName TEXT NOT NULL,
                ChangedFieldsJson TEXT NOT NULL,
                OldValuesJson TEXT NULL,
                NewValuesJson TEXT NULL
            );
            """);
}
