using Microsoft.EntityFrameworkCore;

namespace Lab2_Part3
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
        public DbSet<User> Users => Set<User>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            var user = builder.Entity<User>();
            user.ToTable("User");
            user.Property(u => u.Login).IsRequired().HasMaxLength(100);
            user.Property(u => u.PassHash).IsRequired().HasMaxLength(64);
            user.HasIndex(u => u.Login).IsUnique();
        }
    }
}
