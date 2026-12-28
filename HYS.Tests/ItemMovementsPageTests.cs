using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HYS.Tests;

[TestClass]
public class ItemMovementsPageTests
{
    [TestMethod]
    public void GetMovementsSupportsServerPagingFilteringAndSorting()
    {
        var controllerType = typeof(HYS.Controllers.ItemMovementsController);
        var method = controllerType.GetMethod("GetMovements");

        Assert.IsNotNull(method);
        var parameterNames = method!.GetParameters().Select(p => p.Name).ToHashSet();

        CollectionAssert.IsSubsetOf(
            new[] { "page", "pageSize", "warehouseId", "itemId", "movementType", "operationType", "dateFrom", "dateTo", "sortBy", "sortDirection" },
            parameterNames.ToArray());
    }
}
