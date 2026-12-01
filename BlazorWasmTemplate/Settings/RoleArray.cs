using Microsoft.AspNetCore.Identity;

namespace BlazorWasmTemplate.Settings;

public class RoleArray
{
    public List<IdentityRole<Guid>> Roles { get; set; } = new();
}