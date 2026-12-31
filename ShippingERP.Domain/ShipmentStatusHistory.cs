namespace ShippingERP.Domain;

public sealed class ShipmentStatusHistory
{
    public Guid Id { get; set; }
    public Guid ShipmentId { get; set; }
    public ShipmentStatus PreviousStatus { get; set; }
    public ShipmentStatus NewStatus { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
    public Guid ChangedByUserId { get; set; }
    public string? Remarks { get; set; }
}
