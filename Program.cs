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
    await host.Services.GetRequiredService<Supabase.Client>().InitializeAsync();

await host.RunAsync();
