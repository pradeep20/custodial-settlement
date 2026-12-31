# Multi-Currency Custodial Settlement & Reconciliation Engine

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet)
![PostgreSQL 16](https://img.shields.io/badge/PostgreSQL-16-4169E1?style=flat-square&logo=postgresql&logoColor=white)
![RabbitMQ](https://img.shields.io/badge/RabbitMQ-MassTransit-FF6600?style=flat-square&logo=rabbitmq&logoColor=white)
![SignalR](https://img.shields.io/badge/SignalR-Real--Time-512BD4?style=flat-square)
![Angular 19](https://img.shields.io/badge/Angular-19-DD0031?style=flat-square&logo=angular&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?style=flat-square&logo=docker&logoColor=white)

A .NET 10 custodial asset-servicing platform for processing settlement instructions, reconciling custodian confirmations, maintaining multi-currency ledger balances, and streaming operational updates in real time. Built with PostgreSQL, RabbitMQ, MassTransit, EF Core, SignalR, and Angular 19.

## Architecture Highlights

* **Double-Entry Custodial Ledger:** Maintains paired ledger entries with multi-currency account balances and deterministic account locking.
* **PostgreSQL Transaction Control:** Uses pessimistic row locking and transactional database operations to prevent concurrent balance updates and deadlocks.
* **ISO 20022-Style Message Processing:** Consumes settlement instructions and custodian confirmations through RabbitMQ and MassTransit.
* **Transactional Messaging:** Uses EF Core transactional outbox and inbox patterns to improve delivery reliability and duplicate protection.
* **Real-Time Operations:** Broadcasts settlement and ledger updates through SignalR to Angular-based monitoring clients.
* **Settlement Break Detection:** Identifies amount mismatches and missing custodian confirmations for reconciliation and manual resolution.
* **Simulator and Reconciliation Workflows:** Supports clean matches, penny discrepancies, duplicate events, and manual break resolution for testing operational scenarios.
* **Containerized Services:** Runs PostgreSQL, RabbitMQ, and the API through Docker-based infrastructure.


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
