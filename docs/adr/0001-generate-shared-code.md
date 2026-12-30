# ADR 1: Generate the shared code instead of shipping a package

Status: accepted

## Context

Every service needs the same logging, error handling and health endpoints. That code can live in a shared NuGet package, or `tkit new` can write it into each service.

## Decision

Write it into each service, in a `ServiceDefaults` folder.

## Why

- The code is about 80 lines. A package would need versioning, a feed and a release process.
- A team can read and change the code without waiting for another team.
- A shared package couples services: a breaking change makes every service upgrade.

## Consequences

- A fix does not reach existing services by itself. Someone has to change each one.
- Copies will drift. `tkit check` finds missing pieces, but not every difference.

## When to change this

Move to a package when the shared code grows logic that needs its own tests, or when the same fix has to be made by hand in several services. Authentication is the likely trigger, because a security fix must reach every service quickly.
