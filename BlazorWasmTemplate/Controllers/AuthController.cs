using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using BlazorWasmTemplate.Client.Response.Auth;
using BlazorWasmTemplate.DbContext;
using BlazorWasmTemplate.Email;
using BlazorWasmTemplate.Models.Auth;
using BlazorWasmTemplate.Services.JwtToken;
using BlazorWasmTemplate.Settings;
#if IncludeGoogleAuth
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
#endif
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using LoginRequest = BlazorWasmTemplate.Client.Requests.Auth.LoginRequest;
using RegisterRequest = BlazorWasmTemplate.Client.Requests.Auth.RegisterRequest;

namespace BlazorWasmTemplate.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : Controller
{
    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;
    private readonly ILogger<AuthController> _logger;
    private readonly IJwtTokenService _jwtTokenService; 
    private readonly ICustomEmailSender<AppUser> _emailSender;
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly JwtSettings _jwtSettings;

    public AuthController(
        IDbContextFactory<AppDbContext> dbContextFactory, 
        ILogger<AuthController> logger,
        IJwtTokenService tokenService,  
        ICustomEmailSender<AppUser> emailSender,
        UserManager<AppUser> userManager, 
        SignInManager<AppUser> signInManager, 
        RoleManager<IdentityRole<Guid>> roleManager,
        IOptions<JwtSettings> jwtSettings)
    {
        _dbContextFactory = dbContextFactory;
        _logger = logger;
        _jwtTokenService = tokenService; 
        _emailSender =  emailSender;
        _userManager = userManager;
        _signInManager = signInManager;
        _roleManager = roleManager;
        _jwtSettings = jwtSettings.Value;
    }
    
    [EnableRateLimiting("LoginIpLimit")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest requests, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var user = await dbContext.Users.FirstOrDefaultAsync(x => x.Email == requests.Email, cancellationToken);
        if (user == null) return Unauthorized();
        
        var signInResult = await _signInManager.CheckPasswordSignInAsync(user, requests.Password, lockoutOnFailure: false);
        if (!signInResult.Succeeded)
        {
            _logger.LogError("HTTP POST /api/auth/login User {UserEmail} failed to logged in", user.Email);
            return Unauthorized();
        }
    
        var now = DateTimeOffset.UtcNow;
        var roles = await _userManager.GetRolesAsync(user);
        var accessToken = _jwtTokenService.CreateAccessToken(user.Id, user.Email ?? "", roles);
        var refreshToken = _jwtTokenService.CreateRefreshToken(); 
        var refreshTokenExpiry = now.AddDays(_jwtSettings.RefreshTokenLifetimeInDays);
        
        await CreateRefreshTokenAsync(dbContext, user.Id, refreshToken, refreshTokenExpiry, cancellationToken);
        SetRefreshTokenCookie(refreshToken, refreshTokenExpiry);
        
        _logger.LogInformation("HTTP POST /api/auth/login User {UserEmail} logged in", user.Email);
        
        return Ok(new AuthResponse
        {
            AccessToken = accessToken,
            AccessTokenExpiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenLifetimeInMinutes)
        });
    }
    
    [EnableRateLimiting("RegisterIpLimit")]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var user = new AppUser
        {
            Email = request.Email,
            UserName = request.Email,
            EmailConfirmed = false
        };
        
        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded) return BadRequest(result.Errors);
        
        var roleResult = await _userManager.AddToRoleAsync(user, "User");
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return BadRequest(roleResult.Errors);
        } 
        
        var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
 
        var callbackUrl = Url.Action(
            action: "ConfirmEmail",
            controller: "auth",
            values: new { userId = user.Id, code = code, returnUrl = "/Login" },
            protocol: Request.Scheme 
        ); 
        
        var isSend = await _emailSender.SendConfirmationLinkAsync(user, user.Email ?? "", HtmlEncoder.Default.Encode(callbackUrl!));
        if (isSend)
        {
            _logger.LogInformation("POST /api/auth/register User {UserEmail} has been registered", user.Email);
            return Ok(true);
        }
            
        await _userManager.DeleteAsync(user);
        return BadRequest("Failed to send confirmation email");
    }
    
    [EnableRateLimiting("RefreshIpLimit")]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        Request.Cookies.TryGetValue(_jwtSettings.RefreshCookieName, out var refreshToken);
        if (string.IsNullOrWhiteSpace(refreshToken)) return Unauthorized();

        var tokenHash = HashRefreshToken(refreshToken);

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var storedToken = await dbContext.RefreshTokens
            .Include(x => x.AppUser)
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);

        if (storedToken == null) return Unauthorized();
        if (storedToken.RevokedAt.HasValue || storedToken.ExpiresAt <= DateTimeOffset.UtcNow) return Unauthorized();

        var user = storedToken.AppUser;
        if (user == null) return Unauthorized();

        var now = DateTimeOffset.UtcNow;
        var roles = await _userManager.GetRolesAsync(user);
        var newAccessToken = _jwtTokenService.CreateAccessToken(user.Id, user.Email ?? string.Empty, roles);

        var newRefreshToken = _jwtTokenService.CreateRefreshToken();
        var newRefreshTokenExpiry = now.AddDays(_jwtSettings.RefreshTokenLifetimeInDays);

        var replacementToken = new RefreshToken
        {
            AppUserId = user.Id,
            TokenHash = HashRefreshToken(newRefreshToken),
            ExpiresAt = newRefreshTokenExpiry,
            CreatedAt = now
        };

        dbContext.RefreshTokens.Add(replacementToken);

        storedToken.RevokedAt = now;
        storedToken.ReplacedByTokenId = replacementToken.Id;

        await dbContext.SaveChangesAsync(cancellationToken);

        SetRefreshTokenCookie(newRefreshToken, newRefreshTokenExpiry);

        return Ok(new AuthResponse
        {
            AccessToken = newAccessToken,
            AccessTokenExpiresAt = now.AddMinutes(_jwtSettings.AccessTokenLifetimeInMinutes)
        });
    }
    
    [EnableRateLimiting("ApiLimit")]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        Request.Cookies.TryGetValue(_jwtSettings.RefreshCookieName, out var refreshToken);
        if (string.IsNullOrWhiteSpace(refreshToken)) return Unauthorized();

        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var tokenHash = HashRefreshToken(refreshToken);
        var storedToken = await dbContext.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);

        if (storedToken is not null && storedToken.RevokedAt is null)
        {
            storedToken.RevokedAt = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        DeleteRefreshTokenCookie();
        return NoContent();
    }
    
    [EnableRateLimiting("OAuthIpLimit")]
    [HttpGet("confirm-email/{userId}/{code}")]
    public async Task<IActionResult> ConfirmEmail(string userId, string code, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return NotFound();
        
        var dCode = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code)); 
        var result = await _userManager.ConfirmEmailAsync(user, dCode);
        
        if (!result.Succeeded) return BadRequest(result.Errors);
       
        return Redirect("/Login?message=Email has been confirmed");
    }
    
