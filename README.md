# Multi-Currency Custodial Settlement & Corporate Action Reconciliation Engine

An institutional asset-servicing & post-trade reconciliation platform built with **.NET 9**, **PostgreSQL 16**, **RabbitMQ (MassTransit)**, **SignalR**, and **Angular 19**.

## Architecture Highlights
- **Immutable Double-Entry Ledger:** Append-only journal entries (`numeric(19,4)`) with deterministic account ID ordering and PostgreSQL pessimistic row locking (`FOR UPDATE`) to eliminate lost updates and deadlocks.
- **ISO 20022 / SWIFT Ingestion & Idempotency:** MassTransit + RabbitMQ consumers processing `sese.023` settlement instructions and `camt.053` external custodian statements with EF Core Transactional Outbox and Inbox deduplication.
- **Real-Time SignalR Event Streaming:** Push-based notifications (`SettlementUpdated`, `LedgerBalancesUpdated`) broadcast immediately from the ledger service to the Angular 19 Operations Workbench—eliminating HTTP polling.
- **Corporate Action Engine:** Penny-exact pro-rata dividend entitlement calculation using the Largest Remainder Method across multi-currency custodial holdings.
- **Chaos & Failure Simulator:** Built-in fault injection endpoint to test duplicate message delivery, out-of-order confirmations, and deliberate penny breaks.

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
