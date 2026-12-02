using System.IO.Compression;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Blazored.LocalStorage;
using BlazorWasmTemplate;
using MudBlazor.Services;
using BlazorWasmTemplate.Components;
using BlazorWasmTemplate.DbContext;
using BlazorWasmTemplate.Email;
using BlazorWasmTemplate.Logging;
using BlazorWasmTemplate.Middleware;
using BlazorWasmTemplate.Models.Auth;
using BlazorWasmTemplate.Services.JwtToken;
using BlazorWasmTemplate.Settings;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.CookiePolicy;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;

InitLogger.Init();
#if UsePostgreSQL
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
#endif
var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();

// Add MudBlazor services
builder.Services.AddMudServices();

builder.Services.AddControllers();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents()
    .AddAuthenticationStateSerialization();

builder.Services.AddCascadingAuthenticationState();

builder.Services.AddAuthorization();
builder.Services.AddPooledDbContextFactory<AppDbContext>(options =>
{
#if UseSqlServer
    var connectionString = builder.Configuration.GetConnectionString("MSSQLConnection");
    options.UseSqlServer(connectionString);
#elif UsePostgreSQL
    var connectionString = builder.Configuration.GetConnectionString("PostgresConnection");
    options.UseNpgsql(connectionString);
#elif UseMySQL
    var connectionString = builder.Configuration.GetConnectionString("MySQLConnection");
    options.UseMySql(connectionString,ServerVersion.AutoDetect(connectionString));
#elif UseSQLite
    var connectionString = builder.Configuration.GetConnectionString("SQLiteConnection");
    options.UseSqlite(connectionString);
#endif
}, poolSize: 2);
builder.Services.AddScoped(p => p.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext());
builder.Services.AddDatabaseDeveloperPageExceptionFilter();
builder.Services.AddIdentityCore<AppUser>(options =>
    {   
        options.User.RequireUniqueEmail = true;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.SignIn.RequireConfirmedAccount = true;
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
        options.Tokens.ProviderMap.Add("CustomEmail", new TokenProviderDescriptor(typeof(CustomEmailTokenProvider<AppUser>)));
        options.Tokens.EmailConfirmationTokenProvider = "CustomEmail";
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

var authenticationBuilder = builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultSignInScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
});

var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>() ?? throw new InvalidOperationException("Jwt settings not found.");
authenticationBuilder.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings.Issuer,
        ValidAudience = jwtSettings.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtSettings.Secret)),
        ClockSkew = TimeSpan.Zero
    };
});

#if IncludeGoogleAuth
var googleSettings = builder.Configuration.GetSection("GoogleSettings").Get<GoogleSettings>() ?? throw new InvalidOperationException("Google settings not found.");
authenticationBuilder.AddCookie(IdentityConstants.ExternalScheme, options =>
{
    options.Cookie.Name = "BlazorWasmTemplate";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
    options.SlidingExpiration = false;
    options.Cookie.SameSite = SameSiteMode.None;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.HttpOnly = true;
});

authenticationBuilder.AddGoogle(options =>
{
    options.ClientId = googleSettings.Id;
    options.ClientSecret = googleSettings.Secret;
    options.CallbackPath = googleSettings.CallbackPath;

    options.Scope.Add("profile");
    options.Scope.Add("email");

    options.ClaimActions.MapJsonKey("picture", "picture", "url");
    options.SignInScheme = IdentityConstants.ExternalScheme;

    options.Events.OnRedirectToAuthorizationEndpoint = context =>
    {
        context.Response.Redirect(
            context.RedirectUri + "&prompt=select_account");

        return Task.CompletedTask;
    };

    options.CorrelationCookie.SameSite = SameSiteMode.None;
    options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
    options.CorrelationCookie.HttpOnly = true;
});
#endif

builder.Services.AddTransient<CustomEmailTokenProvider<AppUser>>();
builder.Services.AddSingleton<ICustomEmailSender<AppUser>, CustomEmailSender>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddSingleton<IEmailSender<AppUser>, IdentityNoOpEmailSender>();

