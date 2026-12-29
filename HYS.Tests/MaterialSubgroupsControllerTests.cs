using HYS.Controllers;
using HYS.Data;
using HYS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HYS.Tests;

[TestClass]
public sealed class MaterialSubgroupsControllerTests
{
    [TestMethod]
    public async Task CreateAndUpdatePersistSubgroupAndParentGroup()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        await using var db = new AppDbContext(options);
        await CreateSchemaAsync(db);
        var scope = new MaterialScope { Code = "OPS", Name = "Operasyon", IsActive = true };
        db.MaterialScopes.Add(scope);
        await db.SaveChangesAsync();
        var group = new MaterialGroup
        {
            Code = "RAW",
            Name = "Hammadde",
            IsActive = true,
            MaterialScopeId = scope.Id,
        };
        db.MaterialGroups.Add(group);
        await db.SaveChangesAsync();
        var controller = new MaterialSubgroupsController(db);

        var created = await controller.Create(
            new SaveMaterialSubgroupRequest(" METAL ", " Metal ", true, group.Id),
            CancellationToken.None);
        Assert.IsInstanceOfType(created.Result, typeof(CreatedAtActionResult));
        var value = (MaterialSubgroupDto)((CreatedAtActionResult)created.Result!).Value!;
        Assert.AreEqual("METAL", value.Code);
        Assert.AreEqual("Metal", value.Name);
        Assert.AreEqual(group.Id, value.MaterialGroupId);
        Assert.AreEqual("RAW", value.GroupCode);
        Assert.AreEqual("OPS", value.ScopeCode);

        var updated = await controller.Update(
            value.Id,
            new SaveMaterialSubgroupRequest("WIRE", "Tel", false, group.Id),
            CancellationToken.None);
        Assert.IsInstanceOfType(updated.Result, typeof(OkObjectResult));
        var persisted = await db.MaterialSubgroups.AsNoTracking().SingleAsync();
        Assert.AreEqual("WIRE", persisted.Code);
        Assert.AreEqual("Tel", persisted.Name);
        Assert.IsFalse(persisted.IsActive);
        Assert.AreEqual(group.Id, persisted.MaterialGroupId);
    }

    [TestMethod]
    public async Task CreateRequiresActiveParentAndUniqueCodeWithinThatGroup()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        await using var db = new AppDbContext(options);
        await CreateSchemaAsync(db);
        var scope = new MaterialScope { Code = "OPS", Name = "Operasyon", IsActive = true };
        db.MaterialScopes.Add(scope);
        await db.SaveChangesAsync();
        var activeGroup = new MaterialGroup
        {
            Code = "RAW",
            Name = "Hammadde",
            IsActive = true,
            MaterialScopeId = scope.Id,
        };
        var inactiveGroup = new MaterialGroup
        {
            Code = "OLD",
            Name = "Eski Grup",
            IsActive = false,
            MaterialScopeId = scope.Id,
        };
        db.MaterialGroups.AddRange(activeGroup, inactiveGroup);
        await db.SaveChangesAsync();
        var controller = new MaterialSubgroupsController(db);

        var request = new SaveMaterialSubgroupRequest("METAL", "Metal", true, activeGroup.Id);
        await controller.Create(request, CancellationToken.None);
        var duplicate = await controller.Create(request, CancellationToken.None);
        var inactive = await controller.Create(
            new SaveMaterialSubgroupRequest("OLD-SUB", "Pasif", true, inactiveGroup.Id),
            CancellationToken.None);

        Assert.IsInstanceOfType(duplicate.Result, typeof(ConflictObjectResult));
        Assert.IsInstanceOfType(inactive.Result, typeof(BadRequestObjectResult));
        Assert.AreEqual(1, await db.MaterialSubgroups.CountAsync());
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
            CREATE TABLE MaterialSubgroups (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                Code TEXT NOT NULL,
                Name TEXT NOT NULL,
                IsActive INTEGER NOT NULL,
                MaterialGroupId INTEGER NOT NULL,
                FOREIGN KEY (MaterialGroupId) REFERENCES MaterialGroups (Id) ON DELETE RESTRICT
            );
            CREATE UNIQUE INDEX IX_MaterialSubgroups_MaterialGroupId_Code ON MaterialSubgroups (MaterialGroupId, Code);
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
