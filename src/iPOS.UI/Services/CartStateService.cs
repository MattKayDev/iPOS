using CommunityToolkit.Mvvm.ComponentModel;
using iPOS.Shared.DTOs;
using iPOS.Shared.Enums;
using iPOS.Shared.Models;
using iPOS.Shared.Services;

namespace iPOS.Client.Services;

/// <summary>
/// Scoped reactive basket state container backed by CommunityToolkit.Mvvm + Blazored.LocalStorage.
/// </summary>
public partial class CartStateService : ObservableObject
{
    private const string StorageKey = "ipos_cart_v2";
    private readonly IAppStorageService _localStorage;
    private readonly AppSettings _settings;
    private bool _loaded;

    public List<BasketItem> Items { get; private set; } = new();

    [ObservableProperty]
    private FulfillmentType _fulfillmentType = FulfillmentType.Collection;

    [ObservableProperty]
    private DeliveryQuoteResponse? _deliveryQuote;

    [ObservableProperty]
    private decimal _fixedDiscount;

    [ObservableProperty]
    private decimal _percentageDiscount;

    [ObservableProperty]
    private string? _appliedPromoCode;

    public event Action? OnChanged;

    public CartStateService(IAppStorageService localStorage, AppSettings settings)
    {
        _localStorage = localStorage;
        _settings = settings;
    }

    public int TotalItemCount => Items.Sum(i => i.Quantity);

    public PricingBreakdown Totals
    {
        get
        {
            var rawSub = Items.Sum(PricingCalculator.CalculateLineTotal);
            var effectiveDelivery = Items.Count > 0 && FulfillmentType == FulfillmentType.Delivery
                ? _settings.Store.CalculateEffectiveDeliveryFee(
                    rawSub,
                    DeliveryQuote?.Deliverable == true ? DeliveryQuote.DeliveryFee : null)
                : 0m;

            return PricingCalculator.CalculateOrderTotals(
                Items,
                deliveryFee: effectiveDelivery,
                fixedDiscount: FixedDiscount,
                percentageDiscount: PercentageDiscount,
                vatRate: _settings.Store.VatRate);
        }
    }

    public async Task EnsureLoadedAsync()
    {
        if (_loaded) return;
        _loaded = true;
        try
        {
            var saved = await _localStorage.GetItemAsync<List<BasketItem>>(StorageKey);
            if (saved is not null)
            {
                Items = saved;
                NotifyChanged();
            }
        }
        catch
        {
            // Ignore malformed local storage
        }
    }

    public async Task AddItemAsync(MenuItem menuItem, List<SelectedModifier> modifiers, int quantity = 1, string? notes = null)
    {
        await EnsureLoadedAsync();

        var modKey = BuildModifierKey(modifiers);
        var existing = Items.FirstOrDefault(i =>
            i.MenuItemId == menuItem.Id &&
            BuildModifierKey(i.SelectedModifiers) == modKey &&
            string.Equals(i.Notes ?? "", notes ?? "", StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
        {
            existing.Quantity += quantity;
        }
        else
        {
            Items.Add(new BasketItem
            {
                MenuItemId = menuItem.Id,
                Name = menuItem.Name,
                BasePrice = menuItem.BasePrice,
                Quantity = quantity,
                SelectedModifiers = modifiers.ToList(),
                Allergens = menuItem.Allergens.ToList(),
                IsZeroRatedVat = menuItem.IsZeroRatedVat,
                Notes = notes
            });
        }

        await PersistAsync();
    }

    public async Task UpdateQuantityAsync(Guid basketItemId, int delta)
    {
        var item = Items.FirstOrDefault(i => i.Id == basketItemId);
        if (item is null) return;

        item.Quantity += delta;
        if (item.Quantity <= 0)
        {
            Items.Remove(item);
        }

        await PersistAsync();
    }

    public async Task RemoveItemAsync(Guid basketItemId)
    {
        Items.RemoveAll(i => i.Id == basketItemId);
        await PersistAsync();
    }

    public async Task ClearAsync()
    {
        Items.Clear();
        FixedDiscount = 0m;
        PercentageDiscount = 0m;
        AppliedPromoCode = null;
        await PersistAsync();
    }

    public void ApplyPromo(string code, decimal fixedDiscount, decimal percentageDiscount)
    {
        AppliedPromoCode = code.ToUpperInvariant();
        FixedDiscount = fixedDiscount;
        PercentageDiscount = percentageDiscount;
        NotifyChanged();
    }

    public void ClearPromo()
    {
        AppliedPromoCode = null;
        FixedDiscount = 0m;
        PercentageDiscount = 0m;
        NotifyChanged();
    }

    public void SetFulfillment(FulfillmentType type)
    {
        FulfillmentType = type;
        NotifyChanged();
    }

    public void SetDeliveryQuote(DeliveryQuoteResponse? quote)
    {
        DeliveryQuote = quote;
        NotifyChanged();
    }

    private async Task PersistAsync()
    {
        await _localStorage.SetItemAsync(StorageKey, Items);
        NotifyChanged();
    }

    private void NotifyChanged() => OnChanged?.Invoke();

    private static string BuildModifierKey(IEnumerable<SelectedModifier> mods) =>
        string.Join("|", mods.OrderBy(m => m.OptionId).Select(m => m.OptionId));
}
