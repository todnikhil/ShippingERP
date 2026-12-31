using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ShippingERP.Application;
using ShippingERP.Domain;
using ShippingERP.Infrastructure;
using Xunit;

namespace ShippingERP.Tests;

public sealed class ShipmentServiceTests : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ShipmentDbContext _db;
    private readonly ShipmentService _service;

    public ShipmentServiceTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<ShipmentDbContext>()
            .UseSqlite(_connection)
            .Options;
        _db = new ShipmentDbContext(options);
        _db.Database.EnsureCreated();
        _service = new ShipmentService(_db);
    }

    [Fact]
    public async Task CreateAsync_WithValidRequest_CreatesDraftShipment()
    {
        var request = ValidRequest();

        var result = await _service.CreateAsync(request);

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(ShipmentStatus.Draft, result.Status);
        Assert.Equal(request.EstimatedRevenue - request.EstimatedCost, result.EstimatedProfit);
        Assert.StartsWith("SHP-", result.ShipmentNumber);
        Assert.Equal(1, await _db.Shipments.CountAsync());
    }

    [Fact]
    public async Task CreateAsync_WithArrivalBeforeDeparture_ThrowsValidationException()
    {
        var request = ValidRequest() with
        {
            ExpectedDepartureDate = new DateTime(2026, 10, 20),
            ExpectedArrivalDate = new DateTime(2026, 10, 19)
        };

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => _service.CreateAsync(request));

        Assert.True(exception.Errors.ContainsKey("expectedArrivalDate"));
    }

    [Fact]
    public async Task ChangeStatusAsync_WithInvalidTransition_ThrowsInvalidTransitionException()
    {
        var shipment = await _service.CreateAsync(ValidRequest());

        await Assert.ThrowsAsync<InvalidShipmentTransitionException>(
            () => _service.ChangeStatusAsync(
                shipment.Id,
                new ChangeShipmentStatusRequest(ShipmentStatus.Delivered, Guid.NewGuid(), null)));
    }

    [Fact]
    public async Task GetSummaryAsync_CalculatesTotalsAndDelayedShipments()
    {
        await _service.CreateAsync(ValidRequest() with
        {
            ShipmentNumber = "SHP-DELAYED",
            EstimatedRevenue = 1000m,
            EstimatedCost = 400m,
            ExpectedDepartureDate = new DateTime(2020, 1, 1),
            ExpectedArrivalDate = new DateTime(2020, 1, 3)
        });
        await _service.CreateAsync(ValidRequest() with
        {
            ShipmentNumber = "SHP-FUTURE",
            EstimatedRevenue = 500m,
            EstimatedCost = 100m,
            ExpectedDepartureDate = DateTime.UtcNow.AddDays(1),
            ExpectedArrivalDate = DateTime.UtcNow.AddDays(3)
        });

        var summary = await _service.GetSummaryAsync();

        Assert.Equal(2, summary.TotalShipments);
        Assert.Equal(1500m, summary.TotalEstimatedRevenue);
        Assert.Equal(500m, summary.TotalEstimatedCost);
        Assert.Equal(1000m, summary.TotalEstimatedProfit);
        Assert.Equal(1, summary.DelayedShipmentCount);
    }

    private static CreateShipmentRequest ValidRequest() => new(
        "SHP-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
        "Acme Logistics",
        "Mumbai",
        "Dubai",
        ShipmentMode.Sea,
        1200m,
        700m,
        Guid.NewGuid(),
        Guid.NewGuid(),
        new DateTime(2026, 10, 1),
        new DateTime(2026, 10, 10));

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
