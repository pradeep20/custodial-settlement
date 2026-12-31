# Multi-Currency Custodial Settlement & Corporate Action Reconciliation Engine

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet)
![PostgreSQL 16](https://img.shields.io/badge/PostgreSQL-16-4169E1?style=flat-square&logo=postgresql&logoColor=white)
![RabbitMQ](https://img.shields.io/badge/RabbitMQ-MassTransit-FF6600?style=flat-square&logo=rabbitmq&logoColor=white)
![SignalR](https://img.shields.io/badge/SignalR-Real--Time-512BD4?style=flat-square)
![Angular 19](https://img.shields.io/badge/Angular-19-DD0031?style=flat-square&logo=angular&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?style=flat-square&logo=docker&logoColor=white)

An institutional asset-servicing & post-trade reconciliation platform built with **.NET 10**, **PostgreSQL 16**, **RabbitMQ (MassTransit)**, **SignalR**, and **Angular 19**.

## Architecture Highlights
- **Immutable Double-Entry Ledger:** Append-only journal entries (`numeric(19,4)`) with deterministic account ID ordering and PostgreSQL pessimistic row locking (`FOR UPDATE`) to eliminate lost updates and deadlocks.
- **ISO 20022 / SWIFT Ingestion & Idempotency:** MassTransit + RabbitMQ consumers processing `sese.023` settlement instructions and `camt.053` external custodian statements with EF Core Transactional Outbox and Inbox deduplication.
- **Real-Time SignalR Event Streaming:** Push-based notifications (`SettlementUpdated`, `LedgerBalancesUpdated`) broadcast immediately from the ledger service to the Angular 19 Operations Workbench—eliminating HTTP polling.
- **Corporate Action Engine:** Penny-exact pro-rata dividend entitlement calculation using the Largest Remainder Method across multi-currency custodial holdings.
- **Chaos & Failure Simulator:** Built-in fault injection endpoint to test duplicate message delivery, out-of-order confirmations, and deliberate penny breaks.

## Repository Structure
```text
├── docs/adr/                     # Architecture Decision Records (Locking, FX Precision, SignalR)
├── src/
│   ├── Custody.Domain/           # Double-entry ledger, FX rounding, corporate action math
│   ├── Custody.Application/      # CQRS commands, reconciliation matching, real-time notifier port
│   ├── Custody.Infrastructure/   # EF Core 10, PostgreSQL migrations, MassTransit + Outbox
│   ├── Custody.Api/              # Minimal APIs, SignalR CustodyHub, Chaos Simulator
│   └── custody-ui/               # Angular 19 Standalone + Signals + @microsoft/signalr Workbench
├── docker-compose.yml
└── CustodyEngine.sln
```
