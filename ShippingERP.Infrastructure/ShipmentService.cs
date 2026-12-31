using Microsoft.EntityFrameworkCore;
using ShippingERP.Application;
using ShippingERP.Domain;

namespace ShippingERP.Infrastructure;

public sealed class ShipmentService(ShipmentDbContext db) : IShipmentService
{
    public async Task<ShipmentResponse> CreateAsync(CreateShipmentRequest request, CancellationToken cancellationToken = default)
    {
        ValidateCreate(request);

        var shipmentNumber = string.IsNullOrWhiteSpace(request.ShipmentNumber)
            ? await GenerateUniqueNumberAsync(cancellationToken)
            : request.ShipmentNumber.Trim().ToUpperInvariant();

        if (await db.Shipments.AnyAsync(x => x.ShipmentNumber == shipmentNumber, cancellationToken))
        {
            throw new DuplicateShipmentNumberException(shipmentNumber);
        }

        var now = DateTimeOffset.UtcNow;
        var shipment = new Shipment
        {
            Id = Guid.NewGuid(),
            ShipmentNumber = shipmentNumber,
            CustomerName = request.CustomerName.Trim(),
            Origin = request.Origin.Trim(),
            Destination = request.Destination.Trim(),
            Mode = request.Mode,
            Status = ShipmentStatus.Draft,
            EstimatedRevenue = request.EstimatedRevenue,
            EstimatedCost = request.EstimatedCost,
            BranchId = request.BranchId,
            AssignedEmployeeId = request.AssignedEmployeeId,
            ExpectedDepartureDate = request.ExpectedDepartureDate,
            ExpectedArrivalDate = request.ExpectedArrivalDate,
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Shipments.Add(shipment);
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(shipment);
    }

    public async Task<ShipmentResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var shipment = await db.Shipments.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new ShipmentNotFoundException(id);

        return ToResponse(shipment);
    }

