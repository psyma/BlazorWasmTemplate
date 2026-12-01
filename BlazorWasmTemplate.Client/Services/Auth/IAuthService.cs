namespace BlazorWasmTemplate.Client.Services.Auth;

public interface IAuthService
{
    Task<bool> Login(string email,  string password);
    Task<(bool, string)> Register(string email, string password);
    Task<bool> Refresh();
    Task Logout();
    Task InitializeAsync();
    Task<bool> ForgotPassword(string email, CancellationToken cancellationToken = default);
    Task<(bool success, string message)> ResetPassword(string email, string code, string password, CancellationToken cancellationToken = default);
    string BuildExternalLoginUrl(string provider);
}