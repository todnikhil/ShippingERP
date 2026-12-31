# Architecture and Leadership

## Solution structure

The solution uses a modular monolith with Domain, Application, Infrastructure, API, and Test projects. Domain entities and workflow rules own shipment behavior. Application contracts and DTOs define use cases. Infrastructure implements EF Core persistence and database queries. Controllers remain thin and only translate HTTP requests.

## Modular monolith versus microservices

I would start as a modular monolith. It has one deployable unit, shared observability, simpler transactions, and faster team feedback while modules remain separated. Extract a module only for an independently scaling workload, a separate release or ownership boundary, or operational evidence of monolith bottlenecks.

## Cross-module consistency

Shipment, billing, and payment should use module-local data and a shared database schema in the monolith initially. One module should own each aggregate transaction. Cross-module updates should use an outbox and reliable event delivery, with idempotent consumers and compensating actions where a distributed transaction is unavoidable.

## Duplicate requests and concurrent updates

Create operations can accept an idempotency key and persist its key/result. Status updates use a row-version concurrency token plus optimistic compare-and-save. Retries after a conflict reload the shipment and repeat the intentional state transition only if valid.

## Scale and reporting

Operational queries use indexed EF `IQueryable` filtering and offset or keyset paging. Add indexes for shipment number, status/arrival date, and common search fields. Large reports should use a read replica or reporting projection populated asynchronously, with caching and explicit invalidation or short TTLs.

## Security and operations

Enforce branch scoping and roles in application policies, never controllers alone. Store user and change history for status and update actions. Secrets belong in a secret manager, not source control. Use structured logging, correlation IDs, OpenTelemetry metrics/traces, health checks, and alerts for database latency, failures, and delayed shipments.

## Team organisation

Organise cross-functional feature teams by ERP domain, while platform ownership remains shared. Maintain module interfaces, architecture decision records, and a release plan. Use bounded domains, shared incidents, and rotation for operations.

## Standards and technical debt

Require analyzers, formatting, small PRs, meaningful test names, security review, and at least one domain-aware reviewer. CI should run restore, build, tests, and migrations. Track debt in backlog items with ownership and payoff criteria. Set coverage targets around critical behavior rather than arbitrary totals.
