# Shipment Management API

Production-minded ASP.NET Core API for the shipment operations portion of a shipping ERP.

## Prerequisites

- .NET 11 SDK
- SQLite (no separate CLI required)

## Setup and run

```bash
cd ShippingERP
dotnet restore
dotnet build
dotnet run --project ShippingERP.Api
```

OpenAPI JSON is available at `/openapi/v1.json` in Development mode. SQLite database `shipments.db` is created automatically with `EnsureCreated()`.

## Tests

```bash
dotnet test
```

The tests use an isolated in-memory SQLite database.

## API endpoints

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/shipments` | Create shipment |
| GET | `/api/shipments/{id}` | Retrieve shipment |
| GET | `/api/shipments` | Search, filter, sort, and paginate |
| PATCH | `/api/shipments/{id}/status` | Change workflow status |
| GET | `/api/shipments/summary` | Management summary |

Modes: `Air`, `Sea`, `Road`, `Rail`. Statuses: `Draft`, `Booked`, `InTransit`, `CustomsClearance`, `Delivered`, `Closed`, `Cancelled`.

Supported search filters: shipment number, customer, origin, destination, mode, status, branch, employee, departure range, and arrival range.
Sort names: `ShipmentNumber`, `CustomerName`, `Status`, `ExpectedDepartureDate`, `ExpectedArrivalDate`, `CreatedAt`.

## Sample create request

```http
POST /api/shipments
Content-Type: application/json

{
  "shipmentNumber": "SHP-2026-001",
  "customerName": "Acme Logistics",
  "origin": "Mumbai",
  "destination": "Dubai",
  "mode": "Sea",
  "estimatedRevenue": 125000,
  "estimatedCost": 78000,
  "branchId": "11111111-1111-1111-1111-111111111111",
  "assignedEmployeeId": "22222222-2222-2222-2222-222222222222",
  "expectedDepartureDate": "2026-12-20",
  "expectedArrivalDate": "2026-12-28"
}
```

## Sample status request

```http
PATCH /api/shipments/{id}/status
Content-Type: application/json

{
  "newStatus": "Booked",
  "changedByUserId": "22222222-2222-2222-2222-222222222222",
  "remarks": "Carrier confirmed"
}
```

