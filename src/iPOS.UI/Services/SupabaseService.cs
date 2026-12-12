using System.Text.Json;
using iPOS.Shared.Enums;
using iPOS.Shared.Models;
using iPOS.Shared.Services;
using Supabase;
using Supabase.Realtime;

namespace iPOS.Client.Services;

/// <summary>
/// Unified data & realtime service backed by Supabase (PostgREST + Realtime WebSockets),
/// with an automatic offline/local Demo Mode fallback when Supabase keys are not configured.
/// </summary>
public sealed class SupabaseService
{
    private const string DemoOrdersStorageKey = "ipos_demo_orders_v2";
    private const string DemoOrderSeqKey = "ipos_demo_order_seq_v2";
    private const string DemoSettingsStorageKey = "ipos_demo_store_settings_v2";
    private const string DemoCategoriesStorageKey = "ipos_demo_categories_v2";
    private const string DemoItemsStorageKey = "ipos_demo_menu_items_v2";
    private const string DemoPromosStorageKey = "ipos_demo_promos_v2";
    private const string DemoLoyaltyStorageKey = "ipos_demo_loyalty_v2";
    private const string DemoNotifStorageKey = "ipos_demo_notifications_v2";
    private const string DemoRestaurantsStorageKey = "ipos_demo_restaurants_v2";
    private const string DemoActiveRestaurantKey = "ipos_demo_active_restaurant_v2";
    private const string DemoReviewsStorageKey = "ipos_demo_reviews_v2";

    private readonly AppSettings _settings;
    private readonly IAppStorageService _localStorage;
    private Supabase.Client? _client;
    private bool _initialized;
    private bool _realtimeSubscribed;

    private List<Order> _demoOrders = new();
    private int _demoOrderSequence = 1001;
    private List<Category>? _demoCategories;
    private List<MenuItem>? _demoItems;
    private List<PromoCode>? _demoPromos;
    private List<LoyaltyAccount>? _demoLoyalty;
    private List<NotificationLog>? _demoNotifications;
    private List<Restaurant>? _demoRestaurants;
    private List<RestaurantReview>? _demoReviews;
    private Restaurant? _activeRestaurant;

    public event Action<Order>? OnOrderUpserted;
    public event Action? OnOrdersChanged;
    public event Action? OnSettingsChanged;
    public event Action? OnMenuChanged;
    public event Action? OnActiveRestaurantChanged;

    public bool IsDemoMode => _settings.IsDemoMode || _settings.IsOfflineKiosk;
    public bool IsOfflineKiosk => _settings.IsOfflineKiosk;
    public Supabase.Client? RawClient => _client;
    public StoreConfig CurrentStore => _settings.Store;
    public Restaurant? ActiveRestaurant => _activeRestaurant;

    public SupabaseService(AppSettings settings, IAppStorageService localStorage)
    {
        _settings = settings;
        _localStorage = localStorage;
    }

    public async Task InitializeAsync()
    {
        if (_initialized) return;

        if (!IsDemoMode)
        {
            var options = new SupabaseOptions
            {
                AutoRefreshToken = true,
                AutoConnectRealtime = true
            };
            _client = new Supabase.Client(_settings.Supabase.Url, _settings.Supabase.AnonKey, options);
            await _client.InitializeAsync();
        }
        else
        {
            await LoadDemoOrdersAsync();
            await LoadDemoSettingsAsync();
            await EnsureDemoMenuLoadedAsync();
            await EnsureDemoRestaurantsLoadedAsync();
        }

        if (!IsDemoMode && _client is not null)
        {
            await LoadLiveStoreSettingsAsync();
        }

        _initialized = true;
    }

    // -------------------------------------------------------------------------
    // Multi-Restaurant Marketplace & Active Tenant Switching
    // -------------------------------------------------------------------------
    public async Task<List<Restaurant>> GetRestaurantsAsync(bool includeInactive = false)
    {
        await InitializeAsync();

        if (!IsDemoMode && _client is not null)
        {
            var resp = await _client.From<RestaurantRecord>().Get();
            return resp.Models
                .Where(r => includeInactive || r.IsActive)
                .Select(MapRestaurant)
                .OrderByDescending(r => r.IsFeatured)
                .ThenByDescending(r => r.Rating)
                .ToList();
        }

        await EnsureDemoRestaurantsLoadedAsync();
        return _demoRestaurants!
            .Where(r => includeInactive || r.IsActive)
            .OrderByDescending(r => r.IsFeatured)
            .ThenByDescending(r => r.Rating)
            .ToList();
    }

    public async Task<Restaurant?> GetRestaurantBySlugAsync(string slug)
    {
        var all = await GetRestaurantsAsync(includeInactive: true);
        return all.FirstOrDefault(r => string.Equals(r.Slug, slug, StringComparison.OrdinalIgnoreCase));
    }

    public async Task SetActiveRestaurantAsync(Guid restaurantId)
    {
        var all = await GetRestaurantsAsync(includeInactive: true);
        var match = all.FirstOrDefault(r => r.Id == restaurantId);
        if (match is null) return;

        _activeRestaurant = match;
        SyncStoreConfigFromRestaurant(match);
        try { await _localStorage.SetItemAsync(DemoActiveRestaurantKey, match.Id); } catch { }
        OnActiveRestaurantChanged?.Invoke();
        OnSettingsChanged?.Invoke();
    }

    public async Task<Restaurant?> SetActiveRestaurantBySlugAsync(string slug)
    {
        var match = await GetRestaurantBySlugAsync(slug);
        if (match is null) return null;
        await SetActiveRestaurantAsync(match.Id);
        return match;
    }

    public async Task<Restaurant> SaveRestaurantAsync(Restaurant rest)
    {
        await InitializeAsync();
        if (rest.Id == Guid.Empty) rest.Id = Guid.NewGuid();
        if (string.IsNullOrWhiteSpace(rest.Slug))
        {
            rest.Slug = rest.Name.Trim().ToLowerInvariant().Replace(" ", "-");
        }

        if (!IsDemoMode && _client is not null)
        {
            await _client.From<RestaurantRecord>().Upsert(new RestaurantRecord
            {
                Id = rest.Id,
                Slug = rest.Slug,
                Name = rest.Name,
                Tagline = rest.Tagline,
                Cuisines = rest.Cuisines.ToArray(),
                AddressLine1 = rest.AddressLine1,
                City = rest.City,
                Postcode = rest.Postcode,
                Latitude = rest.Latitude,
                Longitude = rest.Longitude,
                Phone = rest.Phone,
                BannerGradient = rest.BannerGradient,
                Rating = rest.Rating,
                ReviewCount = rest.ReviewCount,
                FsaHygieneRating = rest.FsaHygieneRating,
                DefaultDeliveryFee = rest.DefaultDeliveryFee,
                FreeDeliveryOver = rest.FreeDeliveryOver,
                MinimumDeliveryOrder = rest.MinimumDeliveryOrder,
                MaxDeliveryMiles = rest.MaxDeliveryMiles,
                EstimatedDeliveryMinutes = rest.EstimatedDeliveryMinutes,
                BusyMode = rest.BusyMode.ToString().ToLowerInvariant(),
                BusyExtraMinutes = rest.BusyExtraMinutes,
                StripeAccountId = rest.StripeAccountId,
                StripeOnboardingComplete = rest.StripeOnboardingComplete,
                PlatformFeePercent = rest.PlatformFeePercent,
                SubscriptionPlan = rest.SubscriptionPlan,
                IsActive = rest.IsActive,
                IsFeatured = rest.IsFeatured
            });
            return rest;
        }

        await EnsureDemoRestaurantsLoadedAsync();
        var idx = _demoRestaurants!.FindIndex(r => r.Id == rest.Id);
        if (idx >= 0) _demoRestaurants[idx] = rest;
        else _demoRestaurants.Add(rest);
        await _localStorage.SetItemAsync(DemoRestaurantsStorageKey, _demoRestaurants);

        if (_activeRestaurant?.Id == rest.Id)
        {
            _activeRestaurant = rest;
            SyncStoreConfigFromRestaurant(rest);
            OnActiveRestaurantChanged?.Invoke();
            OnSettingsChanged?.Invoke();
        }
        return rest;
    }

