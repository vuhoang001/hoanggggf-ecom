# Integration events

Wire contracts live in `src/Contracts/IntegrationEvents/Events`. Publishers write events to a transactional outbox in the same transaction as the data change. Consumers are idempotent. Decisions: [ADR-001](adrs/adr-001-scope-and-stack.md).

| Event | Exchange | Published by | Consumed by |
| --- | --- | --- | --- |
| `BookCreated` | `catalog.book-created.v1` | Catalog (`CreateBook`) | none yet |
| `BookUpdated` | `catalog.book-updated.v1` | Catalog (`UpdateBook`) | Basket, queue `basket.book-updated.v1` |

## BookCreated

Payload: `BookId` (Guid), `PriceMinorUnits` (long), `Revision` (long).

## BookUpdated

Payload: `BookId` (Guid), `PriceMinorUnits` (long), `Revision` (long).

Basket keeps the latest price per book in Redis and applies an update only when `Revision` increases.

## Planned

`OrderPlaced` is described in ADR-001 (Ordering publishes, Basket and Notification consume). It is not in `src/Contracts` yet.
