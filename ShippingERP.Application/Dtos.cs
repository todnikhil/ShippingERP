using ShippingERP.Domain;

namespace ShippingERP.Application;

public sealed record CreateShipmentRequest(
    string? ShipmentNumber,
    string CustomerName,
    string Origin,
    string Destination,
    ShipmentMode Mode,
    decimal EstimatedRevenue,
    decimal EstimatedCost,
    Guid BranchId,
    Guid AssignedEmployeeId,
    DateTime ExpectedDepartureDate,
    DateTime ExpectedArrivalDate);

public sealed record ChangeShipmentStatusRequest(ShipmentStatus NewStatus, Guid ChangedByUserId, string? Remarks);

public sealed record ShipmentResponse(
    Guid Id,
    string ShipmentNumber,
    string CustomerName,
    string Origin,
    string Destination,
    ShipmentMode Mode,
    ShipmentStatus Status,
    decimal EstimatedRevenue,
    decimal EstimatedCost,
    decimal EstimatedProfit,
    Guid BranchId,
    Guid AssignedEmployeeId,
    DateTime ExpectedDepartureDate,
    DateTime ExpectedArrivalDate,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record ShipmentStatusHistoryResponse(
    Guid Id,
    ShipmentStatus PreviousStatus,
    ShipmentStatus NewStatus,
    DateTimeOffset ChangedAt,
    Guid ChangedByUserId,
    string? Remarks);

public sealed record ShipmentSearchRequest(
    string? ShipmentNumber,
    string? Customer,
    string? Origin,
    string? Destination,
    ShipmentMode? Mode,
    ShipmentStatus? Status,
    Guid? BranchId,
    Guid? AssignedEmployeeId,
    DateTime? DepartureFrom,
    DateTime? DepartureTo,
    DateTime? ArrivalFrom,
    DateTime? ArrivalTo,
    int Page = 1,
    int PageSize = 20,
    string SortBy = "CreatedAt",
    bool SortDescending = true);

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public sealed record ManagementSummaryResponse(
    int TotalShipments,
    IReadOnlyDictionary<ShipmentStatus, int> ShipmentsByStatus,
    decimal TotalEstimatedRevenue,
    decimal TotalEstimatedCost,
    decimal TotalEstimatedProfit,
    int DelayedShipmentCount);