    public async Task DeleteRestaurantAsync(Guid restaurantId)
    {
        await InitializeAsync();
        if (!IsDemoMode && _client is not null)
        {
            await _client.From<RestaurantRecord>().Where(r => r.Id == restaurantId).Delete();
            return;
        }
        await EnsureDemoRestaurantsLoadedAsync();
        _demoRestaurants!.RemoveAll(r => r.Id == restaurantId);
        await _localStorage.SetItemAsync(DemoRestaurantsStorageKey, _demoRestaurants);
    }

    public async Task<List<RestaurantReview>> GetReviewsAsync(Guid restaurantId)
    {
        await InitializeAsync();
        if (!IsDemoMode && _client is not null)
        {
            var resp = await _client.From<ReviewRecord>().Where(r => r.RestaurantId == restaurantId).Get();
            return resp.Models
                .Select(r => new RestaurantReview
                {
                    Id = r.Id,
                    RestaurantId = r.RestaurantId,
                    OrderId = r.OrderId,
                    CustomerName = r.CustomerName,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                })
                .OrderByDescending(r => r.CreatedAt)
                .ToList();
        }

        await EnsureDemoReviewsLoadedAsync();
        return _demoReviews!
            .Where(r => r.RestaurantId == restaurantId)
            .OrderByDescending(r => r.CreatedAt)
            .ToList();
    }

    public async Task AddReviewAsync(RestaurantReview review)
    {
        await InitializeAsync();
        if (review.Id == Guid.Empty) review.Id = Guid.NewGuid();
        review.CreatedAt = DateTimeOffset.UtcNow;

        if (!IsDemoMode && _client is not null)
        {
            await _client.From<ReviewRecord>().Insert(new ReviewRecord
            {
                Id = review.Id,
                RestaurantId = review.RestaurantId,
                OrderId = review.OrderId,
                CustomerName = review.CustomerName,
                Rating = Math.Clamp(review.Rating, 1, 5),
                Comment = review.Comment,
                CreatedAt = review.CreatedAt
            });
            return;
        }

        await EnsureDemoReviewsLoadedAsync();
        _demoReviews!.Insert(0, review);
        await _localStorage.SetItemAsync(DemoReviewsStorageKey, _demoReviews);

        await EnsureDemoRestaurantsLoadedAsync();
        var rest = _demoRestaurants!.FirstOrDefault(r => r.Id == review.RestaurantId);
        if (rest is not null)
        {
            var restReviews = _demoReviews.Where(r => r.RestaurantId == rest.Id).ToList();
            rest.ReviewCount = Math.Max(rest.ReviewCount + 1, restReviews.Count);
            rest.Rating = Math.Round((decimal)restReviews.Average(r => r.Rating), 1);
            await _localStorage.SetItemAsync(DemoRestaurantsStorageKey, _demoRestaurants);
        }
    }

    public async Task<List<ModifierGroup>> GetModifierGroupsAsync()
    {
        await InitializeAsync();
        var (_, items) = await GetMenuCatalogueAsync(includeInactive: true);
        return items
            .SelectMany(i => i.ModifierGroups)
            .GroupBy(g => g.Id)
            .Select(g => g.First())
            .OrderBy(g => g.Name)
            .ToList();
    }

    public async Task SaveModifierGroupAsync(ModifierGroup group)
    {
        await InitializeAsync();
        if (group.Id == Guid.Empty) group.Id = Guid.NewGuid();
        foreach (var opt in group.Options)
        {
            if (opt.Id == Guid.Empty) opt.Id = Guid.NewGuid();
            opt.GroupId = group.Id;
        }

        if (!IsDemoMode && _client is not null)
        {
            await _client.From<ModifierGroupRecord>().Upsert(new ModifierGroupRecord
            {
                Id = group.Id,
                Name = group.Name,
                MinSelections = group.MinSelections,
                MaxSelections = group.MaxSelections
            });
            foreach (var opt in group.Options)
            {
                await _client.From<ModifierOptionRecord>().Upsert(new ModifierOptionRecord
                {
                    Id = opt.Id,
                    GroupId = group.Id,
                    Name = opt.Name,
                    PriceDelta = opt.PriceDelta,
                    SortOrder = opt.SortOrder
                });
            }
            OnMenuChanged?.Invoke();
            return;
        }

        await EnsureDemoMenuLoadedAsync();
        foreach (var item in _demoItems!)
        {
            var idx = item.ModifierGroups.FindIndex(g => g.Id == group.Id);
            if (idx >= 0) item.ModifierGroups[idx] = group;
        }
        await SaveDemoMenuAsync();
        OnMenuChanged?.Invoke();
    }

    private void SyncStoreConfigFromRestaurant(Restaurant r)
    {
        _settings.Store.StoreName = r.Name;
        _settings.Store.AddressLine1 = r.AddressLine1;
        _settings.Store.City = r.City;
        _settings.Store.Postcode = r.Postcode;
        _settings.Store.Phone = r.Phone;
        _settings.Store.DefaultDeliveryFee = r.DefaultDeliveryFee;
        _settings.Store.FreeDeliveryOver = r.FreeDeliveryOver;
        _settings.Store.MinimumDeliveryOrder = r.MinimumDeliveryOrder;
        _settings.Store.MaxDeliveryMiles = r.MaxDeliveryMiles;
        _settings.Store.BusyMode = r.BusyMode;
        _settings.Store.BusyExtraMinutes = r.BusyExtraMinutes;
    }

    private async Task EnsureDemoRestaurantsLoadedAsync()
    {
        if (_demoRestaurants is null)
        {
            try
            {
                var saved = await _localStorage.GetItemAsync<List<Restaurant>>(DemoRestaurantsStorageKey);
                if (saved is not null && saved.Count > 0) _demoRestaurants = saved;
            }
            catch { }

            if (_demoRestaurants is null)
            {
                _demoRestaurants = MarketplaceCalculator.CreateDemoRestaurants();
                await _localStorage.SetItemAsync(DemoRestaurantsStorageKey, _demoRestaurants);
            }
        }

        if (_activeRestaurant is null && _demoRestaurants.Count > 0)
        {
            try
            {
                var activeId = await _localStorage.GetItemAsync<Guid?>(DemoActiveRestaurantKey);
                _activeRestaurant = (activeId.HasValue
                    ? _demoRestaurants.FirstOrDefault(r => r.Id == activeId.Value)
                    : null) ?? _demoRestaurants[0];
            }
            catch
            {
                _activeRestaurant = _demoRestaurants[0];
            }
        }
    }

