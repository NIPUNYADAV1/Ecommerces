using Ecommerce.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Api.Data;

public sealed class StoreDbContext(DbContextOptions<StoreDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<StoreOrder> Orders => Set<StoreOrder>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>().HasIndex(user => user.Email).IsUnique();
        modelBuilder.Entity<Product>().Property(product => product.Price).HasPrecision(10, 2);
        modelBuilder.Entity<Product>().HasIndex(product => product.SellerId);
        modelBuilder.Entity<Product>()
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(product => product.SellerId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<StoreOrder>().Property(order => order.Total).HasPrecision(10, 2);
        modelBuilder.Entity<CartItem>().HasIndex(item => new { item.UserId, item.ProductId }).IsUnique();
        modelBuilder.Entity<CartItem>().HasOne(item => item.Product).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<OrderItem>().Property(item => item.UnitPrice).HasPrecision(10, 2);
        modelBuilder.Entity<OrderItem>().Property(item => item.Status).HasMaxLength(32);
        modelBuilder.Entity<OrderItem>().HasOne(item => item.Product).WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<StoreOrder>().HasIndex(order => order.TrackingNumber).IsUnique();
    }
}
