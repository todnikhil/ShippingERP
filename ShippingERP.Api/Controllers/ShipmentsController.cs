using Microsoft.AspNetCore.Mvc;
using ShippingERP.Application;
using ShippingERP.Domain;

namespace ShippingERP.Api.Controllers;

[ApiController]
[Route("api/shipments")]
public sealed class ShipmentsController(IShipmentService shipments) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<ShipmentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ShipmentResponse>> Create(
        [FromBody] CreateShipmentRequest request,
        CancellationToken cancellationToken)
    {
        var result = await shipments.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ShipmentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ShipmentResponse>> GetById(Guid id, CancellationToken cancellationToken)
        => Ok(await shipments.GetByIdAsync(id, cancellationToken));

    [HttpGet]
    [ProducesResponseType<PagedResponse<ShipmentResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<ShipmentResponse>>> Search(
        [FromQuery] string? shipmentNumber,
        [FromQuery] string? customer,
        [FromQuery] string? origin,
        [FromQuery] string? destination,
        [FromQuery] ShipmentMode? mode,
        [FromQuery] ShipmentStatus? status,
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? assignedEmployeeId,
        [FromQuery] DateTime? departureFrom,
        [FromQuery] DateTime? departureTo,
        [FromQuery] DateTime? arrivalFrom,
        [FromQuery] DateTime? arrivalTo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string sortBy = "CreatedAt",
        [FromQuery] bool sortDescending = true,
        CancellationToken cancellationToken = default)
    {
        var request = new ShipmentSearchRequest(
            shipmentNumber, customer, origin, destination, mode, status, branchId, assignedEmployeeId,
            departureFrom, departureTo, arrivalFrom, arrivalTo, page, pageSize, sortBy, sortDescending);

        return Ok(await shipments.SearchAsync(request, cancellationToken));
    }

    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType<ShipmentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ShipmentResponse>> ChangeStatus(
        Guid id,
        [FromBody] ChangeShipmentStatusRequest request,
        CancellationToken cancellationToken)
        => Ok(await shipments.ChangeStatusAsync(id, request, cancellationToken));

    [HttpGet("summary")]
    [ProducesResponseType<ManagementSummaryResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ManagementSummaryResponse>> Summary(CancellationToken cancellationToken)
        => Ok(await shipments.GetSummaryAsync(cancellationToken));
}