    private async Task EnsureDemoReviewsLoadedAsync()
    {
        if (_demoReviews is not null) return;
        try
        {
            var saved = await _localStorage.GetItemAsync<List<RestaurantReview>>(DemoReviewsStorageKey);
            if (saved is not null) { _demoReviews = saved; return; }
        }
        catch { }

        var r1 = Guid.Parse("90000000-0000-0000-0000-000000000001");
        var r2 = Guid.Parse("90000000-0000-0000-0000-000000000002");
        _demoReviews =
        [
            new() { RestaurantId = r1, CustomerName = "Sarah M.", Rating = 5, Comment = "Piping hot stuffed crust pizza arrived in 20 mins and cheaper than Just Eat!", CreatedAt = DateTimeOffset.UtcNow.AddHours(-5) },
            new() { RestaurantId = r1, CustomerName = "James K.", Rating = 5, Comment = "Best garlic bread in town, love the live tracker.", CreatedAt = DateTimeOffset.UtcNow.AddDays(-1) },
            new() { RestaurantId = r2, CustomerName = "Priya D.", Rating = 5, Comment = "Crispy chicken fillet burger was unreal — definitely ordering direct again.", CreatedAt = DateTimeOffset.UtcNow.AddHours(-8) }
        ];
        await _localStorage.SetItemAsync(DemoReviewsStorageKey, _demoReviews);
    }

    private static Restaurant MapRestaurant(RestaurantRecord r) => new()
    {
        Id = r.Id,
        Slug = r.Slug,
        Name = r.Name,
        Tagline = r.Tagline ?? string.Empty,
        Cuisines = r.Cuisines?.ToList() ?? new List<string>(),
        AddressLine1 = r.AddressLine1,
        City = r.City,
        Postcode = r.Postcode,
        Latitude = r.Latitude,
        Longitude = r.Longitude,
        Phone = r.Phone ?? string.Empty,
        BannerGradient = r.BannerGradient ?? "linear-gradient(135deg, #E65100 0%, #BF360C 60%, #212121 100%)",
        Rating = r.Rating,
        ReviewCount = r.ReviewCount,
        FsaHygieneRating = r.FsaHygieneRating,
        DefaultDeliveryFee = r.DefaultDeliveryFee,
        FreeDeliveryOver = r.FreeDeliveryOver,
        MinimumDeliveryOrder = r.MinimumDeliveryOrder,
        MaxDeliveryMiles = r.MaxDeliveryMiles,
        EstimatedDeliveryMinutes = r.EstimatedDeliveryMinutes,
        BusyMode = Enum.TryParse<StoreBusyMode>(r.BusyMode, true, out var bm) ? bm : StoreBusyMode.Normal,
        BusyExtraMinutes = r.BusyExtraMinutes,
        StripeAccountId = r.StripeAccountId,
        StripeOnboardingComplete = r.StripeOnboardingComplete,
        PlatformFeePercent = r.PlatformFeePercent,
        SubscriptionPlan = r.SubscriptionPlan,
        IsActive = r.IsActive,
        IsFeatured = r.IsFeatured,
        CreatedAt = r.CreatedAt
    };

    public async Task<StoreConfig> GetStoreSettingsAsync()
    {
        await InitializeAsync();
        return _settings.Store;
    }

    public async Task SaveStoreSettingsAsync(StoreConfig updated)
    {
        await InitializeAsync();
        CopyStoreConfig(updated, _settings.Store);

        if (IsDemoMode || _client is null)
        {
            await _localStorage.SetItemAsync(DemoSettingsStorageKey, _settings.Store);
            OnSettingsChanged?.Invoke();
            return;
        }

        var record = new StoreSettingsRecord
        {
            Id = 1,
            StoreName = updated.StoreName,
            AddressLine1 = updated.AddressLine1,
            City = updated.City,
            Postcode = updated.Postcode,
            Phone = updated.Phone,
            CurrencySymbol = updated.CurrencySymbol,
            VatRate = updated.VatRate,
            DefaultDeliveryFee = updated.DefaultDeliveryFee,
            FreeDeliveryOver = updated.FreeDeliveryOver,
            MinimumDeliveryOrder = updated.MinimumDeliveryOrder,
            MaxDeliveryMiles = updated.MaxDeliveryMiles,
            BusyMode = updated.BusyMode.ToString().ToLowerInvariant(),
            BusyExtraMinutes = updated.BusyExtraMinutes,
            OpeningHours = updated.OpeningHours,
            LoyaltyEnabled = updated.LoyaltyEnabled,
            LoyaltyPointsPerPound = updated.LoyaltyPointsPerPound,
            SmsNotificationsEnabled = updated.SmsNotificationsEnabled,
            HalfAndHalfRule = updated.HalfAndHalfRule == HalfAndHalfPricingRule.AveragePrice ? "average_price" : "highest_half",
            EnableOnlineServiceFee = updated.EnableOnlineServiceFee,
            OnlineServiceFeePercent = updated.OnlineServiceFeePercent,
            OnlineServiceFeeMin = updated.OnlineServiceFeeMin
        };

        await _client.From<StoreSettingsRecord>().Upsert(record);
        OnSettingsChanged?.Invoke();
    }

    private async Task LoadDemoSettingsAsync()
    {
        try
        {
            var saved = await _localStorage.GetItemAsync<StoreConfig>(DemoSettingsStorageKey);
            if (saved is not null)
            {
                CopyStoreConfig(saved, _settings.Store);
            }
        }
        catch { }
    }

    private async Task LoadLiveStoreSettingsAsync()
    {
        try
        {
            var rec = await _client!.From<StoreSettingsRecord>().Where(s => s.Id == 1).Single();
            if (rec is not null)
            {
                CopyStoreConfig(new StoreConfig
                {
                    StoreName = rec.StoreName,
                    AddressLine1 = rec.AddressLine1,
                    City = rec.City,
                    Postcode = rec.Postcode,
                    Phone = rec.Phone,
                    CurrencySymbol = rec.CurrencySymbol,
                    VatRate = rec.VatRate,
                    DefaultDeliveryFee = rec.DefaultDeliveryFee,
                    FreeDeliveryOver = rec.FreeDeliveryOver,
                    MinimumDeliveryOrder = rec.MinimumDeliveryOrder,
                    MaxDeliveryMiles = rec.MaxDeliveryMiles > 0 ? rec.MaxDeliveryMiles : 5.0,
                    BusyMode = Enum.TryParse<StoreBusyMode>(rec.BusyMode, true, out var bm) ? bm : StoreBusyMode.Normal,
                    BusyExtraMinutes = rec.BusyExtraMinutes,
                    LoyaltyEnabled = rec.LoyaltyEnabled,
                    LoyaltyPointsPerPound = rec.LoyaltyPointsPerPound,
                    SmsNotificationsEnabled = rec.SmsNotificationsEnabled,
                    HalfAndHalfRule = string.Equals(rec.HalfAndHalfRule, "average_price", StringComparison.OrdinalIgnoreCase)
                        ? HalfAndHalfPricingRule.AveragePrice
                        : HalfAndHalfPricingRule.HighestHalf,
                    EnableOnlineServiceFee = rec.EnableOnlineServiceFee,
                    OnlineServiceFeePercent = rec.OnlineServiceFeePercent,
                    OnlineServiceFeeMin = rec.OnlineServiceFeeMin
                }, _settings.Store);
            }
        }
        catch { }
    }

