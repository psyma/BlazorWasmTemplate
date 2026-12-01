using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace BlazorWasmTemplate.Client.Provider;

public class JwtAuthStateProvider : AuthenticationStateProvider
{
    private string? _token;
    private ClaimsPrincipal? _user;

    private static readonly ClaimsPrincipal Anonymous = new(new ClaimsIdentity());

    public string? GetToken() => _token;

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        return Task.FromResult(new AuthenticationState(_user ?? Anonymous));
    }

    public void NotifyUserAuthentication(string token)
    {
        var handler = new JwtSecurityTokenHandler();
        if (!handler.CanReadToken(token))
        {
            NotifyUserLogout();
            return;
        }

        var jwt = handler.ReadJwtToken(token);
        var identity = new ClaimsIdentity(jwt.Claims, authenticationType: "jwt", nameType: JwtRegisteredClaimNames.Email, roleType: ClaimTypes.Role);

        _token = token;
        _user = new ClaimsPrincipal(identity);
        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(_user)));
    }

    public void NotifyUserLogout()
    {
        _user = null;
        _token = null;

        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(Anonymous)));
    }

    public bool IsExpired()
    {
        if (string.IsNullOrWhiteSpace(_token)) return true;

        try
        {
            var handler = new JwtSecurityTokenHandler();
            if (!handler.CanReadToken(_token)) return true;

            var jwt = handler.ReadJwtToken(_token);
            return jwt.ValidTo <= DateTime.UtcNow;
        }
        catch (Exception)
        {
            return true;
        }
    }
}