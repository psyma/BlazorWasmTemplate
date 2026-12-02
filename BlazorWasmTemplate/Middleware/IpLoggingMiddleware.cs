namespace BlazorWasmTemplate.Middleware;

public class IpLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<IpLoggingMiddleware> _logger;

    public IpLoggingMiddleware(RequestDelegate next, ILogger<IpLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var clientIp = GetClientIp(context);

        using (_logger.BeginScope(new Dictionary<string, object> { ["ClientIp"] = clientIp }))
        {
            await _next(context);
        }
    }

    private static string GetClientIp(HttpContext context)
    {
        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}