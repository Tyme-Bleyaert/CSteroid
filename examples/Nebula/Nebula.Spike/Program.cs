using CSteroid.Nebula;
using Nebula.Spike.Components;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddNebula();

var app = builder.Build();

app.UseStaticFiles();
#if NET10_0
app.MapStaticAssets();
#endif
app.UseAntiforgery();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
