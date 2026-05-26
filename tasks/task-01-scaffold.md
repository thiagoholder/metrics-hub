# Task 01 — Scaffold

Status: DONE — commit 550bc74

## Goal
Create the solution structure: metricshub.sln, three projects
(Api, Core, Infrastructure + Tests), project references,
and all NuGet packages. No application code.

## Read
- docs/SDD.md sections: Project Structure, Required NuGet Packages

## Files to Create or Modify
- metricshub.sln — solution file
- src/MetricsHub.Api/MetricsHub.Api.csproj — Api project, packages: Serilog.AspNetCore, Serilog.Sinks.Console, FluentValidation
- src/MetricsHub.Core/MetricsHub.Core.csproj — Core project, no extra packages
- src/MetricsHub.Infrastructure/MetricsHub.Infrastructure.csproj — Infrastructure project, packages: Microsoft.EntityFrameworkCore, Npgsql.EntityFrameworkCore.PostgreSQL, Microsoft.EntityFrameworkCore.Design
- tests/MetricsHub.Tests/MetricsHub.Tests.csproj — Test project, packages: xunit, xunit.runner.visualstudio, FluentAssertions, Microsoft.NET.Test.Sdk, coverlet.collector
- .gitignore — standard .NET ignore

## Test
dotnet build → 0 errors, 0 warnings.

## README Section
## Quick Start
(skeleton only — fill in later)

## Commit Message
chore(scaffold): initialize solution structure