# Architecture

Five single-purpose services behind an Aspire-orchestrated local environment. Each service owns exactly one data store; nothing reads another service's database directly (see `AGENTS.md` "Never do").

- **Catalog** — PostgreSQL. Owns books, authors, categories, prices.
- **Basket** — Redis only, no PostgreSQL. Owns one JSON basket per user.
- **Ordering** — PostgreSQL. Owns orders and their checkout state.
- **Rating** — PostgreSQL. Owns feedback/reviews and derived rating.
- **Notification** — no store. Stateless worker reacting to events.

Synchronous service-to-service calls are gRPC ([ADR-002](adrs/adr-002-grpc-for-internal-calls.md)). The browser and the (future) Next.js frontend call services over HTTP/JSON only; they never see gRPC. Cross-service facts that must survive after the fact (a book was created or its price changed) travel as integration events over RabbitMQ with a transactional outbox, defined in `src/Contracts/IntegrationEvents/Events` and documented in `docs/events.md`.

```mermaid
flowchart LR
    subgraph clients["Browser / Next.js"]
        Client
    end

    subgraph catalog["Catalog service"]
        CatalogApi["HTTP API"]
        CatalogGrpc["gRPC: BookPriceService"]
        CatalogDb[("PostgreSQL\nbooks, authors, categories")]
    end

    subgraph basket["Basket service"]
        BasketApi["HTTP API"]
        BasketRedis[("Redis\nbasket per user")]
    end

    subgraph ordering["Ordering service"]
        OrderingApi["HTTP API"]
        OrderingDb[("PostgreSQL\norders")]
    end

    subgraph rating["Rating service"]
        RatingApi["HTTP API"]
        RatingDb[("PostgreSQL\nfeedback, rating")]
    end

    subgraph notification["Notification worker"]
        NotificationWorker["Email sender"]
    end

    RabbitMQ[["RabbitMQ\nintegration events"]]

    Client -->|HTTP/JSON| CatalogApi
    Client -->|HTTP/JSON| BasketApi
    Client -->|HTTP/JSON| OrderingApi
    Client -->|HTTP/JSON| RatingApi

    CatalogApi --> CatalogDb
    BasketApi --> BasketRedis
    OrderingApi --> OrderingDb
    RatingApi --> RatingDb

    BasketApi -->|gRPC GetBookPrice| CatalogGrpc
    CatalogGrpc --> CatalogDb

    OrderingApi -.->|gRPC, planned ADR-002| CatalogGrpc
    OrderingApi -.->|gRPC, planned ADR-002| basket

    CatalogDb -->|BookCreated / BookUpdated| RabbitMQ
    RabbitMQ --> BasketApi
    RabbitMQ --> NotificationWorker
    RabbitMQ --> RatingApi
```

See `docs/roadmap.md` for what is built versus planned, and `docs/progress.md` for the current evidence-backed status.
