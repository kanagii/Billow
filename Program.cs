using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;
using Billow;
using Billow.Services;
using Supabase;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Keys come from wwwroot/appsettings.json (written from environment variables at deploy time, see scripts/).
var url = builder.Configuration["SupabaseUrl"];
var key = builder.Configuration["SupabaseAnonKey"];

builder.Services.AddSingleton(sp => new Supabase.Client(url ?? "", key ?? "", new SupabaseOptions
{
    AutoRefreshToken = true,
    AutoConnectRealtime = false,
    SessionHandler = new BrowserSessionHandler(sp.GetRequiredService<IJSRuntime>())
}));

builder.Services.AddAuthorizationCore();
builder.Services.AddScoped<AuthenticationStateProvider, SupabaseAuthStateProvider>();
builder.Services.AddScoped<SubscriptionService>();
builder.Services.AddScoped<ToastService>();

var host = builder.Build();
if (!string.IsNullOrWhiteSpace(url) && !url.StartsWith("__"))
{
    var supabase = host.Services.GetRequiredService<Supabase.Client>();
    // supabase-csharp 0.16 never reads the persisted session by itself: InitializeAsync only refreshes a session that is
    // already loaded. Load it from BrowserSessionHandler first, or every page reload signs the user out
    // (and a password-reset page reload would lose its recovery session).
    supabase.Auth.LoadSession();
    try { await supabase.InitializeAsync(); }   // refreshes the token; an expired or revoked session is discarded
    catch (Exception ex) { Console.WriteLine($"[auth] session restore skipped: {ex.GetType().Name}"); }
}

await host.RunAsync();
