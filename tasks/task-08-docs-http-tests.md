# Task 08 — Docs

Status: DONE — commit 8a859fd

## Goal
requests.http covering all SDD scenarios.
Fill remaining README gaps.

## Skills
No specific skill applies.

## Interaction Opener
Read tasks/task-08-docs.md and docs/SDD.md in full.
Read files: WebhookEndpoints.cs, EventQueryEndpoints.cs,
HealthEndpoints.cs, README.md.
EXPLORE and PLAN:
1. List all HTTP scenarios for requests.http
2. List all README sections still missing
Stop and wait.

## Read
- docs/SDD.md (full)
- src/MetricsHub.Api/Endpoints/WebhookEndpoints.cs
- src/MetricsHub.Api/Endpoints/EventQueryEndpoints.cs
- src/MetricsHub.Api/Endpoints/HealthEndpoints.cs
- README.md

## Files to Create or Modify
- requests.http — one request per SDD Edge Case row #16–#29 plus happy path for each endpoint. Use EXACT payloads from SDD Source Payload Contracts.
- README.md — append only: Correlation Strategy, Idempotency, Rate Limiting, Production Notes, Known Limitations

## Test
Execute all requests in requests.http against running container.
Every response must match SDD Edge Cases table expected output.

## README Section
## Correlation Strategy
## Idempotency
## Rate Limiting
## Production Notes
## Known Limitations

## Commit Message
docs: requests.http and complete README