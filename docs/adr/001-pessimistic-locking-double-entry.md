# ADR 001: Deterministic Pessimistic Locking for Multi-Currency Ledger

## Status
Accepted

## Context
Institutional custody settlement requires simultaneous debits and credits across cash and safekeeping accounts in multiple currencies (USD, EUR, GBP, JPY). Optimistic concurrency (`xmin` / `RowVersion`) causes excessive retry storms under high contention on omnibus Nostro cash accounts.

## Decision
1. Enforce an immutable append-only `LedgerEntries` table paired with materialized `AccountBalances`.
2. Sort target `AccountId`s lexicographically prior to executing `SELECT ... FOR UPDATE` in PostgreSQL to eliminate circular deadlocks.
3. Enforce `numeric(19,4)` fixed-point decimal precision across all database columns and C# `decimal` domain value objects.
