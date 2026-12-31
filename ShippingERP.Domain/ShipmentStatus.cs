namespace ShippingERP.Domain;

public enum ShipmentStatus
{
    Draft,
    Booked,
    InTransit,
    CustomsClearance,
    Delivered,
    Closed,
    Cancelled
}
