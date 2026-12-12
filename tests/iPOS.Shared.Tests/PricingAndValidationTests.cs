using iPOS.Shared.Models;
using iPOS.Shared.Services;
using Xunit;

namespace iPOS.Shared.Tests;

public class PricingCalculatorTests
{
    [Fact]
    public void CalculateOrderTotals_WithModifiersDeliveryAndDiscount_ComputesAccurateTotals()
    {
        var items = new List<BasketItem>
        {
            new()
            {
                MenuItemId = Guid.NewGuid(),
                Name = "Pepperoni Feast",
                BasePrice = 10.50m,
                Quantity = 2,
                SelectedModifiers =
                [
                    new SelectedModifier { GroupName = "Size", OptionName = "12\" Large", PriceDelta = 2.50m },
                    new SelectedModifier { GroupName = "Crust", OptionName = "Stuffed Crust", PriceDelta = 2.00m }
                ]
            },
            new()
            {
                MenuItemId = Guid.NewGuid(),
                Name = "Regular Fries",
                BasePrice = 2.80m,
                Quantity = 1
            }
        };

        // Unit price for pizza = 10.50 + 2.50 + 2.00 = 15.00 * 2 = 30.00
        // Fries = 2.80 -> Subtotal = 32.80
        // 10% discount = 3.28 -> Delivery = 2.50 -> Total = 32.02
        var result = PricingCalculator.CalculateOrderTotals(
            items,
            deliveryFee: 2.50m,
            percentageDiscount: 10m);

        Assert.Equal(32.80m, result.Subtotal);
        Assert.Equal(3.28m, result.DiscountAmount);
        Assert.Equal(2.50m, result.DeliveryFee);
        Assert.Equal(32.02m, result.Total);
        Assert.Equal(5.34m, result.VatIncluded); // 32.02 * 0.2 / 1.2 = 5.3366... -> 5.34
    }

    [Fact]
    public void CalculateChangeDue_ReturnsZeroWhenUnderpaid_AndExactChangeWhenOverpaid()
    {
        Assert.Equal(0m, PricingCalculator.CalculateChangeDue(15.50m, 10.00m));
        Assert.Equal(4.50m, PricingCalculator.CalculateChangeDue(15.50m, 20.00m));
    }

    [Fact]
    public void SuggestQuickTenderAmounts_IncludesExactAndCommonNotes()
    {
        var suggestions = PricingCalculator.SuggestQuickTenderAmounts(14.20m);
        Assert.Contains(14.20m, suggestions);
        Assert.Contains(20m, suggestions);
        Assert.Contains(30m, suggestions);
    }
}

public class ModifierValidatorTests
{
    [Fact]
    public void Validate_EnforcesMinAndMaxSelections()
    {
        var groupId = Guid.NewGuid();
        var opt1 = new ModifierOption { Id = Guid.NewGuid(), GroupId = groupId, Name = "Thin", PriceDelta = 0m };
        var opt2 = new ModifierOption { Id = Guid.NewGuid(), GroupId = groupId, Name = "Stuffed", PriceDelta = 2m };

        var group = new ModifierGroup
        {
            Id = groupId,
            Name = "Choose Your Crust",
            MinSelections = 1,
            MaxSelections = 1,
            Options = [opt1, opt2]
        };

        // Missing required selection
        var missing = ModifierValidator.Validate([group], []);
        Assert.False(missing.IsValid);
        Assert.Single(missing.Errors);

        // Valid single selection
        var valid = ModifierValidator.Validate([group], [new SelectedModifier { GroupId = groupId, OptionId = opt1.Id, OptionName = opt1.Name }]);
        Assert.True(valid.IsValid);

        // Exceeding max selections
        var tooMany = ModifierValidator.Validate([group], [
            new SelectedModifier { GroupId = groupId, OptionId = opt1.Id, OptionName = opt1.Name },
            new SelectedModifier { GroupId = groupId, OptionId = opt2.Id, OptionName = opt2.Name }
        ]);
        Assert.False(tooMany.IsValid);
    }
}

public class UkPostcodeValidatorTests
{
    [Theory]
    [InlineData("sw1a1aa", "SW1A 1AA")]
    [InlineData("WA5 0NL", "WA5 0NL")]
    [InlineData("m1 1ae", "M1 1AE")]
    public void Normalize_FormatsValidUkPostcodes(string input, string expected)
    {
        Assert.True(UkPostcodeValidator.IsValid(input));
        Assert.Equal(expected, UkPostcodeValidator.Normalize(input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("INVALID")]
    public void IsValid_RejectsInvalidPostcodes(string input)
    {
        Assert.False(UkPostcodeValidator.IsValid(input));
    }
}
