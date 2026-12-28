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

    [TestMethod]
    public void BatchMovementAndTransferLineEndpointsAreAvailable()
    {
        var controllerType = typeof(HYS.Controllers.ItemMovementsController);
        var batchMethod = controllerType.GetMethod("CreateMovementBatch");
        var transferLineMethod = controllerType.GetMethod("UpdateTransferLine");

        Assert.IsNotNull(batchMethod);
        Assert.IsNotNull(transferLineMethod);
        Assert.IsNotNull(batchMethod!.GetCustomAttributes(typeof(Microsoft.AspNetCore.Mvc.HttpPostAttribute), false).SingleOrDefault());
        Assert.IsNotNull(transferLineMethod!.GetCustomAttributes(typeof(Microsoft.AspNetCore.Mvc.HttpPutAttribute), false).SingleOrDefault());

        var requestProperties = typeof(HYS.Controllers.ItemMovementBatchRequest).GetProperties().Select(property => property.Name).ToHashSet();
        CollectionAssert.IsSubsetOf(new[] { "MovementDate", "OperationType", "WarehouseId", "FromWarehouseId", "ToWarehouseId", "Lines" }, requestProperties.ToArray());
    }
}
