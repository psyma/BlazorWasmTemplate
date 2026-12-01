namespace BlazorWasmTemplate.Settings;

public class AdminCredential
{
    public required Guid Id { get; set; }
    public required Guid RoleId { get; set; } 
    public required string Email { get; set; }
    public required string Password { get; set; }
}