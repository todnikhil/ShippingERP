using Microsoft.EntityFrameworkCore;
using ShippingERP.Domain;

namespace ShippingERP.Infrastructure;

public sealed class ShipmentDbContext(DbContextOptions<ShipmentDbContext> options) : DbContext(options)
{
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentStatusHistory> ShipmentStatusHistory => Set<ShipmentStatusHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var shipment = modelBuilder.Entity<Shipment>();
        shipment.ToTable("Shipments");
        shipment.HasKey(x => x.Id);
        shipment.HasIndex(x => x.ShipmentNumber).IsUnique();
        shipment.HasIndex(x => new { x.Status, x.ExpectedArrivalDate });
        shipment.HasIndex(x => new { x.CustomerName, x.Origin, x.Destination });
        shipment.Property(x => x.ShipmentNumber).HasMaxLength(30).IsRequired();
        shipment.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
        shipment.Property(x => x.Origin).HasMaxLength(200).IsRequired();
        shipment.Property(x => x.Destination).HasMaxLength(200).IsRequired();
        shipment.Property(x => x.EstimatedRevenue).HasPrecision(18, 2);
        shipment.Property(x => x.EstimatedCost).HasPrecision(18, 2);
        shipment.Property(x => x.RowVersion).IsConcurrencyToken();

        var history = modelBuilder.Entity<ShipmentStatusHistory>();
        history.ToTable("ShipmentStatusHistory");
        history.HasKey(x => x.Id);
        history.Property(x => x.Remarks).HasMaxLength(1000);
        shipment.HasMany(x => x.StatusHistory)
            .WithOne()
            .HasForeignKey(x => x.ShipmentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
