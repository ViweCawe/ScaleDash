using MudBlazor.Services;
using ScaleDashboardDemo.Client.Pages;
using ScaleDashboardDemo.Components;
using ScaleDashboardDemo.Hubs;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();
builder.Services.AddMudServices(); 
builder.Services.AddHostedService<DashboardUpdateService>();
var apiUrl = builder.Configuration["DashboardApiUrl"] ?? "https://localhost:7098";
builder.Services.AddHttpClient("DashboardApi", client =>
{
    client.BaseAddress = new Uri(apiUrl);
});
//
builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("DashboardApi"));


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment()) 
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(ScaleDashboardDemo.Client._Imports).Assembly);
app.MapHub<DashboardHub>("/dashboardHub");

app.Run();
