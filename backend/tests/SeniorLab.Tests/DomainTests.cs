using FluentAssertions;
using SeniorLab.Domain.BatchJobs;
using SeniorLab.Domain.Orders;
using SeniorLab.Domain.Study;

namespace SeniorLab.Tests;

public sealed class DomainTests
{
    [Fact]
    public void Money_Should_Fail_When_Negative_Or_UnsupportedCurrency()
    {
        Money.Create(-10m, "BRL").IsFailure.Should().BeTrue();
        Money.Create(10m, "XYZ").IsFailure.Should().BeTrue();

        var valid = Money.Create(99.955m, "brl");
        valid.IsSuccess.Should().BeTrue();
        valid.Value.Amount.Should().Be(99.96m);
        valid.Value.Currency.Should().Be("BRL");
    }

    [Fact]
    public void Sku_Should_Validate_Pattern_And_Compare_By_Value()
    {
        Sku.Create("invalid").IsFailure.Should().BeTrue();

        var sku1 = Sku.Create("lab-1001").Value;
        var sku2 = Sku.Create("LAB-1001").Value;

        sku1.Should().Be(sku2);
        sku1.Value.Should().Be("LAB-1001");
    }

    [Fact]
    public void Order_Create_Should_Compute_Total_And_Raise_DomainEvent()
    {
        var sku = Sku.Create("DDD-1001").Value;
        var price = Money.Create(150.50m, "BRL").Value;

        var result = Order.Create("Thiago Senior", "BRL", [(sku, "Curso DDD", 2, price)]);

        result.IsSuccess.Should().BeTrue();
        result.Value.Total.Amount.Should().Be(301.00m);
        result.Value.DomainEvents.Should().ContainSingle(e => e is OrderCreatedDomainEvent);
    }

    [Fact]
    public void Order_Create_Should_Fail_When_Items_Empty_Or_Currency_Mismatch()
    {
        Order.Create("Thiago", "BRL", []).IsFailure.Should().BeTrue();

        var sku = Sku.Create("DDD-1001").Value;
        var usdPrice = Money.Create(100m, "USD").Value;
        Order.Create("Thiago", "BRL", [(sku, "Item USD", 1, usdPrice)]).IsFailure.Should().BeTrue();
    }

    [Fact]
    public void BatchJob_Should_Force_SingleWorker_For_SequentialBaseline()
    {
        var result = BatchJob.Create("Baseline", 1000, 16, BatchStrategy.SequentialBaseline);

        result.IsSuccess.Should().BeTrue();
        result.Value.MaxDegreeOfParallelism.Should().Be(1);
    }

    [Fact]
    public void StudyTopic_Should_Validate_And_Record_DailyLog()
    {
        var topic = new StudyTopic(Guid.NewGuid(), 1, "DDD", "Aggregates", "Summary", "Order.cs", "Tip");

        topic.AddDailyLog("", 30).IsFailure.Should().BeTrue();
        topic.AddDailyLog("Pratiquei Value Objects", 45).IsSuccess.Should().BeTrue();
        topic.Logs.Should().ContainSingle();
    }
}
