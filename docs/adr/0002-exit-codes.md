# ADR 2: Exit codes separate violations from wrong usage

Status: accepted

## Context

Pipelines read the exit code, not the text. System.CommandLine returns 1 for a wrong argument. If a rule violation also returned 1, a typo in the pipeline would look like a broken service.

## Decision

- 0: success
- 1: the service breaks at least one rule
- 2: wrong usage, or the tool could not read or write files

## Consequences

- A pipeline can report violations as a warning while a team adopts the rules, and still fail on 2.
- The codes are a public contract. Changing one is a breaking change.
