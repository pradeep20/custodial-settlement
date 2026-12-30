# ADR 003: Real-Time SignalR Push Notifications for Operations Workbench

## Status
Accepted

## Context
Polling REST endpoints every 3 seconds introduces unnecessary database read load and delays break visibility when external `camt.053` custodian feeds arrive asynchronously via RabbitMQ.

## Decision
1. Introduce an `ICustodyRealtimeNotifier` port in `Custody.Application` implemented via ASP.NET Core SignalR (`CustodyHub` at `/hubs/custody`).
2. Broadcast settlement state transitions and updated account balances strictly *after* the PostgreSQL transaction commits so UI clients never observe uncommitted state.
3. Use `@microsoft/signalr` with automatic reconnect (`withAutomaticReconnect`) and Angular Signals (`signal()`) in the frontend to merge incoming push events without full-page reloads.
