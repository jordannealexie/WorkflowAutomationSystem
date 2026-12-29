using Serilog;

namespace WorkflowAutomationSystem.Infrastructure;

public static class SerilogConfiguration
{
    public static void Configure(IConfiguration configuration, IHostEnvironment environment)
    {
        var logFolder = Path.Combine(environment.ContentRootPath, "Logs");
        Directory.CreateDirectory(logFolder);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.Hosting.Lifetime", Serilog.Events.LogEventLevel.Information)
            .Enrich.FromLogContext()
            .WriteTo.Console()
            .WriteTo.File(
                Path.Combine(logFolder, "flowforge-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30)
            .CreateLogger();
    }
}