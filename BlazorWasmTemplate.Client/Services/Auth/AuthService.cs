using System.Net.Http.Json;
using System.Text.Json;
using BlazorWasmTemplate.Client.Provider;
using BlazorWasmTemplate.Client.Response.Auth;

namespace BlazorWasmTemplate.Client.Services.Auth;

public class AuthService : IAuthService
{
    private readonly HttpClient _httpClient;
    private readonly JwtAuthStateProvider _authStateProvider;
    private bool IsInitialized { get; set; }
    
    public AuthService(HttpClient httpClient, JwtAuthStateProvider authStateProvider)
    {
        _httpClient = httpClient;
        _authStateProvider = authStateProvider;
    }
    
    public async Task<bool> Login(string email, string password)
    {
        var payload = new
        {
            Email = email,
            Password = password
        };
        var response = await _httpClient.PostAsJsonAsync("/api/auth/login", payload);
        if (!response.IsSuccessStatusCode) return false;

        var contentStream = await response.Content.ReadAsStreamAsync();
        var authResponse = await JsonSerializer.DeserializeAsync<AuthResponse>(contentStream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (authResponse == null) return false; 

        _authStateProvider.NotifyUserAuthentication(authResponse.AccessToken);
        IsInitialized = true;
        return true;
    }

    public async Task<(bool, string)> Register(string email, string password)
    {
        var payload = new
        {
            Email = email,
            Password = password
        };
        
        var response = await _httpClient.PostAsJsonAsync("/api/auth/register", payload);
        var message = await response.Content.ReadAsStringAsync();

        return (response.IsSuccessStatusCode, message);
    }

    public async Task<bool> Refresh()
    {
        var response = await _httpClient.PostAsJsonAsync("/api/auth/refresh", new { });
        if (!response.IsSuccessStatusCode) return false;

        var authResponse = await response.Content.ReadFromJsonAsync<AuthResponse>(new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (authResponse == null) return false;
        
        _authStateProvider.NotifyUserAuthentication(authResponse.AccessToken);
        return true;
    }
    
    public async Task<bool> ForgotPassword(string email, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            Email = email, 
        };
        
        var response = await _httpClient.PostAsJsonAsync("/api/auth/forgot-password", payload, cancellationToken: cancellationToken);
        return response.IsSuccessStatusCode;
    }

    public async Task<(bool success, string message)> ResetPassword(string email, string code, string password, CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            Email = email, 
            ResetCode = code,
            NewPassword = password
        };
        
        var response = await _httpClient.PostAsJsonAsync("/api/auth/reset-password", payload, cancellationToken: cancellationToken);
        return(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(cancellationToken));
    }

    public async Task<int> GetCustomerCount()
    {
        var response = await _httpClient.GetAsync("/api/auth/customers/count");
        if (!response.IsSuccessStatusCode) return 0;

        return await response.Content.ReadFromJsonAsync<int>();
    }

    public string BuildExternalLoginUrl(string provider)
    {
         var baseUrl = _httpClient.BaseAddress;
         var returnUrl = Uri.EscapeDataString($"{baseUrl}external/auth");
         var loginUrl = $"{baseUrl}api/auth/external/login?provider={provider}&returnUrl={returnUrl}";
         return loginUrl;
    }

    public async Task Logout()
    {
        await _httpClient.PostAsync("/api/auth/logout", null);
        
        _authStateProvider.NotifyUserLogout();
        IsInitialized = true;
    }
    
    public async Task InitializeAsync()
    {
        if (IsInitialized) return;

        var success = await Refresh();

        if (!success) _authStateProvider.NotifyUserLogout();

        IsInitialized = true;
    }
}