using Serilog;
using Serilog.Events;

namespace BlazorWasmTemplate.Logging;

public class InitLogger
{
    public static void Init()
    {
        const string appName = "BlazorWasmTemplate";
        var logDir = LogPathProvider.GetTodayLogDirectory();
        
        Directory.CreateDirectory(logDir);
        
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Application", appName)
            .WriteTo.Console()
            .WriteTo.File(
                path: Path.Combine(logDir, $"{appName}.log"),
                restrictedToMinimumLevel: LogEventLevel.Information,
                fileSizeLimitBytes: 50 * 1024 * 1024,
                rollOnFileSizeLimit: true,
                retainedFileCountLimit: null,
                shared: true,
                outputTemplate:
                "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] " +
                "[{ClientIp}] " +
                "{Message:lj}{NewLine}{Exception}"
            )
            .WriteTo.File(
                path: Path.Combine(logDir, $"{appName}-error.log"),
                restrictedToMinimumLevel: LogEventLevel.Error,
                fileSizeLimitBytes: 50 * 1024 * 1024,
                rollOnFileSizeLimit: true,
                retainedFileCountLimit: null,
                shared: true,
                outputTemplate:
                "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] " +
                "[{ClientIp}] " +
                "{Message:lj}{NewLine}{Exception}"
            )
            .CreateLogger(); 
    } 
}