#if IncludeGoogleAuth
    [EnableRateLimiting("OAuthIpLimit")]
    [HttpGet("external/callback")]
    public async Task<IActionResult> ExternalLoginCallback([FromQuery] string returnUrl, CancellationToken cancellationToken)
    {
        var authResult = await HttpContext.AuthenticateAsync(IdentityConstants.ExternalScheme);
        if (!authResult.Succeeded || authResult.Principal is null) return Unauthorized("External authentication failed.");
        
        var principal = authResult.Principal;
        var email = principal.FindFirstValue(ClaimTypes.Email);
        var pictureUrl = principal.FindFirstValue("picture");
        var displayName = principal.FindFirstValue(ClaimTypes.Name);
        if (string.IsNullOrEmpty(email)) return BadRequest("Email not found.");
        
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new AppUser
            {
                Email = email,
                UserName = email,
                EmailConfirmed = true,
                DisplayName = displayName,
                PictureUrl = pictureUrl
            };
            
            var password = Utils.GenerateRandomPassword(8);
            var result = await _userManager.CreateAsync(user, password);
            if (!result.Succeeded) return BadRequest(result.Errors);         
            
            var roleResult = await _userManager.AddToRoleAsync(user, "User");
            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                return BadRequest(roleResult.Errors);
            }

            await _emailSender.SendDefaultPasswordAsync(user, email, password, "Default password");
        }
        
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var refreshToken = _jwtTokenService.CreateRefreshToken();
        var refreshTokenExpiry = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenLifetimeInDays);
        
        await CreateRefreshTokenAsync(dbContext, user.Id, refreshToken, refreshTokenExpiry, cancellationToken);
        SetRefreshTokenCookie(refreshToken, refreshTokenExpiry);
        
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
         
        return Redirect(returnUrl);
    }
    
    [EnableRateLimiting("OAuthLoginIpLimit")]
    [HttpGet("external/login")]
    public IActionResult ExternalLogin([FromQuery] string provider = GoogleDefaults.AuthenticationScheme, [FromQuery] string? returnUrl = null, [FromQuery] string? platform = null)
    {
        var redirectUrl = Url.Action(nameof(ExternalLoginCallback), "Auth", new { returnUrl, platform }, Request.Scheme)!;
        var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
        return Challenge(properties, provider);
    }
#endif
    
    [EnableRateLimiting("PasswordRecoveryIpLimit")]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null || !(await _userManager.IsEmailConfirmedAsync(user))) return BadRequest();

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var clientResetPage = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/ResetPassword";
        var callbackUrl = QueryHelpers.AddQueryString(
            clientResetPage,
            new Dictionary<string, string?>
            {
                ["email"] = request.Email,
                ["code"] = code
            }); 
        
        var result = await _emailSender.SendPasswordResetLink(request.Email, user.DisplayName ?? "User", string.Empty, callbackUrl);
        if (!result) return BadRequest();

        return Ok();
    }
    
    [EnableRateLimiting("PasswordRecoveryIpLimit")]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null || !(await _userManager.IsEmailConfirmedAsync(user))) return BadRequest();
         
        var tokenBytes = WebEncoders.Base64UrlDecode(request.ResetCode);
        var code = Encoding.UTF8.GetString(tokenBytes);
        
        var result = await _userManager.ResetPasswordAsync(user, code, request.NewPassword);
        if (!result.Succeeded) return BadRequest(result.Errors);
        
        return Ok();
    }
    
    private static async Task CreateRefreshTokenAsync(AppDbContext dbContext, Guid userId, string refreshToken, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        var token = new RefreshToken
        {
            AppUserId = userId,
            TokenHash = HashRefreshToken(refreshToken),
            ExpiresAt = expiresAt
        };

        dbContext.RefreshTokens.Add(token);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
    
    private static string HashRefreshToken(string refreshToken)
    {
        return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
    }
    
    private void SetRefreshTokenCookie(string refreshToken, DateTimeOffset expiresAt)
    {
        Response.Cookies.Append(_jwtSettings.RefreshCookieName, refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Expires = expiresAt
        });
    }
    
    private void DeleteRefreshTokenCookie()
    {
        Response.Cookies.Delete(_jwtSettings.RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Path = "/"
        });
    }
}