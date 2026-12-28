using HYS.Models;
using HYS.Controllers;
using HYS.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace HYS.Tests;

[TestClass]
public sealed class FinanceCalculationTests
{
    [TestMethod]
    public void BalancesAreConvertedThroughTryAndHasAliasUsesAltinRate()
    {
        var summary = FinanceCalculationService.CalculateBalances(
            [
                new FinanceMovementLine { CurrencyCode = "TRY", Debit = 140 },
                new FinanceMovementLine { CurrencyCode = "USD", Credit = 4 },
                new FinanceMovementLine { CurrencyCode = "HAS", Credit = 1 },
            ],
            new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
            {
                ["USD"] = 20,
                ["ALTIN"] = 40,
            });

        Assert.AreEqual(20m, summary.BalanceTry);
        Assert.AreEqual(1m, summary.BalanceUsd);
        Assert.AreEqual(0.5m, summary.BalanceHas);
        Assert.AreEqual("ALTIN", summary.Currencies.Single(balance => balance.CurrencyCode == "ALTIN").CurrencyCode);
    }

    [TestMethod]
    public void FinanceLineAmountsApplyLegacyMilyemRules()
    {
        Assert.AreEqual(42.5m, FinanceCalculationService.CalculateLineAmount("financial", false, 2.5m, 17, 0.9m, 0, false));
        Assert.AreEqual(42.5m, FinanceCalculationService.CalculateLineAmount("stock", false, 2.5m, 17, 0.9m, 0, false));
        Assert.AreEqual(38.25m, FinanceCalculationService.CalculateLineAmount("labor", false, 2.5m, 17, 0.9m, 0, false));
        Assert.AreEqual(38.25m, FinanceCalculationService.CalculateLineAmount("stone-issue", true, 2.5m, 17, 0.9m, 0, false));
        Assert.AreEqual(42.5m, FinanceCalculationService.CalculateLineAmount("stone-issue", false, 2.5m, 17, 0.9m, 0, false));
    }

    [TestMethod]
    public void FinanceLineAmountSubtractsStoneWeightBeforeApplyingPriceAndMilyem()
    {
        Assert.AreEqual(28.8m, FinanceCalculationService.CalculateLineAmount("labor", false, 10, 4, 0.9m, 2, true));
    }

    [TestMethod]
    public void CalculationsRejectMissingRatesAndStoneWeightAboveQuantity()
    {
        Assert.ThrowsException<InvalidOperationException>(() =>
            FinanceCalculationService.CalculateBalances(
                [new FinanceMovementLine { CurrencyCode = "EUR", Debit = 10 }],
                new Dictionary<string, decimal>()));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
            FinanceCalculationService.CalculateLineAmount("labor", false, 1, 10, 1, 2, true));
    }

    [TestMethod]
    public void FinanceMovementRequestModelValidationAcceptsRecordMetadata()
    {
        using var services = new ServiceCollection()
            .AddLogging()
            .AddControllers()
            .Services
            .BuildServiceProvider();
        var validator = services.GetRequiredService<IObjectModelValidator>();
        var request = new SaveFinanceMovementRequest(
            "FIN-TEST",
            1,
            1,
            null,
            null,
            DateTime.UtcNow.Date,
            "12:00",
            null,
            null,
            null,
            0,
            true,
            [
                new SaveFinanceMovementLineRequest(
                    "financial",
                    null,
                    null,
                    null,
                    null,
                    null,
                    0,
                    null,
                    1,
                    0,
                    0,
                    "TRY",
                    1,
                    0,
                    false,
                    false,
                    null,
                    null,
                    false,
                    false,
                    0),
            ]);

        validator.Validate(
            new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()),
            null,
            string.Empty,
            request);
    }

}
