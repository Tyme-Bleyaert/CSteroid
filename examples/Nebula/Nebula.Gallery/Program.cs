using CSteroid.Nebula;
using Nebula.Gallery;
using Nebula.Gallery.Components;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddScoped<GalleryFrameworkState>();
// Each keyed preview must resolve the current profile instead of reusing the circuit's first selection.
builder.Services.AddTransient<INebulaProfile>(services =>
    services.GetRequiredService<GalleryFrameworkState>().Selected.Profile);
builder.Services.AddSingleton(await GalleryComponentCatalog.CreateAsync());

var app = builder.Build();

app.UseStaticFiles();
app.MapStaticAssets();
app.UseAntiforgery();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
