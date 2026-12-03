using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Shelfie.Web.Components;
using Shelfie.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Fake login state, one per browser tab (Blazor circuit).
builder.Services.AddScoped<Session>();

// All data comes from Shelfie.API.
var apiBaseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5031";
builder.Services.AddHttpClient<ApiClient>(c => c.BaseAddress = new Uri(apiBaseUrl));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
