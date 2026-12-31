# Multi-Currency Custodial Settlement & Corporate Action Reconciliation Engine

![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?style=flat-square&logo=dotnet)
![PostgreSQL 16](https://img.shields.io/badge/PostgreSQL-16-4169E1?style=flat-square&logo=postgresql&logoColor=white)
![RabbitMQ](https://img.shields.io/badge/RabbitMQ-MassTransit-FF6600?style=flat-square&logo=rabbitmq&logoColor=white)
![SignalR](https://img.shields.io/badge/SignalR-Real--Time-512BD4?style=flat-square)
![Angular 19](https://img.shields.io/badge/Angular-19-DD0031?style=flat-square&logo=angular&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?style=flat-square&logo=docker&logoColor=white)

An institutional asset-servicing & post-trade reconciliation platform built with **.NET 9**, **PostgreSQL 16**, **RabbitMQ (MassTransit)**, **SignalR**, and **Angular 19**.

## System Architecture & Messaging Flow

```mermaid
flowchart LR
    subgraph Client ["Presentation Layer"]
        UI["Angular 19 Workbench<br/>(Standalone + Signals)"]
    end

    subgraph Ingestion ["Ingress & Chaos Simulation"]
        API["ASP.NET Core 9<br/>Minimal APIs & Chaos Simulator"]
    end

    subgraph Broker ["Event-Driven Backbone"]
        RMQ[("RabbitMQ<br/>(sese.023 / camt.053)")]
    end

    subgraph Core ["Custody Settlement & Ledger Engine (.NET 9)"]
        CONS["MassTransit Consumers<br/>(Idempotent Inbox)"]
        LEDGER["Double-Entry Ledger &<br/>Corporate Action Engine"]
        OUTBOX["EF Core Outbox<br/>Dispatcher"]
        HUB["SignalR CustodyHub"]
    end

    subgraph Data ["Persistence (PostgreSQL 16)"]
        DB[("PostgreSQL 16<br/>Ledger, Outbox & Inbox Tables<br/>(FOR UPDATE Locking)")]
    end

    UI -- "REST Commands / Chaos Triggers" --> API
    API -- "Publish ISO 20022 Events" --> RMQ
    RMQ -- "Async Delivery" --> CONS
    CONS -- "Deterministic Account Locking" --> LEDGER
    LEDGER <--> DB
    DB -. "Outbox Polling" .-> OUTBOX
    OUTBOX -- "Domain Events" --> RMQ
    LEDGER -- "Real-Time Push" --> HUB
    HUB == "WebSockets (SettlementUpdated)" ==> UI
```

## Architecture Highlights
- **Immutable Double-Entry Ledger:** Append-only journal entries (`numeric(19,4)`) with deterministic account ID ordering and PostgreSQL pessimistic row locking (`FOR UPDATE`) to eliminate lost updates and deadlocks.
- **ISO 20022 / SWIFT Ingestion & Idempotency:** MassTransit + RabbitMQ consumers processing `sese.023` settlement instructions and `camt.053` external custodian statements with EF Core Transactional Outbox and Inbox deduplication.
- **Real-Time SignalR Event Streaming:** Push-based notifications (`SettlementUpdated`, `LedgerBalancesUpdated`) broadcast immediately from the ledger service to the Angular 19 Operations Workbench—eliminating HTTP polling.
- **Corporate Action Engine:** Penny-exact pro-rata dividend entitlement calculation using the Largest Remainder Method across multi-currency custodial holdings.
- **Chaos & Failure Simulator:** Built-in fault injection endpoint to test duplicate message delivery, out-of-order confirmations, and deliberate penny breaks.

## Atomic Settlement & Idempotency Sequence

```mermaid
sequenceDiagram
    autonumber
    participant Ext as ISO 20022 Ingress / Simulator
    participant RMQ as RabbitMQ Broker
    participant Cons as MassTransit Consumer (.NET 9)
    participant PG as PostgreSQL 16 (Ledger & Outbox)
    participant Hub as SignalR CustodyHub
    participant UI as Angular 19 Workbench

    Ext->>RMQ: Publish sese.023 SettlementInstruction (MessageId)
    RMQ->>Cons: Deliver message to SettlementConsumer

    rect rgb(240, 248, 255)
        Note over Cons,PG: Single ACID Database Transaction
        Cons->>PG: Check InboxState for duplicate MessageId
        alt Duplicate Message Detected
            PG-->>Cons: Already processed (Ack & Skip)
        else New Instruction
            Cons->>PG: SELECT accounts ORDER BY account_id ASC FOR UPDATE
            PG-->>Cons: Pessimistic row locks acquired
            Cons->>PG: INSERT immutable Debit & Credit entries (numeric 19,4)
            Cons->>PG: INSERT SettlementSettled event into OutboxMessage
            Cons->>PG: INSERT MessageId into InboxState
            Cons->>PG: COMMIT Transaction
        end
    end

    par Async Event Dispatch & Real-Time UI Push
        PG-->>RMQ: Outbox dispatcher relays SettlementSettled
    and
        Cons->>Hub: Broadcast SettlementUpdated & LedgerBalancesUpdated
        Hub-->>UI: Push state update via WebSocket (Zero Polling)
    end
```

## Corporate Action & Penny-Break Reconciliation Flow

```mermaid
flowchart TD
    subgraph CorpAction ["1. Corporate Action Entitlement Engine (Largest Remainder Method)"]
        CA_EVT(["Dividend Announcement<br/>(Total Pool: $10,000.00 / FX Rate)"])
        HOLDINGS["Snapshot Record-Date Holdings<br/>(Custody.Domain)"]
        RAW["Calculate Exact Unrounded Shares<br/>(numeric 19,4 precision)"]
        FLOOR["Truncate to Currency Sub-Units<br/>& Sum Base Allocation"]
        REM{"Unallocated Pennies<br/>Remaining?"}
        LRM["Sort Accounts by Largest Fractional<br/>Remainder & Distribute +$0.01"]
        POST_CA[("Post Balanced Journal Entries<br/>to PostgreSQL Ledger")]
    end

    subgraph Recon ["2. External Custodian Statement Reconciliation (camt.053)"]
        CAMT(["Ingest SWIFT camt.053<br/>Custodian Cash Statement"])
        MATCH["Match External Reference &<br/>Currency against Internal Ledger"]
        DELTA{"Variance Check<br/>(|Internal - Custodian|)"}
        EXACT["Status: RECONCILED<br/>(Zero Variance)"]
        PENNY["Status: PENNY_BREAK<br/>(Variance <= $0.05 Tolerance)"]
        MATERIAL["Status: MATERIAL_BREAK<br/>(Escalated Investigation)"]
        ALERT["SignalR Broadcast<br/>(ReconciliationBreakDetected)"]
        UI(["Angular 19 Operations Workbench<br/>Break Resolution Queue"])
    end

    CA_EVT --> HOLDINGS --> RAW --> FLOOR --> REM
    REM -- "Yes" --> LRM --> POST_CA
    REM -- "No (Exact)" --> POST_CA

    CAMT --> MATCH
    POST_CA -. "Internal Expected Cash" .-> MATCH
    MATCH --> DELTA
    DELTA -- "$0.00" --> EXACT
    DELTA -- "Rounding / FX Dust" --> PENNY --> ALERT
    DELTA -- "Unmatched / Shortfall" --> MATERIAL --> ALERT
    ALERT ==> UI
```

## Quick Start (One-Command Docker Compose)
```bash
docker-compose up --build
```
- **Angular Operations Workbench:** `http://localhost:4200`
- **ASP.NET Core 9 Swagger / OpenAPI:** `http://localhost:56167/swagger`
- **SignalR Hub Endpoint:** `ws://localhost:5000/hubs/custody`
- **RabbitMQ Management UI:** `http://localhost:15672` (`guest` / `guest`)
- **PostgreSQL 16:** `localhost:5432` (`custody_user` / `custody_pass`)

## Repository Structure
```text
├── docs/adr/                     # Architecture Decision Records (Locking, FX Precision, SignalR)
├── src/
│   ├── Custody.Domain/           # Double-entry ledger, FX rounding, corporate action math
│   ├── Custody.Application/      # CQRS commands, reconciliation matching, real-time notifier port
│   ├── Custody.Infrastructure/   # EF Core 9, PostgreSQL migrations, MassTransit + Outbox
│   ├── Custody.Api/              # Minimal APIs, SignalR CustodyHub, Chaos Simulator
│   └── custody-ui/               # Angular 19 Standalone + Signals + @microsoft/signalr Workbench
├── docker-compose.yml
└── CustodyEngine.sln
```