    public async Task<PagedResponse<ShipmentResponse>> SearchAsync(ShipmentSearchRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Page < 1 || request.PageSize is < 1 or > 100)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["page"] = request.Page < 1 ? ["Page must be at least 1."] : [],
                ["pageSize"] = request.PageSize is < 1 or > 100 ? ["PageSize must be between 1 and 100."] : []
            }.Where(x => x.Value.Length > 0).ToDictionary(x => x.Key, x => x.Value));
        }

        var query = db.Shipments.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.ShipmentNumber))
            query = query.Where(x => x.ShipmentNumber.Contains(request.ShipmentNumber.Trim()));
        if (!string.IsNullOrWhiteSpace(request.Customer))
            query = query.Where(x => x.CustomerName.Contains(request.Customer.Trim()));
        if (!string.IsNullOrWhiteSpace(request.Origin))
            query = query.Where(x => x.Origin.Contains(request.Origin.Trim()));
        if (!string.IsNullOrWhiteSpace(request.Destination))
            query = query.Where(x => x.Destination.Contains(request.Destination.Trim()));
        if (request.Mode.HasValue)
            query = query.Where(x => x.Mode == request.Mode.Value);
        if (request.Status.HasValue)
            query = query.Where(x => x.Status == request.Status.Value);
        if (request.BranchId.HasValue)
            query = query.Where(x => x.BranchId == request.BranchId.Value);
        if (request.AssignedEmployeeId.HasValue)
            query = query.Where(x => x.AssignedEmployeeId == request.AssignedEmployeeId.Value);
        if (request.DepartureFrom.HasValue)
            query = query.Where(x => x.ExpectedDepartureDate >= request.DepartureFrom.Value);
        if (request.DepartureTo.HasValue)
            query = query.Where(x => x.ExpectedDepartureDate <= request.DepartureTo.Value);
        if (request.ArrivalFrom.HasValue)
            query = query.Where(x => x.ExpectedArrivalDate >= request.ArrivalFrom.Value);
        if (request.ArrivalTo.HasValue)
            query = query.Where(x => x.ExpectedArrivalDate <= request.ArrivalTo.Value);

        var total = await query.CountAsync(cancellationToken);
        query = request.SortBy.ToLowerInvariant() switch
        {
            "shipmentnumber" => request.SortDescending ? query.OrderByDescending(x => x.ShipmentNumber) : query.OrderBy(x => x.ShipmentNumber),
            "customername" => request.SortDescending ? query.OrderByDescending(x => x.CustomerName) : query.OrderBy(x => x.CustomerName),
            "status" => request.SortDescending ? query.OrderByDescending(x => x.Status) : query.OrderBy(x => x.Status),
            "expecteddeparturedate" => request.SortDescending ? query.OrderByDescending(x => x.ExpectedDepartureDate) : query.OrderBy(x => x.ExpectedDepartureDate),
            "expectedarrivaldate" => request.SortDescending ? query.OrderByDescending(x => x.ExpectedArrivalDate) : query.OrderBy(x => x.ExpectedArrivalDate),
            _ => request.SortDescending ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt)
        };

        var items = await query.Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new ShipmentResponse(
                x.Id, x.ShipmentNumber, x.CustomerName, x.Origin, x.Destination, x.Mode, x.Status,
                x.EstimatedRevenue, x.EstimatedCost, x.EstimatedRevenue - x.EstimatedCost,
                x.BranchId, x.AssignedEmployeeId, x.ExpectedDepartureDate, x.ExpectedArrivalDate,
                x.CreatedAt, x.UpdatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResponse<ShipmentResponse>(items, request.Page, request.PageSize, total);
    }

    public async Task<ShipmentResponse> ChangeStatusAsync(Guid id, ChangeShipmentStatusRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Remarks?.Length > 1000)
        {
            throw new ValidationException(new Dictionary<string, string[]> { ["remarks"] = ["Remarks cannot exceed 1000 characters."] });
        }

        var shipment = await db.Shipments
            .Include(x => x.StatusHistory)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new ShipmentNotFoundException(id);

        shipment.ChangeStatus(request.NewStatus, request.ChangedByUserId, request.Remarks?.Trim(), DateTimeOffset.UtcNow);
        shipment.RowVersion = Guid.NewGuid().ToByteArray();

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ShipmentConflictException();
        }

        return ToResponse(shipment);
    }

    public async Task<ManagementSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var total = await db.Shipments.CountAsync(cancellationToken);
        var statusRows = await db.Shipments.AsNoTracking()
            .GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var byStatus = statusRows.ToDictionary(x => x.Status, x => x.Count);

        foreach (ShipmentStatus status in Enum.GetValues<ShipmentStatus>())
        {
            byStatus.TryAdd(status, 0);
        }

        var revenue = await db.Shipments.SumAsync(x => (decimal?)x.EstimatedRevenue, cancellationToken) ?? 0m;
        var cost = await db.Shipments.SumAsync(x => (decimal?)x.EstimatedCost, cancellationToken) ?? 0m;
        var delayed = await db.Shipments.CountAsync(x =>
            x.ExpectedArrivalDate < now &&
            x.Status != ShipmentStatus.Delivered &&
            x.Status != ShipmentStatus.Closed &&
            x.Status != ShipmentStatus.Cancelled, cancellationToken);

        return new ManagementSummaryResponse(
            total,
            byStatus,
            revenue,
            cost,
            revenue - cost,
            delayed);
    }

    private async Task<string> GenerateUniqueNumberAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var number = $"SHP-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..21].ToUpperInvariant();
            if (!await db.Shipments.AnyAsync(x => x.ShipmentNumber == number, cancellationToken))
                return number;
        }
    }

    private static void ValidateCreate(CreateShipmentRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        void Add(string key, string message) =>
            errors[key] = errors.TryGetValue(key, out var existing) ? [.. existing, message] : [message];

        if (string.IsNullOrWhiteSpace(request.CustomerName)) Add("customerName", "Customer name is required.");
        else if (request.CustomerName.Trim().Length > 200) Add("customerName", "Customer name cannot exceed 200 characters.");
        if (string.IsNullOrWhiteSpace(request.Origin)) Add("origin", "Origin is required.");
        else if (request.Origin.Trim().Length > 200) Add("origin", "Origin cannot exceed 200 characters.");
        if (string.IsNullOrWhiteSpace(request.Destination)) Add("destination", "Destination is required.");
        else if (request.Destination.Trim().Length > 200) Add("destination", "Destination cannot exceed 200 characters.");
        if (request.EstimatedRevenue < 0) Add("estimatedRevenue", "Estimated revenue cannot be negative.");
        if (request.EstimatedCost < 0) Add("estimatedCost", "Estimated cost cannot be negative.");
        if (request.ExpectedArrivalDate <= request.ExpectedDepartureDate)
            Add("expectedArrivalDate", "Expected arrival date must be later than departure date.");
        if (!Enum.IsDefined(request.Mode)) Add("mode", "Shipment mode is invalid.");
        if (request.BranchId == Guid.Empty) Add("branchId", "Branch ID is required.");
        if (request.AssignedEmployeeId == Guid.Empty) Add("assignedEmployeeId", "Assigned employee ID is required.");
        if (!string.IsNullOrWhiteSpace(request.ShipmentNumber))
        {
            var number = request.ShipmentNumber.Trim();
            if (number.Length is < 3 or > 30) Add("shipmentNumber", "Shipment number must be between 3 and 30 characters.");
        }

        if (errors.Count > 0)
            throw new ValidationException(errors);
    }

    private static ShipmentResponse ToResponse(Shipment x) => new(
        x.Id, x.ShipmentNumber, x.CustomerName, x.Origin, x.Destination, x.Mode, x.Status,
        x.EstimatedRevenue, x.EstimatedCost, x.EstimatedProfit, x.BranchId, x.AssignedEmployeeId,
        x.ExpectedDepartureDate, x.ExpectedArrivalDate, x.CreatedAt, x.UpdatedAt);

}
