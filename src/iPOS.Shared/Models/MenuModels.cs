namespace iPOS.Shared.Models;

public sealed class Category
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class MenuItem
{
    public Guid Id { get; set; }
    public Guid CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal BasePrice { get; set; }
    public string? ImageUrl { get; set; }
    public List<string> Allergens { get; set; } = new();
    public bool IsZeroRatedVat { get; set; } = false;
    public bool AllowHalfAndHalf { get; set; } = false;
    public bool IsAvailable { get; set; } = true;
    public int SortOrder { get; set; }
    public List<ModifierGroup> ModifierGroups { get; set; } = new();
}

public sealed class ModifierGroup
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int MinSelections { get; set; }
    public int MaxSelections { get; set; } = 1;
    public List<ModifierOption> Options { get; set; } = new();

    public bool IsRequired => MinSelections > 0;
    public bool IsMultiSelect => MaxSelections > 1;
}

public sealed class ModifierOption
{
    public Guid Id { get; set; }
    public Guid GroupId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal PriceDelta { get; set; }
    public int SortOrder { get; set; }
}

public sealed class SelectedModifier
{
    public Guid GroupId { get; set; }
    public string GroupName { get; set; } = string.Empty;
    public Guid OptionId { get; set; }
    public string OptionName { get; set; } = string.Empty;
    public decimal PriceDelta { get; set; }
}

public sealed class BasketItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MenuItemId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal BasePrice { get; set; }
    public int Quantity { get; set; } = 1;
    public List<SelectedModifier> SelectedModifiers { get; set; } = new();
    public List<string> Allergens { get; set; } = new();
    public bool IsZeroRatedVat { get; set; } = false;
    public string? Notes { get; set; }

    public decimal UnitPrice => Math.Round(BasePrice + SelectedModifiers.Sum(m => m.PriceDelta), 2, MidpointRounding.AwayFromZero);
    public decimal LineTotal => Math.Round(UnitPrice * Quantity, 2, MidpointRounding.AwayFromZero);

    public string ModifierSummary => SelectedModifiers.Count == 0
        ? string.Empty
        : string.Join(", ", SelectedModifiers.Select(m => m.OptionName));
}
