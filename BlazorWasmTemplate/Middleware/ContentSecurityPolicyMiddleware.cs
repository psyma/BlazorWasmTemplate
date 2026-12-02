using System.Security.Cryptography;

namespace BlazorWasmTemplate.Middleware;

public sealed class ContentSecurityPolicyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IWebHostEnvironment _environment;

    public ContentSecurityPolicyMiddleware(RequestDelegate next, IWebHostEnvironment environment)
    {
        _next = next;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
        context.Items["nonce"] = nonce;
        
        var directives = new List<string>
        {
            "default-src 'self'",
            $"script-src 'self' 'wasm-unsafe-eval' 'nonce-{nonce}'",
            "script-src-attr 'none'",
            "style-src 'self' 'unsafe-inline'",
            "img-src 'self' data: blob: https://i.ytimg.com",
            "font-src 'self' data:",
            "connect-src 'self' blob:",
            "worker-src 'self' blob:",
            "media-src 'self' blob:",
            "manifest-src 'self'",
            "frame-src 'self'",
            "frame-ancestors 'self'",
            "form-action 'self'",
            "base-uri 'self'",
            "object-src 'none'"
        };
        
        if (!_environment.IsDevelopment()) directives.Add("upgrade-insecure-requests");
        var csp = string.Join("; ", directives);
        
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;

            headers["Content-Security-Policy"] = csp;
            headers["Cache-Control"] = "public, max-age=31536000, immutable";
            
            /* You can modify the Cache-Control here if you want your endpoint to be cached */
            var path = context.Request.Path;
            if (path.StartsWithSegments("/api") && !(context.Response.StatusCode is 200 or 206 or 304 && headers.ContainsKey("Cache-Control")))
            {
                headers["Cache-Control"] = "no-store";
            }

            headers["X-Frame-Options"] = "SAMEORIGIN";
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-XSS-Protection"] = "0";
            headers["X-Permitted-Cross-Domain-Policies"] = "none";
            headers["X-DNS-Prefetch-Control"] = "off";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = string.Join(", ",
                "camera=()",
                "microphone=()",
                "geolocation=()",
                "accelerometer=()",
                "gyroscope=()",
                "magnetometer=()",
                "payment=()",
                "usb=()",
                "serial=()",
                "hid=()",
                "bluetooth=()",
                "midi=()",
                "display-capture=()",
                "publickey-credentials-create=(self)",
                "publickey-credentials-get=(self)",
                "fullscreen=(self)"
            );
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
            headers["Cross-Origin-Resource-Policy"] = "same-origin";
            headers["Cross-Origin-Embedder-Policy"] = "require-corp";
            
            headers.Remove("Server");
            headers.Remove("X-Powered-By");
            headers.Remove("X-AspNet-Version");
            headers.Remove("X-AspNetMvc-Version");

            return Task.CompletedTask;
        });

        
        await _next(context);
    }
}