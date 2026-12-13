using HotelChain.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelChain.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Hotel> Hotels => Set<Hotel>();
    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Username).HasMaxLength(50).IsRequired();
            entity.Property(u => u.Email).HasMaxLength(150).IsRequired();
            entity.Property(u => u.PasswordHash).HasMaxLength(255).IsRequired();
            entity.Property(u => u.FullName).HasMaxLength(100).IsRequired();
            entity.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(u => u.Username).IsUnique();
            entity.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Hotel>(entity =>
        {
            entity.HasKey(h => h.Id);
            entity.Property(h => h.Name).HasMaxLength(120).IsRequired();
            entity.Property(h => h.City).HasMaxLength(80).IsRequired();
            entity.Property(h => h.Address).HasMaxLength(200).IsRequired();
            entity.Property(h => h.Phone).HasMaxLength(30).IsRequired();
            entity.HasQueryFilter(h => !h.IsDeleted);
        });

        modelBuilder.Entity<RoomType>(entity =>
        {
            entity.HasKey(rt => rt.Id);
            entity.Property(rt => rt.Name).HasMaxLength(60).IsRequired();
            entity.Property(rt => rt.Description).HasMaxLength(500);
            entity.Property(rt => rt.BasePricePerNight).HasPrecision(10, 2);
        });

        modelBuilder.Entity<Room>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.RoomNumber).HasMaxLength(20).IsRequired();
            entity.HasIndex(r => new { r.HotelId, r.RoomNumber }).IsUnique();
            entity.HasQueryFilter(r => !r.IsDeleted);

            entity.HasOne(r => r.Hotel)
                  .WithMany(h => h.Rooms)
                  .HasForeignKey(r => r.HotelId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.RoomType)
                  .WithMany(rt => rt.Rooms)
                  .HasForeignKey(r => r.RoomTypeId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Reservation>(entity =>
        {
            entity.HasKey(res => res.Id);
            entity.Property(res => res.TotalPrice).HasPrecision(10, 2);
            entity.Property(res => res.Status).HasConversion<string>().HasMaxLength(20);

            entity.HasOne(res => res.User)
                  .WithMany(u => u.Reservations)
                  .HasForeignKey(res => res.UserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(res => res.Room)
                  .WithMany(r => r.Reservations)
                  .HasForeignKey(res => res.RoomId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
