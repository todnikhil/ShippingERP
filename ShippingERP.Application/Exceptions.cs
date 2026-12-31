namespace ShippingERP.Application;

public sealed class ValidationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("One or more validation errors occurred.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class DuplicateShipmentNumberException(string shipmentNumber)
    : Exception($"Shipment number '{shipmentNumber}' already exists.")
{
    public string ShipmentNumber { get; } = shipmentNumber;
}

public sealed class ShipmentConflictException : Exception
{
    public ShipmentConflictException() : base("The shipment was changed by another user. Reload and retry.") { }
}
