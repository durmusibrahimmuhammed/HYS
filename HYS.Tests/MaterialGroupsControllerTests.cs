using HYS.Controllers;
using HYS.Data;
using HYS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HYS.Tests;

[TestClass]
public sealed class MaterialGroupsControllerTests
{
    [TestMethod]
    public async Task CreateAndUpdatePersistGroupAndLinkedScope()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        await using var db = new AppDbContext(options);
        await CreateSchemaAsync(db);
        var scope = new MaterialScope { Code = "OPS", Name = "Operasyon", IsActive = true };
        db.MaterialScopes.Add(scope);
        await db.SaveChangesAsync();
        var controller = new MaterialGroupsController(db);

        var created = await controller.Create(
            new SaveMaterialGroupRequest(" RAW ", " Hammadde ", true, scope.Id),
            CancellationToken.None);
        Assert.IsInstanceOfType(created.Result, typeof(CreatedAtActionResult));
        var createdValue = (MaterialGroupDto)((CreatedAtActionResult)created.Result!).Value!;
        Assert.AreEqual("RAW", createdValue.Code);
        Assert.AreEqual("Hammadde", createdValue.Name);
        Assert.AreEqual(scope.Id, createdValue.MaterialScopeId);
        Assert.AreEqual("OPS", createdValue.ScopeCode);

        var updated = await controller.Update(
            createdValue.Id,
            new SaveMaterialGroupRequest("FIN", "Mamül", false, scope.Id),
            CancellationToken.None);
        Assert.IsInstanceOfType(updated.Result, typeof(OkObjectResult));
        var persisted = await db.MaterialGroups.AsNoTracking().SingleAsync();
        Assert.AreEqual("FIN", persisted.Code);
        Assert.AreEqual("Mamül", persisted.Name);
        Assert.IsFalse(persisted.IsActive);
        Assert.AreEqual(scope.Id, persisted.MaterialScopeId);
    }

    [TestMethod]
    public async Task CreateRequiresAnActiveScopeAndUniqueCodeWithinThatScope()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        await using var db = new AppDbContext(options);
        await CreateSchemaAsync(db);
        var activeScope = new MaterialScope { Code = "OPS", Name = "Operasyon", IsActive = true };
        var inactiveScope = new MaterialScope { Code = "OLD", Name = "Pasif kapsam", IsActive = false };
        db.MaterialScopes.AddRange(activeScope, inactiveScope);
        await db.SaveChangesAsync();
        var controller = new MaterialGroupsController(db);

        var request = new SaveMaterialGroupRequest("RAW", "Hammadde", true, activeScope.Id);
        await controller.Create(request, CancellationToken.None);
        var duplicate = await controller.Create(request, CancellationToken.None);
        var inactive = await controller.Create(
            new SaveMaterialGroupRequest("OLD-GROUP", "Eski grup", true, inactiveScope.Id),
            CancellationToken.None);

        Assert.IsInstanceOfType(duplicate.Result, typeof(ConflictObjectResult));
        Assert.IsInstanceOfType(inactive.Result, typeof(BadRequestObjectResult));
        Assert.AreEqual(1, await db.MaterialGroups.CountAsync());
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
            CREATE TABLE MaterialGroups (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                Code TEXT NOT NULL,
                Name TEXT NOT NULL,
                IsActive INTEGER NOT NULL,
                MaterialScopeId INTEGER NOT NULL,
                FOREIGN KEY (MaterialScopeId) REFERENCES MaterialScopes (Id) ON DELETE RESTRICT
            );
            CREATE UNIQUE INDEX IX_MaterialGroups_MaterialScopeId_Code ON MaterialGroups (MaterialScopeId, Code);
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
