using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Taller1.src.models;

namespace Taller1.src.data
{
    public class ApiDbContext : DbContext
    {
        public ApiDbContext(DbContextOptions<ApiDbContext> opts) : base(opts) { }
        public DbSet<User> Users => Set<User>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>().HasQueryFilter(u => !u.IsDeleted);
        }
    }
    public static class UserSeeder
    {
        public static async Task SeedAsync(ApiDbContext context)
        {
            await context.Database.MigrateAsync();

            if (!context.Users.Any())
            {
                var admin = new User
                {
                    Id = Guid.NewGuid(),
                    Name = "Admin",
                    Email = "admin@huevo.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };

                context.Users.Add(admin);

                var testUsers = new List<User>
                {
                    new User
                    {
                        Id = Guid.NewGuid(),
                        Name = "Alice",
                        Email = "alice@huevo.com",
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Alice@123"),
                        CreatedAt = DateTime.UtcNow
                    },
                    new User
                    {
                        Id = Guid.NewGuid(),
                        Name = "Bob",
                        Email = "bob@huevo.com",
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Bob@123"),
                        CreatedAt = DateTime.UtcNow
                    }
                };

                context.Users.AddRange(testUsers);

                await context.SaveChangesAsync();
            }
        }
    }
}