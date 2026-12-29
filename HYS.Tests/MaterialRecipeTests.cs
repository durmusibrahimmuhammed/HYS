using HYS.Controllers;
using HYS.Data;
using HYS.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HYS.Tests;

[TestClass]
public sealed class MaterialRecipeTests
{
    [TestMethod]
    public async Task SavingRecipeWritesRecipeLinesAndAuditLog()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = new AppDbContext(options);
        await CreateSchemaAsync(db);
        db.Items.AddRange(
            new Item { Id = 1, Code = "MAMUL-1", Name = "Mamül 1", Category = "Mamül", Unit = "Adet", IsActive = true },
            new Item { Id = 2, Code = "HAM-1", Name = "Hammadde 1", Category = "Hammadde", Unit = "Kg", IsActive = true });
        await db.SaveChangesAsync();

        var controller = new MaterialRecipesController(db);
        var result = await controller.SaveByItem(
            1,
            new SaveMaterialRecipeRequest(
                "Mamül reçetesi",
                1,
                true,
                [new SaveMaterialRecipeLineRequest(2, 2.5m, "Kg")]),
            CancellationToken.None);

        Assert.IsInstanceOfType(result.Result, typeof(OkObjectResult));
        Assert.AreEqual(1, await db.MaterialRecipes.CountAsync());
        Assert.AreEqual(1, await db.MaterialRecipeLines.CountAsync());
        Assert.IsTrue(await db.AuditLogs.AnyAsync(log =>
            log.EntityName == nameof(MaterialRecipe) ||
            log.EntityName == nameof(MaterialRecipeLine)));
    }

    private static Task<int> CreateSchemaAsync(AppDbContext db) =>
        db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE Items (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                Code TEXT NOT NULL,
                Name TEXT NOT NULL,
                Unit TEXT NOT NULL,
                Category TEXT NOT NULL,
                MinimumStockLevel TEXT NOT NULL,
                IsActive INTEGER NOT NULL,
                SourceType INTEGER NOT NULL,
                ExternalReferenceId TEXT NULL,
                CreatedAt TEXT NOT NULL
            );
            CREATE TABLE MaterialRecipes (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                OutputItemId INTEGER NOT NULL,
                Name TEXT NULL,
                OutputQuantity TEXT NOT NULL,
                IsActive INTEGER NOT NULL,
                CreatedAtUtc TEXT NOT NULL,
                CONSTRAINT FK_MaterialRecipes_Items_OutputItemId FOREIGN KEY (OutputItemId) REFERENCES Items(Id) ON DELETE RESTRICT
            );
            CREATE UNIQUE INDEX IX_MaterialRecipes_OutputItemId ON MaterialRecipes(OutputItemId);
            CREATE TABLE MaterialRecipeLines (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                RecipeId INTEGER NOT NULL,
                ComponentItemId INTEGER NOT NULL,
                Quantity TEXT NOT NULL,
                Unit TEXT NOT NULL,
                SortOrder INTEGER NOT NULL,
                CONSTRAINT FK_MaterialRecipeLines_MaterialRecipes_RecipeId FOREIGN KEY (RecipeId) REFERENCES MaterialRecipes(Id) ON DELETE CASCADE,
                CONSTRAINT FK_MaterialRecipeLines_Items_ComponentItemId FOREIGN KEY (ComponentItemId) REFERENCES Items(Id) ON DELETE RESTRICT
            );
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
