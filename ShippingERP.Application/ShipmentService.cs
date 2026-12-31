using ShippingERP.Domain;

namespace ShippingERP.Application;

public interface IShipmentService
{
    Task<ShipmentResponse> CreateAsync(CreateShipmentRequest request, CancellationToken cancellationToken = default);
    Task<ShipmentResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResponse<ShipmentResponse>> SearchAsync(ShipmentSearchRequest request, CancellationToken cancellationToken = default);
    Task<ShipmentResponse> ChangeStatusAsync(Guid id, ChangeShipmentStatusRequest request, CancellationToken cancellationToken = default);
    Task<ManagementSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken = default);
}
