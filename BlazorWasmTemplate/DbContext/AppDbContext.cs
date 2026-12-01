using BlazorWasmTemplate.Models.Auth;
using BlazorWasmTemplate.Models.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BlazorWasmTemplate.DbContext;

public class AppDbContext : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<DataSeedState> DataSeedStates => Set<DataSeedState>();
    
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    { }
    
}