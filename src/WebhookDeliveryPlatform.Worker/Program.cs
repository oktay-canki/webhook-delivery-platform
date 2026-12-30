using Serilog;
using WebhookDeliveryPlatform.Core;
using WebhookDeliveryPlatform.Core.Infrastructure.Messaging;
using WebhookDeliveryPlatform.Worker.Extensions;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting {Application}", "WebhookDeliveryPlatform.Worker");

    var builder = Host.CreateApplicationBuilder(args);

    builder.Services.AddSerilog((services, loggerConfiguration) =>
    {
        loggerConfiguration
            .ReadFrom.Configuration(builder.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Application", builder.Environment.ApplicationName)
            .Enrich.WithProperty("Environment", builder.Environment.EnvironmentName);
    });

    builder.Services.AddCore(builder.Configuration);
    builder.Services.AddRabbitMq();
    builder.Services.AddWorkerServices();

    builder.Services.Configure<HostOptions>(options =>
    {
        options.ShutdownTimeout = TimeSpan.FromSeconds(30);
    });

    var host = builder.Build();

    await host.RunAsync();
}
catch (Exception exception)
{
    Log.Fatal(exception, "Application terminated unexpectedly");
}
finally
{
    Log.Information("Application stopped");
    await Log.CloseAndFlushAsync();
}
