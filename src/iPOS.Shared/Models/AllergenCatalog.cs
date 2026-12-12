namespace iPOS.Shared.Models;

/// <summary>
/// Official UK Food Standards Agency (Natasha's Law) 14 declarable allergens.
/// </summary>
public static class UkAllergens
{
    public static readonly IReadOnlyList<string> All =
    [
        "Celery",
        "Gluten",
        "Crustaceans",
        "Eggs",
        "Fish",
        "Lupin",
        "Milk",
        "Molluscs",
        "Mustard",
        "Nuts",
        "Peanuts",
        "Sesame",
        "Soya",
        "Sulphites"
    ];

    public static string FormatWarning(IEnumerable<string>? allergens)
    {
        if (allergens is null) return string.Empty;
        var list = allergens.Where(a => !string.IsNullOrWhiteSpace(a)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return list.Count == 0 ? string.Empty : string.Join(", ", list);
    }
}

public enum HalfAndHalfPricingRule
{
    HighestHalf = 0,
    AveragePrice = 1
}

public static class HalfAndHalfCalculator
{
    public static decimal CalculateBasePrice(decimal leftHalfPrice, decimal rightHalfPrice, HalfAndHalfPricingRule rule)
    {
        var raw = rule switch
        {
            HalfAndHalfPricingRule.AveragePrice => (leftHalfPrice + rightHalfPrice) / 2m,
            _ => Math.Max(leftHalfPrice, rightHalfPrice)
        };
        return Math.Round(raw, 2, MidpointRounding.AwayFromZero);
    }
}
