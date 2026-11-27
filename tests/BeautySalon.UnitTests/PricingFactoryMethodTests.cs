using BeautySalon.Api.Models;
using BeautySalon.Api.Services.Pricing;

namespace BeautySalon.UnitTests;

/// <summary>ЛР7: перевірка Factory Method для політик розрахунку чека.</summary>
public class PricingFactoryMethodTests
{
    private readonly PricingCreatorSelector _selector = new();

    [Theory]
    [InlineData(true, typeof(VipPricingCreator))]
    [InlineData(false, typeof(RegularPricingCreator))]
    public void For_ClientType_ReturnsMatchingCreator(bool vip, Type expected)
    {
        var creator = _selector.For(new Client { HasVipCard = vip });
        Assert.IsType(expected, creator);
    }

    [Fact]
    public void VipCreator_PriceVisit_AppliesVipDiscounts()
    {
        var visit = TestData.Visit(VisitStatus.ServiceFinished); // 2400 + 250

        var result = new VipPricingCreator().PriceVisit(visit, 600m);

        Assert.Equal("VIP Client", result.PolicyName);
        Assert.Equal(265m, result.ServicesDiscount);
        Assert.Equal(30m, result.CosmeticsDiscount);
        Assert.Equal(3000m, result.Total); // ЛР6: навмисна помилка для перевірки CI
    }

    [Fact]
    public void RegularCreator_PriceVisit_NoDiscounts()
    {
        var result = new RegularPricingCreator().PriceVisit(TestData.Visit(VisitStatus.ServiceFinished), 600m);

        Assert.Equal("Regular", result.PolicyName);
        Assert.Equal(3250m, result.Total);
    }
}