    private static void CopyStoreConfig(StoreConfig src, StoreConfig dst)
    {
        dst.StoreName = src.StoreName;
        dst.AddressLine1 = src.AddressLine1;
        dst.City = src.City;
        dst.Postcode = src.Postcode;
        dst.Phone = src.Phone;
        dst.CurrencySymbol = src.CurrencySymbol;
        dst.VatRate = src.VatRate;
        dst.DefaultDeliveryFee = src.DefaultDeliveryFee;
        dst.FreeDeliveryOver = src.FreeDeliveryOver;
        dst.MinimumDeliveryOrder = src.MinimumDeliveryOrder;
        dst.MaxDeliveryMiles = src.MaxDeliveryMiles > 0 ? src.MaxDeliveryMiles : 5.0;
        dst.BusyMode = src.BusyMode;
        dst.BusyExtraMinutes = src.BusyExtraMinutes;
        dst.EnforceOpeningHours = src.EnforceOpeningHours;
        dst.OpeningHours = src.OpeningHours.Count > 0 ? src.OpeningHours : DayOpeningHours.CreateDefaultUkTakeawayWeek();
        dst.LoyaltyEnabled = src.LoyaltyEnabled;
        dst.LoyaltyPointsPerPound = src.LoyaltyPointsPerPound;
        dst.SmsNotificationsEnabled = src.SmsNotificationsEnabled;
        dst.NotificationChannel = src.NotificationChannel;
        dst.HalfAndHalfRule = src.HalfAndHalfRule;
        dst.EnableOnlineServiceFee = src.EnableOnlineServiceFee;
        dst.OnlineServiceFeePercent = src.OnlineServiceFeePercent;
        dst.OnlineServiceFeeMin = src.OnlineServiceFeeMin;
    }

    public async Task<(List<Category> Categories, List<MenuItem> Items)> GetMenuCatalogueAsync(bool includeInactive = false)
    {
        await InitializeAsync();

        if (IsDemoMode || _client is null)
        {
            await EnsureDemoMenuLoadedAsync();
            var demoCats = (_demoCategories ?? new List<Category>())
                .Where(c => includeInactive || c.IsActive)
                .OrderBy(c => c.SortOrder)
                .ToList();
            var demoItems = (_demoItems ?? new List<MenuItem>())
                .Where(i => includeInactive || i.IsAvailable)
                .OrderBy(i => i.SortOrder)
                .ToList();
            return (demoCats, demoItems);
        }

        var catResp = await _client.From<CategoryRecord>().Get();
        var itemResp = await _client.From<MenuItemRecord>().Get();
        var groupResp = await _client.From<ModifierGroupRecord>().Get();
        var optResp = await _client.From<ModifierOptionRecord>().Get();
        var linkResp = await _client.From<ItemModifierGroupRecord>().Get();

        var optionsByGroup = optResp.Models
            .OrderBy(o => o.SortOrder)
            .GroupBy(o => o.GroupId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(o => new ModifierOption
                {
                    Id = o.Id,
                    GroupId = o.GroupId,
                    Name = o.Name,
                    PriceDelta = o.PriceDelta,
                    SortOrder = o.SortOrder
                }).ToList());

        var groupsById = groupResp.Models.ToDictionary(
            g => g.Id,
            g => new ModifierGroup
            {
                Id = g.Id,
                Name = g.Name,
                MinSelections = g.MinSelections,
                MaxSelections = g.MaxSelections,
                Options = optionsByGroup.GetValueOrDefault(g.Id, new List<ModifierOption>())
            });

        var linksByItem = linkResp.Models
            .OrderBy(l => l.SortOrder)
            .GroupBy(l => l.MenuItemId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(l => groupsById.GetValueOrDefault(l.ModifierGroupId))
                      .Where(mg => mg is not null)
                      .Cast<ModifierGroup>()
                      .ToList());

        var categories = catResp.Models
            .Where(c => includeInactive || c.IsActive)
            .OrderBy(c => c.SortOrder)
            .Select(c => new Category
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                SortOrder = c.SortOrder,
                IsActive = c.IsActive
            }).ToList();

        var items = itemResp.Models
            .Where(i => includeInactive || i.IsAvailable)
            .OrderBy(i => i.SortOrder)
            .Select(i => new MenuItem
            {
                Id = i.Id,
                CategoryId = i.CategoryId,
                Name = i.Name,
                Description = i.Description,
                BasePrice = i.BasePrice,
                ImageUrl = i.ImageUrl,
                Allergens = i.Allergens?.ToList() ?? new List<string>(),
                IsZeroRatedVat = i.IsZeroRatedVat,
                AllowHalfAndHalf = i.AllowHalfAndHalf,
                IsAvailable = i.IsAvailable,
                SortOrder = i.SortOrder,
                ModifierGroups = linksByItem.GetValueOrDefault(i.Id, new List<ModifierGroup>())
            }).ToList();

