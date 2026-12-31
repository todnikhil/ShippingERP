namespace ShippingERP.Domain;

public sealed class InvalidShipmentTransitionException(ShipmentStatus current, ShipmentStatus next)
    : Exception($"Shipment cannot transition from {current} to {next}.")
{
    public ShipmentStatus Current { get; } = current;
    public ShipmentStatus Next { get; } = next;
}

public sealed class ShipmentNotFoundException(Guid id) : Exception($"Shipment '{id}' was not found.");
