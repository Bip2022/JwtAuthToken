using JwtAuthToken.Models.ViewModels;
using Microsoft.EntityFrameworkCore;



namespace JwtAuthToken.Data
{
  public class AppDbContext : DbContext
  {
    public AppDbContext(DbContextOptions<AppDbContext> options)
    : base(options)
    {

    }
    public DbSet<User> Users { get; set; }

    public DbSet<OtpVerification> OtpVerifications { get; set; }


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
      base.OnModelCreating(modelBuilder);

      modelBuilder.Entity<User>()
          .Property(u => u.Role)
          .HasConversion<string>();
    }

    internal async Task SaveChangesAsync(string email, string v1, string v2)
    {
      throw new NotImplementedException();
    }
  }
}



