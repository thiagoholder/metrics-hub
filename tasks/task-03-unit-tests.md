# Task 03 — Unit Tests

Status: DONE — commit dfac643

## Goal
xUnit unit tests for PulseNormalizer and SentryNormalizer.
Every payload uses EXACT field names from SDD Source Payload Contracts.
Every test case maps to a numbered row in the SDD Edge Cases table.

## Skills
Apply csharp-testing skill for ALL test code.
Confirm these rules before planning:
- public sealed test classes
- FluentAssertions only — never Assert.X
- Method naming: MethodName_Condition_ExpectedResult
- JSON payloads from SDD.md only — never invented
- [Theory]+[InlineData] for similar cases
- act.Should().Throw<T>() for exceptions
- No Moq — normalizers have no dependencies

## Interaction Opener
Read tasks/task-03-unit-tests.md.
Read docs/SDD.md sections: Source Payload Contracts,
Edge Cases table (#1–#26), Field Mapping.
Read files: PulseNormalizer.cs, SentryNormalizer.cs,
PulsePayload.cs, SentryPayload.cs, NormalizedEvent.cs.
List the dotnet-testing skill rules you will follow.
EXPLORE and PLAN mapping each test to its Edge Case row number.
Stop and wait.

## Read
- docs/SDD.md: Source Payload Contracts, Edge Cases #1–#26, Field Mapping
- src/MetricsHub.Core/Normalizers/PulseNormalizer.cs
- src/MetricsHub.Core/Normalizers/SentryNormalizer.cs
- src/MetricsHub.Core/Contracts/PulsePayload.cs
- src/MetricsHub.Core/Contracts/SentryPayload.cs
- src/MetricsHub.Core/Models/NormalizedEvent.cs

## Files to Create or Modify
- tests/MetricsHub.Tests/Normalizers/PulseNormalizerTests.cs
- tests/MetricsHub.Tests/Normalizers/SentryNormalizerTests.cs

## Edge Cases Coverage — Map Every Test to SDD Row

PulseNormalizerTests must cover:
  Row #1  [Fact]   tags:["production","tier-1"] → Environment="production"
  Row #2  [Theory] tags:[] → Environment=null
  Row #3  [Theory] tags:absent → Environment=null
  Row #4  [Theory] tags:null → Environment=null
  (rows 2,3,4 → one [Theory] with [InlineData])
  Row #5  [Fact]   region:absent → Region=null
  Row #6  [Fact]   metrics all 4 fields → RawMetrics=full object
  Row #16 [Fact]   malformed JSON → Throw<JsonException>
  Row #18 [Fact]   missing pulse_id → Throw<ValidationException>
  Row #19 [Fact]   missing ts → Throw<ValidationException>
  Row #20 [Fact]   missing node → Throw<ValidationException>
  Row #21 [Fact]   missing metrics → Throw<ValidationException>

SentryNormalizerTests must cover:
  Row #7  [Fact]   correlation_id:"p-88a1c3e7" → CorrelationId="p-88a1c3e7"
  Row #8  [Theory] correlation_id:null → null
  Row #9  [Theory] correlation_id:"" → null
  Row #10 [Theory] correlation_id:"   " → null
  (rows 8,9,10 → one [Theory] with [InlineData])
  Row #11 [Fact]   rule.severity:"warning" → Severity=Warning
  Row #12 [Fact]   rule.severity:"critical" → Severity=Critical
  Row #13 [Fact]   rule.severity:"unknown" → Severity=null
  Row #14 [Fact]   resource.group:absent → Region=null
  Row #15 [Fact]   resource.environment:absent → Environment=null
  Row #17 [Fact]   malformed JSON → Throw<JsonException>
  Row #22 [Fact]   missing alert_id → Throw<ValidationException>
  Row #23 [Fact]   missing fired_at → Throw<ValidationException>
  Row #24 [Fact]   missing resource.name → Throw<ValidationException>
  Row #25 [Fact]   missing rule.name → Throw<ValidationException>
  Row #26 [Fact]   missing rule.severity → Throw<ValidationException>

## Test
dotnet test → all green, 0 failures.

## README Section
## Testing
- How to run: dotnet test
- Coverage: normalizer unit tests, all SDD edge cases #1–#26

## Commit Message
test(core): normalizer unit tests covering SDD edge cases