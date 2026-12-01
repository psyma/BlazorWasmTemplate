namespace BlazorWasmTemplate.Client.Requests.Auth;

public class RegisterRequest
{
    public required string Email { get; set; }
    public required string Password { get; set; }
}