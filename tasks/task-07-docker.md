# Task 07 — Docker

Status: DONE — commit 783bea0

## Goal
Multi-stage Dockerfile, docker-compose.yml
(api + postgres:16-alpine), migrations on startup, .env.example.

## Skills
No specific skill applies.
Follow Docker and .NET 8 container best practices.

## Interaction Opener
Read tasks/task-07-docker.md and docs/SDD.md section:
Technical Decisions.
Read files: Program.cs, appsettings.json,
AppDbContext.cs, ServiceCollectionExtensions.cs.
EXPLORE and PLAN. Stop and wait.

## Read
- docs/SDD.md: Technical Decisions
- src/MetricsHub.Api/Program.cs
- src/MetricsHub.Api/appsettings.json
- src/MetricsHub.Infrastructure/Data/AppDbContext.cs
- src/MetricsHub.Api/Extensions/ServiceCollectionExtensions.cs

## Files to Create or Modify
- Dockerfile — stage 1: sdk:8.0 build+publish. Stage 2: aspnet:8.0 runtime. Migrations run on startup.
- docker-compose.yml — api (port 8080) + postgres:16-alpine (named volume, healthcheck). api depends_on postgres healthy. env from .env
- .env.example — all required env vars with placeholder values

## Test
docker compose down -v
docker compose up --build
Verify:
  postgres healthcheck passes
  api starts and migrations run
  POST /webhooks/events valid Pulse → 202
  GET /api/events → 200
  GET /health → 200 { db:"ok" }

## README Section
## Running the Application
Append:
- docker compose up command
- Port mappings
- .env.example explanation

## Commit Message
chore(docker): multi-stage dockerfile and compose setup