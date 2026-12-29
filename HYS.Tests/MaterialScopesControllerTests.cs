using HYS.Controllers;
using HYS.Data;
using HYS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HYS.Tests;

[TestClass]
public sealed class MaterialScopesControllerTests
{
    [TestMethod]
    public async Task CreateAndUpdatePersistMaterialScopeFields()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        await using var db = new AppDbContext(options);
        await CreateSchemaAsync(db);
        var controller = new MaterialScopesController(db);

        var created = await controller.Create(
            new SaveMaterialScopeRequest(" OPS ", " Operasyon ", true),
            CancellationToken.None);
        Assert.IsInstanceOfType(created.Result, typeof(CreatedAtActionResult));
        var value = (MaterialScope)((CreatedAtActionResult)created.Result!).Value!;
        Assert.AreEqual("OPS", value.Code);
        Assert.AreEqual("Operasyon", value.Name);
        Assert.IsTrue(value.IsActive);

        var updated = await controller.Update(
            value.Id,
            new SaveMaterialScopeRequest("PROD", "Üretim", false),
            CancellationToken.None);
        Assert.IsInstanceOfType(updated, typeof(OkObjectResult));
        var persisted = await db.MaterialScopes.AsNoTracking().SingleAsync();
        Assert.AreEqual("PROD", persisted.Code);
        Assert.AreEqual("Üretim", persisted.Name);
        Assert.IsFalse(persisted.IsActive);
    }

    [TestMethod]
    public async Task CreateRejectsDuplicateScopeCodes()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        await using var db = new AppDbContext(options);
        await CreateSchemaAsync(db);
        var controller = new MaterialScopesController(db);
        var request = new SaveMaterialScopeRequest("OPS", "Operasyon", true);

        await controller.Create(request, CancellationToken.None);
        var duplicate = await controller.Create(request, CancellationToken.None);

        Assert.IsInstanceOfType(duplicate.Result, typeof(ConflictObjectResult));
        Assert.AreEqual(1, await db.MaterialScopes.CountAsync());
    }

    private static Task<int> CreateSchemaAsync(AppDbContext db) =>
        db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE MaterialScopes (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                Code TEXT NOT NULL,
                Name TEXT NOT NULL,
                IsActive INTEGER NOT NULL
            );
            CREATE UNIQUE INDEX IX_MaterialScopes_Code ON MaterialScopes (Code);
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
