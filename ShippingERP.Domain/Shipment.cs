namespace ShippingERP.Domain;

public sealed class Shipment
{
    public Guid Id { get; set; }
    public string ShipmentNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public ShipmentMode Mode { get; set; }
    public ShipmentStatus Status { get; set; }
    public decimal EstimatedRevenue { get; set; }
    public decimal EstimatedCost { get; set; }
    public Guid BranchId { get; set; }
    public Guid AssignedEmployeeId { get; set; }
    public DateTime ExpectedDepartureDate { get; set; }
    public DateTime ExpectedArrivalDate { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = Guid.NewGuid().ToByteArray();
    public List<ShipmentStatusHistory> StatusHistory { get; } = [];

    public decimal EstimatedProfit => EstimatedRevenue - EstimatedCost;

    public void ChangeStatus(ShipmentStatus newStatus, Guid changedByUserId, string? remarks, DateTimeOffset changedAt)
    {
        if (!IsValidTransition(Status, newStatus))
        {
            throw new InvalidShipmentTransitionException(Status, newStatus);
        }

        StatusHistory.Add(new ShipmentStatusHistory
        {
            Id = Guid.NewGuid(),
            ShipmentId = Id,
            PreviousStatus = Status,
            NewStatus = newStatus,
            ChangedAt = changedAt,
            ChangedByUserId = changedByUserId,
            Remarks = remarks
        });

        Status = newStatus;
        UpdatedAt = changedAt;
    }

    public static bool IsValidTransition(ShipmentStatus current, ShipmentStatus next)
    {
        if (current is ShipmentStatus.Cancelled or ShipmentStatus.Closed)
        {
            return false;
        }

        return current switch
        {
            ShipmentStatus.Draft => next is ShipmentStatus.Booked or ShipmentStatus.Cancelled,
            ShipmentStatus.Booked => next is ShipmentStatus.InTransit or ShipmentStatus.Cancelled,
            ShipmentStatus.InTransit => next is ShipmentStatus.CustomsClearance or ShipmentStatus.Cancelled,
            ShipmentStatus.CustomsClearance => next is ShipmentStatus.Delivered or ShipmentStatus.Cancelled,
            ShipmentStatus.Delivered => next is ShipmentStatus.Closed,
            _ => false
        };
    }
}
