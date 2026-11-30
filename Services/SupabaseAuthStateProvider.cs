using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace Billow.Services;

public class SupabaseAuthStateProvider : AuthenticationStateProvider
{
    readonly Supabase.Client _client;

    public SupabaseAuthStateProvider(Supabase.Client client)
    {
        _client = client;
        _client.Auth.AddStateChangedListener((_, _) => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync()));
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var user = _client.Auth.CurrentUser;
        if (user is null) return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));

        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id ?? ""),
            new Claim(ClaimTypes.Name, user.Email ?? "user")
        }, "supabase");
        return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identity)));
    }
}
