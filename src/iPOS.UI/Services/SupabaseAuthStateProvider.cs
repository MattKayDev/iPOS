using System.Security.Claims;
using iPOS.Shared.Enums;
using iPOS.Shared.Services;
using Microsoft.AspNetCore.Components.Authorization;

namespace iPOS.Client.Services;

/// <summary>
/// Integrates Supabase Auth JWTs (and Demo Mode role switching) with Blazor's
/// AuthorizeView and [Authorize(Roles = "...")] pipeline.
/// </summary>
public sealed class SupabaseAuthStateProvider : AuthenticationStateProvider
{
    private const string DemoRoleStorageKey = "ipos_demo_role_v2";
    private readonly SupabaseService _supabaseService;
    private readonly IAppStorageService _localStorage;

    public SupabaseAuthStateProvider(SupabaseService supabaseService, IAppStorageService localStorage)
    {
        _supabaseService = supabaseService;
        _localStorage = localStorage;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        await _supabaseService.InitializeAsync();

        if (_supabaseService.IsDemoMode)
        {
            var savedRole = await _localStorage.GetItemAsync<string>(DemoRoleStorageKey);
            var role = string.IsNullOrWhiteSpace(savedRole) ? UserRole.Admin : EnumDbExtensions.ParseUserRole(savedRole);
            var demoIdentity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, "00000000-0000-0000-0000-000000000099"),
                new Claim(ClaimTypes.Name, $"Demo {role}"),
                new Claim(ClaimTypes.Email, $"{role.ToDbValue()}@demo.ipos.local"),
                new Claim(ClaimTypes.Role, role.ToDbValue())
            ], "DemoAuth");

            return new AuthenticationState(new ClaimsPrincipal(demoIdentity));
        }

        var session = _supabaseService.RawClient?.Auth.CurrentSession;
        var user = _supabaseService.RawClient?.Auth.CurrentUser;
        if (session is null || user is null)
        {
            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
        }

        var roleValue = "customer";
        try
        {
            if (Guid.TryParse(user.Id, out var userId) && _supabaseService.RawClient is not null)
            {
                var profile = await _supabaseService.RawClient
                    .From<ProfileRecord>()
                    .Where(p => p.Id == userId)
                    .Single();
                if (profile is not null && !string.IsNullOrWhiteSpace(profile.Role))
                {
                    roleValue = profile.Role;
                }
            }
        }
        catch
        {
            // Default to customer if profile fetch fails
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id ?? string.Empty),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(ClaimTypes.Name, user.Email ?? "User"),
            new(ClaimTypes.Role, roleValue)
        };

        return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, "SupabaseJwt")));
    }

    public async Task<(bool Success, string? Error)> SignInAsync(string email, string password)
    {
        await _supabaseService.InitializeAsync();
        if (_supabaseService.IsDemoMode)
        {
            await SetDemoRoleAsync(UserRole.Admin);
            return (true, null);
        }

        try
        {
            await _supabaseService.RawClient!.Auth.SignIn(email, password);
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task<(bool Success, string? Error)> SignUpAsync(string email, string password, string? fullName = null)
    {
        await _supabaseService.InitializeAsync();
        if (_supabaseService.IsDemoMode)
        {
            await SetDemoRoleAsync(UserRole.Customer);
            return (true, null);
        }

        try
        {
            var options = new Supabase.Gotrue.SignUpOptions
            {
                Data = new Dictionary<string, object>
                {
                    ["full_name"] = fullName ?? string.Empty
                }
            };
            await _supabaseService.RawClient!.Auth.SignUp(email, password, options);
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task SignOutAsync()
    {
        if (!_supabaseService.IsDemoMode && _supabaseService.RawClient is not null)
        {
            await _supabaseService.RawClient.Auth.SignOut();
        }
        else
        {
            await _localStorage.SetItemAsync(DemoRoleStorageKey, UserRole.Customer.ToDbValue());
        }

        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public async Task SetDemoRoleAsync(UserRole role)
    {
        await _localStorage.SetItemAsync(DemoRoleStorageKey, role.ToDbValue());
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }
}