// Settings
builder.Services.Configure<AdminCredential>(builder.Configuration.GetSection("AdminCredential")); 
builder.Services.Configure<RoleArray>(x => builder.Configuration.GetSection("RoleArray").Bind(x.Roles));
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings")); 
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));

// Client
builder.Services.AddLocalization();
builder.Services.AddBlazoredLocalStorage();

// Important if you are behind reverse proxy (nginx)
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownProxies.Add(IPAddress.Loopback);
    options.KnownProxies.Add(IPAddress.IPv6Loopback);
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, cancellationToken) =>
    {
        var path = context.HttpContext.Request.Path;

        var message = path.StartsWithSegments("/api/auth/login")
            ? "Too many login attempts. Please try again later."
            : path.StartsWithSegments("/api/auth/register")
                ? "Too many registration attempts. Please try again later."
                : "Too many requests. Please try again later.";

        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsync(message, cancellationToken);
    };

    options.AddPolicy("ApiLimit", httpContext =>
    {
        var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var partitionKey = !string.IsNullOrWhiteSpace(userId) ? $"user:{userId}" : $"ip:{httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";
        return RateLimitPartition.GetSlidingWindowLimiter(
            partitionKey,
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1),
                SegmentsPerWindow = 6,
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.AddPolicy("RegisterIpLimit", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetSlidingWindowLimiter(ip,
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(10),
                SegmentsPerWindow = 5,
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.AddPolicy("LoginIpLimit", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetSlidingWindowLimiter(ip,
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(5),
                SegmentsPerWindow = 5,
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });


    options.AddPolicy("RefreshIpLimit", context =>
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetSlidingWindowLimiter($"refresh:{ip}",
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                SegmentsPerWindow = 6,
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.AddPolicy("PasswordRecoveryIpLimit", context =>
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetSlidingWindowLimiter(
            $"password:{ip}",
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(10),
                SegmentsPerWindow = 5,
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.AddPolicy("OAuthIpLimit", context =>
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetSlidingWindowLimiter(
            $"oauth:{ip}",
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(5),
                SegmentsPerWindow = 5,
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat([
        "text/plain",
        "application/json"
    ]);
});

builder.Services.Configure<BrotliCompressionProviderOptions>(options => { options.Level = CompressionLevel.Optimal; });
builder.Services.Configure<GzipCompressionProviderOptions>(options => { options.Level = CompressionLevel.Optimal; });
builder.Services.Configure<CookiePolicyOptions>(options =>
{
    options.Secure = CookieSecurePolicy.Always;
    options.HttpOnly = HttpOnlyPolicy.Always;
    options.MinimumSameSitePolicy = SameSiteMode.Lax;
});

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();
}

var app = builder.Build();
await DbSeeder.SeedAsync(app.Services);

app.UseForwardedHeaders(); // Important if your behind reverse proxy (nginx)

string[] cultures = ["en-US", "zh-Hant"]; // Add localization here
var localizationOptions = new RequestLocalizationOptions()
    .SetDefaultCulture(cultures[0])
    .AddSupportedCultures(cultures)
    .AddSupportedUICultures(cultures);

app.UseRequestLocalization(localizationOptions); 

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
    app.UseMigrationsEndPoint();
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseResponseCompression(); 
app.UseWhen(context => !context.Request.Path.StartsWithSegments("/api"), branch => { branch.UseStatusCodePagesWithReExecute("/not-found"); });
app.UseMiddleware<IpLoggingMiddleware>();
app.UseMiddleware<ContentSecurityPolicyMiddleware>();
app.UseStaticFiles();
app.UseHttpsRedirection();
app.UseCookiePolicy();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapControllers().RequireRateLimiting("ApiLimit");
app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(BlazorWasmTemplate.Client._Imports).Assembly);

app.Run();
