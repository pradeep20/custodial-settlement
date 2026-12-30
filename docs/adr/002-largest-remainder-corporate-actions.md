# ADR 002: Penny-Exact Corporate Action Allocation via Largest Remainder Method

## Status
Accepted

## Context
When distributing cash dividends across institutional sub-accounts, naive per-account rounding creates penny drift where the sum of sub-account credits does not equal the total declared dividend pool.

## Decision
Use Hamilton's **Largest Remainder Method**: allocate floor-rounded amounts (`Math.Floor(exact * 10000) / 10000m`) first, then distribute remaining fractional ticks (`0.0001`) sequentially to accounts with the largest unallocated fractional remainders.
