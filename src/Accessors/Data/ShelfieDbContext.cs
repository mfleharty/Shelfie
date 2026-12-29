using Microsoft.EntityFrameworkCore;

namespace Shelfie.Accessors.Data;

internal sealed class ShelfieDbContext(DbContextOptions<ShelfieDbContext> options) : DbContext(options)
{
    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<ToolEntity> Tools => Set<ToolEntity>();
    public DbSet<AvailabilityWindowEntity> AvailabilityWindows => Set<AvailabilityWindowEntity>();
    public DbSet<ReservationEntity> Reservations => Set<ReservationEntity>();
    public DbSet<ToolPhotoEntity> ToolPhotos => Set<ToolPhotoEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserEntity>().HasKey(x => x.Id);
        modelBuilder.Entity<ToolEntity>().HasKey(x => x.Id);
        modelBuilder.Entity<ToolEntity>().HasIndex(x => x.OwnerId);
        modelBuilder.Entity<AvailabilityWindowEntity>().HasKey(x => x.Id);
        modelBuilder.Entity<AvailabilityWindowEntity>().HasIndex(x => x.ToolId);
        modelBuilder.Entity<ReservationEntity>().HasKey(x => x.Id);
        modelBuilder.Entity<ReservationEntity>().HasIndex(x => x.ToolId);
        modelBuilder.Entity<ReservationEntity>().HasIndex(x => x.BorrowerId);
        modelBuilder.Entity<ToolPhotoEntity>().HasKey(x => x.Id);
        modelBuilder.Entity<ToolPhotoEntity>().HasIndex(x => x.ToolId);
    }
}