        return (categories, items);
    }

    public async Task<Category> SaveCategoryAsync(Category category)
    {
        await InitializeAsync();
        if (category.Id == Guid.Empty) category.Id = Guid.NewGuid();

        if (IsDemoMode || _client is null)
        {
            await EnsureDemoMenuLoadedAsync();
            var idx = _demoCategories!.FindIndex(c => c.Id == category.Id);
            if (idx >= 0) _demoCategories[idx] = category;
            else _demoCategories.Add(category);
            await SaveDemoMenuAsync();
            OnMenuChanged?.Invoke();
            return category;
        }

        var record = new CategoryRecord
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            SortOrder = category.SortOrder,
            IsActive = category.IsActive
        };
        await _client.From<CategoryRecord>().Upsert(record);
        OnMenuChanged?.Invoke();
        return category;
    }

    public async Task DeleteCategoryAsync(Guid categoryId)
    {
        await InitializeAsync();
        if (IsDemoMode || _client is null)
        {
            await EnsureDemoMenuLoadedAsync();
            _demoCategories!.RemoveAll(c => c.Id == categoryId);
            _demoItems!.RemoveAll(i => i.CategoryId == categoryId);
            await SaveDemoMenuAsync();
            OnMenuChanged?.Invoke();
            return;
        }

        await _client.From<CategoryRecord>().Where(c => c.Id == categoryId).Delete();
        OnMenuChanged?.Invoke();
    }

    public async Task<MenuItem> SaveMenuItemAsync(MenuItem item)
    {
        await InitializeAsync();
        if (item.Id == Guid.Empty) item.Id = Guid.NewGuid();

        if (IsDemoMode || _client is null)
        {
            await EnsureDemoMenuLoadedAsync();
            var idx = _demoItems!.FindIndex(i => i.Id == item.Id);
            if (idx >= 0)
            {
                // Preserve existing modifier groups when editing in Demo Mode
                item.ModifierGroups = _demoItems[idx].ModifierGroups;
                _demoItems[idx] = item;
            }
            else
            {
                _demoItems.Add(item);
            }
            await SaveDemoMenuAsync();
            OnMenuChanged?.Invoke();
            return item;
        }

        var record = new MenuItemRecord
        {
            Id = item.Id,
            CategoryId = item.CategoryId,
            Name = item.Name,
            Description = item.Description,
            BasePrice = item.BasePrice,
            ImageUrl = item.ImageUrl,
            Allergens = item.Allergens.ToArray(),
            IsZeroRatedVat = item.IsZeroRatedVat,
            AllowHalfAndHalf = item.AllowHalfAndHalf,
            IsAvailable = item.IsAvailable,
            SortOrder = item.SortOrder
        };
        await _client.From<MenuItemRecord>().Upsert(record);
        OnMenuChanged?.Invoke();
        return item;
    }

    public async Task DeleteMenuItemAsync(Guid menuItemId)
    {
        await InitializeAsync();
        if (IsDemoMode || _client is null)
        {
            await EnsureDemoMenuLoadedAsync();
            _demoItems!.RemoveAll(i => i.Id == menuItemId);
            await SaveDemoMenuAsync();
            OnMenuChanged?.Invoke();
            return;
        }

        await _client.From<MenuItemRecord>().Where(i => i.Id == menuItemId).Delete();
        OnMenuChanged?.Invoke();
    }

    private async Task EnsureDemoMenuLoadedAsync()
    {
        if (_demoCategories is not null && _demoItems is not null) return;
        try
        {
            var savedCats = await _localStorage.GetItemAsync<List<Category>>(DemoCategoriesStorageKey);
            var savedItems = await _localStorage.GetItemAsync<List<MenuItem>>(DemoItemsStorageKey);
            if (savedCats is not null && savedItems is not null && savedCats.Count > 0)
            {
                _demoCategories = savedCats;
                _demoItems = savedItems;
                return;
            }
        }
        catch { }

        var (cats, items) = DemoMenuCatalog.Create();
        _demoCategories = cats;
        _demoItems = items;
        await SaveDemoMenuAsync();
    }

    private async Task SaveDemoMenuAsync()
    {
        await _localStorage.SetItemAsync(DemoCategoriesStorageKey, _demoCategories);
        await _localStorage.SetItemAsync(DemoItemsStorageKey, _demoItems);
    }

    public async Task<Order> CreateOrderAsync(Order order)
    {
        await InitializeAsync();

        if (IsDemoMode || _client is null)
        {
            await LoadDemoOrdersAsync();
            if (order.Id == Guid.Empty) order.Id = Guid.NewGuid();
            if (!order.RestaurantId.HasValue && _activeRestaurant is not null) order.RestaurantId = _activeRestaurant.Id;
            if (order.OrderNumber == 0) order.OrderNumber = _demoOrderSequence++;
            order.CreatedAt = DateTimeOffset.UtcNow;

            foreach (var item in order.Items)
            {
                if (item.Id == Guid.Empty) item.Id = Guid.NewGuid();
                item.OrderId = order.Id;
            }

            _demoOrders.Insert(0, order);
            await SaveDemoOrdersAsync();
            await AwardLoyaltyPointsAsync(order);
            OnOrderUpserted?.Invoke(order);
            OnOrdersChanged?.Invoke();
            return order;
        }

        var record = new OrderRecord
        {
            Id = order.Id == Guid.Empty ? Guid.NewGuid() : order.Id,
            RestaurantId = order.RestaurantId ?? _activeRestaurant?.Id,
            CustomerId = order.CustomerId,
            Source = order.Source.ToDbValue(),
            FulfillmentType = order.FulfillmentType.ToDbValue(),
            Status = order.Status.ToDbValue(),
            PaymentMethod = order.PaymentMethod.ToDbValue(),
            PaymentStatus = order.PaymentStatus.ToDbValue(),
            StripePaymentIntentId = order.StripePaymentIntentId,
            CustomerName = order.CustomerName,
            CustomerPhone = order.CustomerPhone,
            DeliveryAddress = order.DeliveryAddress,
            DeliveryPostcode = order.DeliveryPostcode,
            Subtotal = order.Subtotal,
            DeliveryFee = order.DeliveryFee,
            DiscountAmount = order.DiscountAmount,
            PromoCode = order.PromoCode,
            Total = order.Total,
            Notes = order.Notes,
            TableNumber = order.TableNumber,
            DriverName = order.DriverName,
            Printed = order.Printed
        };

        var inserted = await _client.From<OrderRecord>().Insert(record);
        var savedOrder = inserted.Model ?? record;
        order.Id = savedOrder.Id;
        order.OrderNumber = savedOrder.OrderNumber;
        order.CreatedAt = savedOrder.CreatedAt;

        if (order.Items.Count > 0)
        {
            var itemRecords = order.Items.Select(i => new OrderItemRecord
            {
                Id = i.Id == Guid.Empty ? Guid.NewGuid() : i.Id,
                OrderId = order.Id,
                MenuItemId = i.MenuItemId,
                ItemNameSnapshot = i.ItemNameSnapshot,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                SelectedModifiers = i.SelectedModifiers,
                AllergensSnapshot = i.AllergensSnapshot.ToArray(),
                IsZeroRatedVat = i.IsZeroRatedVat,
                LineTotal = i.LineTotal
            }).ToList();

            await _client.From<OrderItemRecord>().Insert(itemRecords);
        }

        OnOrderUpserted?.Invoke(order);
        OnOrdersChanged?.Invoke();
        return order;
    }

    public async Task CancelOrderAsync(Guid orderId, string? reason = null)
    {
        await InitializeAsync();

        if (IsDemoMode || _client is null)
        {
            await LoadDemoOrdersAsync();
            var target = _demoOrders.FirstOrDefault(o => o.Id == orderId);
            if (target is not null)
            {
                target.Status = OrderStatus.Cancelled;
                target.RefundedAmount = target.Total;
                target.DeliveryFeeRefunded = target.DeliveryFee > 0m;
                target.RefundReason = string.IsNullOrWhiteSpace(reason) ? "Full refund / cancelled" : reason.Trim();
                foreach (var item in target.Items) item.IsRefunded = true;
                if (target.PaymentStatus is PaymentStatus.Paid or PaymentStatus.PartiallyRefunded)
                {
                    target.PaymentStatus = PaymentStatus.Refunded;
                }
                await SaveDemoOrdersAsync();
                OnOrderUpserted?.Invoke(target);
                OnOrdersChanged?.Invoke();
            }
            return;
        }

        var existing = await GetOrderByIdAsync(orderId);
        var fullRefund = existing?.Total ?? 0m;

        await _client.From<OrderRecord>()
            .Where(o => o.Id == orderId)
            .Set(o => o.Status, OrderStatus.Cancelled.ToDbValue())
            .Set(o => o.PaymentStatus, PaymentStatus.Refunded.ToDbValue())
            .Set(o => o.RefundedAmount, fullRefund)
            .Set(o => o.DeliveryFeeRefunded, (existing?.DeliveryFee ?? 0m) > 0m)
            .Set(o => o.RefundReason!, string.IsNullOrWhiteSpace(reason) ? "Full refund / cancelled" : reason.Trim())
            .Update();

        await _client.From<OrderItemRecord>()
            .Where(i => i.OrderId == orderId)
            .Set(i => i.IsRefunded, true)
            .Update();

        var updated = await GetOrderByIdAsync(orderId);
        if (updated is not null) OnOrderUpserted?.Invoke(updated);
        OnOrdersChanged?.Invoke();
    }

    public async Task<Order?> RefundOrderItemsAsync(
        Guid orderId,
        IEnumerable<Guid> itemIdsToRefund,
        bool refundDeliveryFee,
        string? reason)
    {
        await InitializeAsync();
        var ids = itemIdsToRefund.ToHashSet();

        if (IsDemoMode || _client is null)
        {
            await LoadDemoOrdersAsync();
            var target = _demoOrders.FirstOrDefault(o => o.Id == orderId);
            if (target is null) return null;

            decimal newlyRefunded = 0m;
            foreach (var item in target.Items)
            {
                if (ids.Contains(item.Id) && !item.IsRefunded)
                {
                    item.IsRefunded = true;
                    newlyRefunded += item.LineTotal;
                }
            }

            if (refundDeliveryFee && target.DeliveryFee > 0m && !target.DeliveryFeeRefunded)
            {
                target.DeliveryFeeRefunded = true;
                newlyRefunded += target.DeliveryFee;
            }

            target.RefundedAmount = Math.Min(target.Total, PricingCalculator.RoundCurrency(target.RefundedAmount + newlyRefunded));
            if (!string.IsNullOrWhiteSpace(reason))
            {
                target.RefundReason = string.IsNullOrWhiteSpace(target.RefundReason)
                    ? reason.Trim()
                    : $"{target.RefundReason}; {reason.Trim()}";
            }

            if (target.RefundedAmount >= target.Total)
            {
                target.PaymentStatus = PaymentStatus.Refunded;
            }
            else if (target.RefundedAmount > 0m)
            {
                target.PaymentStatus = PaymentStatus.PartiallyRefunded;
            }

            await SaveDemoOrdersAsync();
            OnOrderUpserted?.Invoke(target);
            OnOrdersChanged?.Invoke();
            return target;
        }

        var order = await GetOrderByIdAsync(orderId);
        if (order is null) return null;

        decimal delta = 0m;
        foreach (var item in order.Items)
        {
            if (ids.Contains(item.Id) && !item.IsRefunded)
            {
                delta += item.LineTotal;
                await _client.From<OrderItemRecord>()
                    .Where(i => i.Id == item.Id)
                    .Set(i => i.IsRefunded, true)
                    .Update();
            }
        }

        var markDeliveryRefunded = order.DeliveryFeeRefunded;
        if (refundDeliveryFee && order.DeliveryFee > 0m && !order.DeliveryFeeRefunded)
        {
            markDeliveryRefunded = true;
            delta += order.DeliveryFee;
        }

        var newRefunded = Math.Min(order.Total, PricingCalculator.RoundCurrency(order.RefundedAmount + delta));
        var newPayStatus = newRefunded >= order.Total
            ? PaymentStatus.Refunded
            : (newRefunded > 0m ? PaymentStatus.PartiallyRefunded : order.PaymentStatus);

        var combinedReason = string.IsNullOrWhiteSpace(reason)
            ? order.RefundReason
            : (string.IsNullOrWhiteSpace(order.RefundReason) ? reason.Trim() : $"{order.RefundReason}; {reason.Trim()}");

        await _client.From<OrderRecord>()
            .Where(o => o.Id == orderId)
            .Set(o => o.RefundedAmount, newRefunded)
            .Set(o => o.DeliveryFeeRefunded, markDeliveryRefunded)
            .Set(o => o.RefundReason!, combinedReason ?? string.Empty)
            .Set(o => o.PaymentStatus, newPayStatus.ToDbValue())
            .Update();

        var updated = await GetOrderByIdAsync(orderId);
        if (updated is not null) OnOrderUpserted?.Invoke(updated);
        OnOrdersChanged?.Invoke();
        return updated;
    }

    public async Task<List<Order>> GetAllOrdersAsync()
    {
        await InitializeAsync();

        if (IsDemoMode || _client is null)
        {
            await LoadDemoOrdersAsync();
            return _demoOrders.OrderByDescending(o => o.CreatedAt).ToList();
        }

        var orderResp = await _client.From<OrderRecord>().Get();
        var itemResp = await _client.From<OrderItemRecord>().Get();
        var itemsByOrder = itemResp.Models.GroupBy(i => i.OrderId).ToDictionary(g => g.Key, g => g.ToList());

        return orderResp.Models
            .Select(r => MapOrder(r, itemsByOrder.GetValueOrDefault(r.Id, new List<OrderItemRecord>())))
            .OrderByDescending(o => o.CreatedAt)
            .ToList();
    }

    // -------------------------------------------------------------------------
    // Promo Codes CRUD & Lookup (Live Supabase + Demo Fallback)
    // -------------------------------------------------------------------------
    public async Task<List<PromoCode>> GetPromoCodesAsync()
    {
        await InitializeAsync();

        if (!IsDemoMode && _client is not null)
        {
            var resp = await _client.From<PromoCodeRecord>().Get();
            return resp.Models
                .Select(p => new PromoCode
                {
                    Id = p.Id,
                    Code = p.Code,
                    Description = p.Description,
                    DiscountType = string.Equals(p.DiscountType, "fixed", StringComparison.OrdinalIgnoreCase)
                        ? DiscountType.Fixed
                        : DiscountType.Percentage,
                    DiscountValue = p.DiscountValue,
                    MinOrderAmount = p.MinOrderAmount,
                    IsActive = p.IsActive,
                    ExpiresAt = p.ExpiresAt,
                    UsageCount = p.UsageCount
                })
                .OrderBy(p => p.Code)
                .ToList();
        }

        await EnsureDemoPromosLoadedAsync();
        return _demoPromos!.OrderBy(p => p.Code).ToList();
    }

    public async Task<PromoCode?> FindPromoCodeAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var all = await GetPromoCodesAsync();
        var trimmed = code.Trim();
        return all.FirstOrDefault(p => string.Equals(p.Code, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    public async Task SavePromoCodeAsync(PromoCode promo)
    {
        await InitializeAsync();
        promo.Code = promo.Code.Trim().ToUpperInvariant();
        if (promo.Id == Guid.Empty) promo.Id = Guid.NewGuid();

        if (!IsDemoMode && _client is not null)
        {
            await _client.From<PromoCodeRecord>().Upsert(new PromoCodeRecord
            {
                Id = promo.Id,
                Code = promo.Code,
                Description = promo.Description,
                DiscountType = promo.DiscountType == DiscountType.Fixed ? "fixed" : "percentage",
                DiscountValue = promo.DiscountValue,
                MinOrderAmount = promo.MinOrderAmount,
                IsActive = promo.IsActive,
                ExpiresAt = promo.ExpiresAt,
                UsageCount = promo.UsageCount
            });
            return;
        }

        await EnsureDemoPromosLoadedAsync();
        var idx = _demoPromos!.FindIndex(p => p.Id == promo.Id);
        if (idx >= 0) _demoPromos[idx] = promo;
        else _demoPromos.Add(promo);

        await _localStorage.SetItemAsync(DemoPromosStorageKey, _demoPromos);
    }

    public async Task DeletePromoCodeAsync(Guid promoId)
    {
        await InitializeAsync();

        if (!IsDemoMode && _client is not null)
        {
            await _client.From<PromoCodeRecord>().Where(p => p.Id == promoId).Delete();
            return;
        }

        await EnsureDemoPromosLoadedAsync();
        _demoPromos!.RemoveAll(p => p.Id == promoId);
        await _localStorage.SetItemAsync(DemoPromosStorageKey, _demoPromos);
    }

    private async Task EnsureDemoPromosLoadedAsync()
    {
        if (_demoPromos is not null) return;
        try
        {
            var saved = await _localStorage.GetItemAsync<List<PromoCode>>(DemoPromosStorageKey);
            if (saved is not null)
            {
                _demoPromos = saved;
                return;
            }
        }
        catch { }

        _demoPromos =
        [
            new PromoCode { Code = "WELCOME10", Description = "10% off your direct order", DiscountType = DiscountType.Percentage, DiscountValue = 10m, MinOrderAmount = 10m, IsActive = true },
            new PromoCode { Code = "DIRECT5", Description = "£5 off orders over £25", DiscountType = DiscountType.Fixed, DiscountValue = 5m, MinOrderAmount = 25m, IsActive = true }
        ];
        await _localStorage.SetItemAsync(DemoPromosStorageKey, _demoPromos);
    }

    // -------------------------------------------------------------------------
    // Loyalty Points (Live Supabase + Demo Fallback)
    // -------------------------------------------------------------------------
    public async Task<List<LoyaltyAccount>> GetLoyaltyAccountsAsync()
    {
        await InitializeAsync();

        if (!IsDemoMode && _client is not null)
        {
            var resp = await _client.From<LoyaltyAccountRecord>().Get();
            return resp.Models
                .Select(l => new LoyaltyAccount
                {
                    Phone = l.Phone,
                    CustomerName = l.CustomerName ?? "Customer",
                    Points = l.Points,
                    LifetimePoints = l.LifetimePoints,
                    UpdatedAt = l.UpdatedAt
                })
                .OrderByDescending(l => l.Points)
                .ToList();
        }

        await EnsureDemoLoyaltyLoadedAsync();
        return _demoLoyalty!.OrderByDescending(l => l.Points).ToList();
    }

    public async Task<LoyaltyAccount?> GetLoyaltyAccountAsync(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return null;
        var accounts = await GetLoyaltyAccountsAsync();
        var clean = phone.Trim();
        return accounts.FirstOrDefault(a => string.Equals(a.Phone, clean, StringComparison.OrdinalIgnoreCase));
    }

    public async Task AwardLoyaltyPointsAsync(Order order)
    {
        if (!_settings.Store.LoyaltyEnabled || string.IsNullOrWhiteSpace(order.CustomerPhone)) return;
        var earned = (int)Math.Floor(order.Total) * Math.Max(1, _settings.Store.LoyaltyPointsPerPound);
        if (earned <= 0) return;

        var clean = order.CustomerPhone.Trim();

        if (!IsDemoMode && _client is not null)
        {
            try
            {
                var existing = await _client.From<LoyaltyAccountRecord>()
                    .Where(a => a.Phone == clean)
                    .Single();

                var rec = existing ?? new LoyaltyAccountRecord { Phone = clean };
                rec.CustomerName = string.IsNullOrWhiteSpace(order.CustomerName) ? (rec.CustomerName ?? "Customer") : order.CustomerName;
                rec.Points += earned;
                rec.LifetimePoints += earned;
                rec.UpdatedAt = DateTimeOffset.UtcNow;
                await _client.From<LoyaltyAccountRecord>().Upsert(rec);
            }
            catch { }
            return;
        }

        await EnsureDemoLoyaltyLoadedAsync();
        var loyaltyList = _demoLoyalty ??= new List<LoyaltyAccount>();
        var acct = loyaltyList.FirstOrDefault(a => string.Equals(a.Phone, clean, StringComparison.OrdinalIgnoreCase));
        if (acct is null)
        {
            acct = new LoyaltyAccount { Phone = clean, CustomerName = order.CustomerName ?? "Customer" };
            loyaltyList.Add(acct);
        }
        acct.Points += earned;
        acct.LifetimePoints += earned;
        if (!string.IsNullOrWhiteSpace(order.CustomerName)) acct.CustomerName = order.CustomerName;
        acct.UpdatedAt = DateTimeOffset.UtcNow;
        await _localStorage.SetItemAsync(DemoLoyaltyStorageKey, _demoLoyalty);
    }

    private async Task EnsureDemoLoyaltyLoadedAsync()
    {
        if (_demoLoyalty is not null) return;
        try
        {
            var saved = await _localStorage.GetItemAsync<List<LoyaltyAccount>>(DemoLoyaltyStorageKey);
            if (saved is not null) { _demoLoyalty = saved; return; }
        }
        catch { }

        _demoLoyalty =
        [
            new LoyaltyAccount { Phone = "07700 900123", CustomerName = "Alex Turner", Points = 85, LifetimePoints = 185 }
        ];
        await _localStorage.SetItemAsync(DemoLoyaltyStorageKey, _demoLoyalty);
    }

    // -------------------------------------------------------------------------
    // Notification Audit Log (Live Supabase + Demo Fallback)
    // -------------------------------------------------------------------------
    public async Task<List<NotificationLog>> GetNotificationLogsAsync()
    {
        await InitializeAsync();

        if (!IsDemoMode && _client is not null)
        {
            var resp = await _client.From<NotificationLogRecord>().Get();
            return resp.Models
                .Select(n => new NotificationLog
                {
                    Id = n.Id,
                    OrderId = n.OrderId,
                    OrderNumber = n.OrderNumber,
                    Channel = n.Channel,
                    RecipientPhone = n.RecipientPhone,
                    Message = n.Message,
                    Status = n.Status,
                    CreatedAt = n.CreatedAt
                })
                .OrderByDescending(n => n.CreatedAt)
                .Take(100)
                .ToList();
        }

        if (_demoNotifications is null)
        {
            try
            {
                _demoNotifications = await _localStorage.GetItemAsync<List<NotificationLog>>(DemoNotifStorageKey) ?? new();
            }
            catch { _demoNotifications = new(); }
        }
        return _demoNotifications.OrderByDescending(n => n.CreatedAt).ToList();
    }

    public async Task LogNotificationAsync(NotificationLog log)
    {
        await InitializeAsync();

        if (!IsDemoMode && _client is not null)
        {
            try
            {
                await _client.From<NotificationLogRecord>().Insert(new NotificationLogRecord
                {
                    Id = log.Id == Guid.Empty ? Guid.NewGuid() : log.Id,
                    OrderId = log.OrderId,
                    OrderNumber = log.OrderNumber,
                    Channel = log.Channel,
                    RecipientPhone = log.RecipientPhone,
                    Message = log.Message,
                    Status = log.Status,
                    CreatedAt = log.CreatedAt
                });
            }
            catch { }
            return;
        }

        await GetNotificationLogsAsync();
        _demoNotifications!.Insert(0, log);
        if (_demoNotifications.Count > 100) _demoNotifications = _demoNotifications.Take(100).ToList();
        await _localStorage.SetItemAsync(DemoNotifStorageKey, _demoNotifications);
    }

    public async Task<List<Order>> GetActiveOrdersAsync()
    {
        await InitializeAsync();

        if (IsDemoMode || _client is null)
        {
            await LoadDemoOrdersAsync();
            return _demoOrders
                .Where(o => o.Status is not OrderStatus.Completed and not OrderStatus.Cancelled)
                .OrderBy(o => o.CreatedAt)
                .ToList();
        }

        var orderResp = await _client.From<OrderRecord>().Get();
        var itemResp = await _client.From<OrderItemRecord>().Get();
        var itemsByOrder = itemResp.Models.GroupBy(i => i.OrderId).ToDictionary(g => g.Key, g => g.ToList());

        return orderResp.Models
            .Select(r => MapOrder(r, itemsByOrder.GetValueOrDefault(r.Id, new List<OrderItemRecord>())))
            .Where(o => o.Status is not OrderStatus.Completed and not OrderStatus.Cancelled)
            .OrderBy(o => o.CreatedAt)
            .ToList();
    }

    public async Task<Order?> GetOrderByIdAsync(Guid orderId)
    {
        await InitializeAsync();

        if (IsDemoMode || _client is null)
        {
            await LoadDemoOrdersAsync();
            return _demoOrders.FirstOrDefault(o => o.Id == orderId);
        }

        var orderResp = await _client.From<OrderRecord>()
            .Where(o => o.Id == orderId)
            .Single();

        if (orderResp is null) return null;

        var itemsResp = await _client.From<OrderItemRecord>()
            .Where(i => i.OrderId == orderId)
            .Get();

        return MapOrder(orderResp, itemsResp.Models);
    }

    public async Task<Order?> LookupCustomerByPhoneAsync(string phone)
    {
        await InitializeAsync();
        if (string.IsNullOrWhiteSpace(phone)) return null;
        var clean = phone.Trim();

        if (IsDemoMode || _client is null)
        {
            await LoadDemoOrdersAsync();
            return _demoOrders.FirstOrDefault(o =>
                !string.IsNullOrWhiteSpace(o.CustomerPhone) &&
                o.CustomerPhone.Contains(clean, StringComparison.OrdinalIgnoreCase));
        }

        var resp = await _client.From<OrderRecord>()
            .Where(o => o.CustomerPhone == clean)
            .Get();

        var latest = resp.Models.OrderByDescending(o => o.CreatedAt).FirstOrDefault();
        return latest is null ? null : MapOrder(latest, new List<OrderItemRecord>());
    }

    public async Task UpdateOrderStatusAsync(Guid orderId, OrderStatus newStatus)
    {
        await InitializeAsync();

        if (IsDemoMode || _client is null)
        {
            await LoadDemoOrdersAsync();
            var target = _demoOrders.FirstOrDefault(o => o.Id == orderId);
            if (target is not null)
            {
                target.Status = newStatus;
                await SaveDemoOrdersAsync();
                OnOrderUpserted?.Invoke(target);
                OnOrdersChanged?.Invoke();
            }
            return;
        }

        await _client.From<OrderRecord>()
            .Where(o => o.Id == orderId)
            .Set(o => o.Status, newStatus.ToDbValue())
            .Update();

        var updated = await GetOrderByIdAsync(orderId);
        if (updated is not null)
        {
            OnOrderUpserted?.Invoke(updated);
        }
        OnOrdersChanged?.Invoke();
    }

    public async Task SubscribeToOrdersRealtimeAsync()
    {
        await InitializeAsync();
        if (IsDemoMode || _client is null || _realtimeSubscribed) return;

        try
        {
            await _client.From<OrderRecord>().On(
                Supabase.Realtime.PostgresChanges.PostgresChangesOptions.ListenType.All,
                async (_, change) =>
                {
                    var model = change.Model<OrderRecord>();
                    if (model is not null)
                    {
                        var full = await GetOrderByIdAsync(model.Id);
                        if (full is not null)
                        {
                            OnOrderUpserted?.Invoke(full);
                        }
                    }
                    OnOrdersChanged?.Invoke();
                });

            _realtimeSubscribed = true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SupabaseService] Realtime subscription warning: {ex.Message}");
        }
    }

    private async Task LoadDemoOrdersAsync()
    {
        var saved = await _localStorage.GetItemAsync<List<Order>>(DemoOrdersStorageKey);
        var seq = await _localStorage.GetItemAsync<int?>(DemoOrderSeqKey);
        if (saved is not null)
        {
            _demoOrders = saved;
            _demoOrderSequence = seq ?? Math.Max(1001, saved.Select(o => o.OrderNumber).DefaultIfEmpty(1000).Max() + 1);
            return;
        }

        // Seed 2 realistic sample tickets so KDS & POS feel alive immediately in Demo Mode
        _demoOrders =
        [
            new Order
            {
                Id = Guid.NewGuid(),
                OrderNumber = 1001,
                Source = OrderSource.WebStorefront,
                FulfillmentType = FulfillmentType.Delivery,
                Status = OrderStatus.Pending,
                PaymentMethod = PaymentMethod.StripeOnline,
                PaymentStatus = PaymentStatus.Paid,
                CustomerName = "Alex Turner",
                CustomerPhone = "07700 900123",
                DeliveryAddress = "14 Oak Avenue",
                DeliveryPostcode = "SW1A 2AA",
                Subtotal = 19.30m,
                DeliveryFee = 1.50m,
                Total = 20.80m,
                Notes = "Ring doorbell twice",
                CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-4),
                Items =
                [
                    new OrderItem
                    {
                        ItemNameSnapshot = "Pepperoni Feast",
                        Quantity = 1,
                        UnitPrice = 15.00m,
                        LineTotal = 15.00m,
                        SelectedModifiers =
                        [
                            new SelectedModifier { GroupName = "Choose Your Size", OptionName = "12\" Large", PriceDelta = 2.50m },
                            new SelectedModifier { GroupName = "Choose Your Crust", OptionName = "Stuffed Crust", PriceDelta = 2.00m }
                        ]
                    },
                    new OrderItem
                    {
                        ItemNameSnapshot = "Cheesy Chips",
                        Quantity = 1,
                        UnitPrice = 4.30m,
                        LineTotal = 4.30m
                    }
                ]
            },
            new Order
            {
                Id = Guid.NewGuid(),
                OrderNumber = 1002,
                Source = OrderSource.PosWalkin,
                FulfillmentType = FulfillmentType.Collection,
                Status = OrderStatus.Preparing,
                PaymentMethod = PaymentMethod.Cash,
                PaymentStatus = PaymentStatus.Paid,
                CustomerName = "Walk-in #2",
                Subtotal = 10.00m,
                Total = 10.00m,
                CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-9),
                Items =
                [
                    new OrderItem
                    {
                        ItemNameSnapshot = "Donner Kebab",
                        Quantity = 1,
                        UnitPrice = 7.50m,
                        LineTotal = 7.50m,
                        SelectedModifiers =
                        [
                            new SelectedModifier { GroupName = "Choose Your Salad", OptionName = "All Salad" },
                            new SelectedModifier { GroupName = "Choose Your Sauce", OptionName = "Garlic Mayo" },
                            new SelectedModifier { GroupName = "Choose Your Sauce", OptionName = "Chilli Sauce" }
                        ]
                    },
                    new OrderItem
                    {
                        ItemNameSnapshot = "Regular Fries",
                        Quantity = 1,
                        UnitPrice = 2.50m,
                        LineTotal = 2.50m
                    }
                ]
            }
        ];
        _demoOrderSequence = 1003;
        await SaveDemoOrdersAsync();
    }

    private async Task SaveDemoOrdersAsync()
    {
        await _localStorage.SetItemAsync(DemoOrdersStorageKey, _demoOrders);
        await _localStorage.SetItemAsync(DemoOrderSeqKey, _demoOrderSequence);
    }

    private static Order MapOrder(OrderRecord r, List<OrderItemRecord> itemRecords)
    {
        return new Order
        {
            Id = r.Id,
            RestaurantId = r.RestaurantId,
            OrderNumber = r.OrderNumber,
            CustomerId = r.CustomerId,
            Source = EnumDbExtensions.ParseOrderSource(r.Source),
            FulfillmentType = EnumDbExtensions.ParseFulfillmentType(r.FulfillmentType),
            Status = EnumDbExtensions.ParseOrderStatus(r.Status),
            PaymentMethod = EnumDbExtensions.ParsePaymentMethod(r.PaymentMethod),
            PaymentStatus = EnumDbExtensions.ParsePaymentStatus(r.PaymentStatus),
            StripePaymentIntentId = r.StripePaymentIntentId,
            CustomerName = r.CustomerName,
            CustomerPhone = r.CustomerPhone,
            DeliveryAddress = r.DeliveryAddress,
            DeliveryPostcode = r.DeliveryPostcode,
            Subtotal = r.Subtotal,
            DeliveryFee = r.DeliveryFee,
            DiscountAmount = r.DiscountAmount,
            PromoCode = r.PromoCode,
            Total = r.Total,
            RefundedAmount = r.RefundedAmount,
            RefundReason = r.RefundReason,
            DeliveryFeeRefunded = r.DeliveryFeeRefunded,
            Notes = r.Notes,
            TableNumber = r.TableNumber,
            DriverName = r.DriverName,
            Printed = r.Printed,
            CreatedAt = r.CreatedAt,
            Items = itemRecords.Select(i => new OrderItem
            {
                Id = i.Id,
                OrderId = i.OrderId,
                MenuItemId = i.MenuItemId,
                ItemNameSnapshot = i.ItemNameSnapshot,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                LineTotal = i.LineTotal,
                IsRefunded = i.IsRefunded,
                AllergensSnapshot = i.AllergensSnapshot?.ToList() ?? new List<string>(),
                IsZeroRatedVat = i.IsZeroRatedVat,
                SelectedModifiers = ParseModifiers(i.SelectedModifiers)
            }).ToList()
        };
    }

    private static List<SelectedModifier> ParseModifiers(object? raw)
    {
        if (raw is null) return new List<SelectedModifier>();
        try
        {
            var json = raw is string s ? s : JsonSerializer.Serialize(raw);
            return JsonSerializer.Deserialize<List<SelectedModifier>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new List<SelectedModifier>();
        }
        catch
        {
            return new List<SelectedModifier>();
        }
    }
}
