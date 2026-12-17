using CampusRepair.Models;
using CampusRepair.Models.Enums;
using CampusRepair.Services.Contracts;
using Xunit;

namespace CampusRepair.Tests;

public class FoundationTests
{
    [Fact]
    public void NewOrderStartsPendingWithNormalPriority()
    {
        var order = new RepairOrder();
        Assert.Equal(RepairStatus.Pending, order.Status);
        Assert.Equal(RepairPriority.Normal, order.Priority);
        Assert.Null(order.CompletedAtUtc);
    }

    [Fact]
    public void StatisticsTotalIsSumOfStatuses()
    {
        var result = new RepairStatistics(2, 3, 4, Array.Empty<CategoryCount>());
        Assert.Equal(9, result.Total);
    }
}
