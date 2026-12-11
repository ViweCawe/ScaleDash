using System.Net;
using MudBlazor.Services;
using ScaleDashboardDemo.Components;
using ScaleDashboardDemo.Hubs;
using ScaleDashboardDemo.Telemetry;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddWindowsService(options => options.ServiceName = "ScaleDash");
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMudServices();
builder.Services.AddOptions<TelemetryOptions>()
    .BindConfiguration("Telemetry")
    .Validate(options => options.IsValid(), "Configure one Top and one Lower station with distinct indicator identities and valid ports. Simulation needs blank indicator hosts and a cycle between 6 and 60 seconds.")
    .ValidateOnStart();
builder.Services.AddOptions<TelemetryOptions>()
    .Validate<TelemetryStore>((options, store) => !options.Simulation.Enabled || store.IsSimulationDatabase,
        "Simulation requires ConnectionStrings:ScaleDatabase to target the ScaleDashDemo database.");
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TelemetryStore>();
builder.Services.AddSingleton<DashboardUpdateService>();
builder.Services.AddSingleton<TelemetryIngestion>();
builder.Services.AddHostedService<ScaleTcpWorker>();
builder.Services.AddHostedService<ScaleSimulator>();

var app = builder.Build();

app.Use(async (context, next) =>
{
    var request = context.Request;
    var address = context.Connection.RemoteIpAddress;
    if (address?.IsIPv4MappedToIPv6 == true)
        address = address.MapToIPv4();

    var origin = request.Headers.Origin;
    var localHost = request.Host.Host is "localhost" or "127.0.0.1" or "[::1]";
    var validOrigin = origin.Count == 0 ||
        origin.Count == 1 && string.Equals(origin[0], $"{request.Scheme}://{request.Host}",
            StringComparison.OrdinalIgnoreCase);
    if (address is null || !IPAddress.IsLoopback(address) || !localHost || !validOrigin)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }

    await next(context);
});

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Error", createScopeForErrors: true);

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(ScaleDashboardDemo.Client.Pages.NotFound).Assembly);

app.Run();
