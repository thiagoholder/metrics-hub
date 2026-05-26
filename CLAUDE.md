---
description: "Use when implementing tasks, creating or modifying files, scaffolding endpoints, writing tests, or any code change in MetricsHub. Governs task flow, auto-logging, architecture constraints, and commit conventions."
applyTo: "**"
---

# Assessment Governance — MetricsHub

## Skills — Read Before Every Task
@.claude/skills/aspnet-minimal-api-openapi/SKILL.md
@.claude/skills/dotnet-best-practices/SKILL.md

## Auto-Logging — Required, Non-Negotiable
After EVERY interaction where you create or modify files, append an entry to `AI-PROMPT-LOG.md` in the project root.

Format:
## [YYYY-MM-DD HH:MM] <one-line summary>
**Prompt:** <paraphrase of what the user asked>
**Files affected:** <comma-separated list>

Rules:
- Log EVERY interaction that touches files — no exceptions
- ALWAYS run `Get-Date -Format 'yyyy-MM-dd HH:mm'` in terminal to get real timestamp — never guess
- Do NOT log read-only interactions
- Never edit or delete previous entries
- If log does not exist, create it with `# AI Prompt Log` header first

---

## Required Task Flow — Every Task, No Exceptions

### 1. EXPLORE
- Read `docs/SDD.md` (always, full file)
- Read skill files listed above
- Read existing code files relevant to the task
- Output: confirm what you read. No code yet.

### 2. PLAN
- List every file to create or modify
- One-line description per file
- Flag any ambiguity or risk
- STOP — wait for user to type "proceed"
- If user requests changes: revise plan, wait again

### 3. CODE
- Implement exactly what was approved in the plan
- Use `str_replace` for edits — never regenerate full files
- No scope creep — note discoveries, do not implement them

### 4. TEST
- Run `dotnet build` or `dotnet test`
- Report: passed / failed / warnings
- Fix failures before moving on — never skip

### 5. APPEND README
- Append only the section relevant to this task
- Never rewrite or delete existing README content
- Use `str_replace` if README already exists
- If README does not exist, create it with `# MetricsHub` header first

### 6. UPDATE TASK STATUS
- Task files live in `tasks/` at the project root, named `task-<NN>-<slug>.md`
- Open the current task file and change `Status: TODO` → `Status: DONE — commit <hash>`

### 7. COMMIT

- Stage all task files including README.md
- Format: `<type>(<scope>): <description>`
- Confirm commit hash

---

## Architecture Constraints — Final, Never Re-ask
- .NET 8 only
- Minimal APIs with IEndpointGroup auto-discovery pattern
- TypedResults only — never raw Results
- FluentValidation for all input validation
- Serilog structured logging
- xUnit + FluentAssertions for tests
- PostgreSQL 16 via EF Core 8 + Npgsql
- No MediatR, no AutoMapper
- Docker Compose: api + postgres:16-alpine only
- Connection string from env var: ConnectionStrings__DefaultConnection

## General Behavior
- Read `docs/SDD.md` before any implementation task — always
- Clean, idiomatic C# / .NET 8
- Prefer explicit over clever
- If unsure about a design decision: read SDD first, ask only if not covered