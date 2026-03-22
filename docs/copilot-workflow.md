# ECC Copilot Execution Workflow

> **Purpose:** This document defines the deterministic, gate-controlled workflow that every ECC feature follows from planning through merge. It explains how the Custom GPT Decision Engine and GitHub Copilot Execution Engine work together, what the Three-File Rule is, how validation gates enforce quality, and how CI enforces compliance.
>
> **Audience:** Every developer working on ECC. Read this document before your first Copilot-assisted coding session.

---

## System Overview — Two Engines, One Workflow

The ECC AI-First development system uses two AI engines with clearly separated responsibilities.

**The Custom GPT Decision Engine** handles planning, decomposition, and review. It reads the feature specification, decomposes it into ordered implementation tasks, generates the six-section micro-prompts that Copilot will execute, and performs the Gate 3 architecture review of the generated code. The GPT never writes code directly — it writes the instructions that produce code.

**GitHub Copilot** is the Execution Engine. It receives micro-prompts from the developer (who copies them from the GPT session), reads the ECC repository through its semantic workspace index, and generates code that conforms to the architectural rules defined in `.github/copilot-instructions.md` and the path-specific instruction files. Copilot never plans or reviews — it generates.

This separation exists because planning and generation require different capabilities. Planning requires understanding business context, architectural trade-offs, and the relationships between features. Generation requires pattern matching against the existing codebase and rule compliance. Mixing both in a single tool produces mediocre results at both tasks. Separating them produces excellent results at each.

---

## The Workflow — Step by Step

### Phase 1 — PLAN Mode (Custom GPT)

The developer opens a session with the ECC Custom GPT and loads the feature specification (`docs/features/FEAT-NNN.md`). The GPT reads the specification, validates that all required fields are complete, and enters PLAN mode.

In PLAN mode, the GPT performs three actions. First, it decomposes the feature into an ordered list of implementation tasks (T-001 through T-NNN), each targeting a single file in a single architectural layer. Second, it generates a six-section micro-prompt for each task — CONTEXT, FILE, TASK, CONSTRAINTS, ACCEPTANCE, TESTS — with ECC-specific Rule-IDs cited in the CONSTRAINTS section. Third, it creates a draft prompt registry entry (PR-NNN) for each micro-prompt, establishing the audit trail before any code is generated.

The developer reviews the GPT's plan. If the decomposition is correct, the developer copies the first micro-prompt and proceeds to Phase 2.

### Phase 2 — The Three-File Rule (Developer Preparation)

Before pasting any micro-prompt into Copilot, the developer opens three files in VS Code editor tabs. Copilot's semantic index weights open files heavily — these three files anchor Copilot's pattern generation to ECC conventions rather than generic .NET or React patterns.

**File 1 — The canonical example.** Open the example file for the type of code you are generating. For a service, open `src/ECC.API/Examples/example-service.cs`. For a controller, open `src/ECC.API/Examples/example-controller.cs`. For a React component, open `src/ECC.UI/examples/example-component.tsx`. These files demonstrate the exact patterns Copilot should follow.

**File 2 — The most similar existing file.** Open the most similar file that already exists in the module you are working in. If you are creating a new service in the Identity module and `RoleAssignmentService.cs` already exists, open it. This gives Copilot the module-specific patterns (naming, dependencies, import structure) that the canonical example alone does not provide.

**File 3 — The dependency file.** Open the interface, DTO, or type that the new code will depend on. If the new service implements `IRoleAssignmentService`, open that interface. If it accepts `AssignRoleRequestDto`, open that DTO. This gives Copilot the exact type signatures it needs to produce compilable code.

With all three files open, paste the micro-prompt into Copilot Chat or the inline prompt input.

### Phase 3 — TDD Execution (Copilot Agents)

ECC follows strict TDD. Every feature goes through three phases, each governed by a dedicated Copilot agent.

**Red Phase (tdd-red.agent):** The developer activates the TDD Red agent and pastes the test generation micro-prompt. Copilot generates a complete xUnit test class with tests across all seven required categories (happy path, validation failures, identity not found, insufficient authority, conflict, database error, boundary cases). All tests must fail with meaningful assertion errors — not compilation errors. Once committed, the developer switches to the Green agent.

**Green Phase (tdd-green.agent):** The developer activates the TDD Green agent and pastes the implementation micro-prompt. Copilot generates the minimum implementation needed to make all Red phase tests pass. The agent runs `dotnet test --filter [TestClassName]` after each generation, reads the output, identifies failing assertions, and adjusts the implementation until all tests pass. Test files are locked during this phase — if a test fails, the implementation is wrong, not the test.

**Refactor Phase (tdd-refactor.agent):** The developer activates the TDD Refactor agent. Copilot makes structural improvements — naming, method ordering, guard clause extraction, dead code removal — without changing observable behavior. After every structural change, the agent re-runs the tests to confirm behavioral preservation. Any test failure triggers an immediate rollback.

For features touching `src/ECC.API/Modules/Auth/`, RBAC logic, or JWT generation, the **Security agent** replaces the Green agent. It enforces all Green phase constraints plus six additional security constraints (S1–S6) and narrates each security rule it enforces as an inline comment.

### Phase 4 — Validation Gates

Every generated file passes through three gates before it can be merged.

**Gate 1 — Automated Checks (CI Pipeline).** The CI pipeline runs `dotnet build`, `dotnet test`, lint checks, and the `prompt-check` step that verifies every AI-generated file has a PROMPT-ID header block. Gate 1 is fully automated — the developer reviews the CI output but does not manually execute these checks.

The `prompt-check` CI step scans every file modified in the PR for the PROMPT-ID header block. If a file is AI-generated (determined by the presence of any PR-NNN reference in the commit message) and does not contain the header, the check fails and the PR is blocked. This ensures every AI-generated file is traceable to its prompt registry entry.

**Gate 2 — Developer Manual Scan.** The developer reviews the generated code for three things: does it look correct at the business logic level (the automated tests verify behavior, but the developer verifies intent), are there any patterns that feel architecturally wrong even if they pass tests, and is the code readable and maintainable by the next developer who will touch it. Gate 2 is a human judgment gate — it catches things that automated checks cannot.

**Gate 3 — ChatGPT Architecture Review.** The developer generates a unified git diff (`git diff main..HEAD --unified=5`), opens a session with the ECC Custom GPT, and submits the diff using the `chatgpt-review.prompt.md` template. The GPT evaluates the diff against six categories: layer boundary violations, error handling, security violations, audit event dispatch, PROMPT-ID headers, and JWT handling. It returns a structured PASS or FAIL with a findings table.

On PASS, the developer records the review timestamp in the PR description and updates the PROMPT-ID headers in each file to `ChatGPT REVIEW: PASS [timestamp]`. On FAIL, the developer addresses all Critical and High findings, re-runs Gates 1 and 2, and resubmits to Gate 3.

### Phase 5 — Merge

After all three gates pass, the PR is approved by a peer reviewer (who can rely on the Gate 3 result as evidence of architecture compliance) and merged. The prompt registry entry is updated to status `executed`, and the quality metrics (lines generated, lines edited, first-run success rates) are recorded.

---

## The Deterministic Debug Protocol

When a test fails and the developer cannot identify the root cause through normal debugging, ECC provides a five-step debug protocol.

**Step 1 — Isolate.** Identify the exact failing test. Run it in isolation with `dotnet test --filter [TestClassName.TestMethodName]`. Confirm the failure is reproducible.

**Step 2 — Collect.** Capture the complete stack trace (no truncation) and a code snippet of at most 30 lines showing the relevant implementation.

**Step 3 — Check Known Patterns.** Review the failure against the ten known ECC failure patterns (PAT-001 through PAT-010, documented in `chatgpt-debug.prompt.md`). Many failures match a known pattern and have a standard fix.

**Step 4 — GPT Diagnosis.** If the failure does not match a known pattern, submit the stack trace and code snippet to the Custom GPT using the `chatgpt-debug.prompt.md` template. The GPT returns the top three root causes with confidence percentages, a minimal patch (10-line limit), and an architecture safety check.

**Step 5 — Copilot Fix.** If the GPT proposes a patch marked ARCHITECTURE SAFE, apply it using the `copilot-fix.prompt.md` template. This template constrains Copilot to applying only the specific patch — no additional changes, no test modifications, no new dependencies.

If the GPT returns ARCHITECTURAL ISSUE instead of a patch, the failure requires structural changes. Return to PLAN mode with the Custom GPT to re-scope the task.

---

## CI Enforcement Logic

The CI pipeline enforces the following checks on every PR:

| Check | Command | Failure Action |
|-------|---------|---------------|
| Build | `dotnet build --no-restore` | PR blocked — compilation errors must be resolved |
| Test | `dotnet test --no-restore` | PR blocked — all tests must pass |
| Lint | `dotnet format --verify-no-changes` | PR blocked — formatting must comply with .editorconfig |
| Prompt Check | Custom script scanning for PROMPT-ID headers | PR blocked — every AI-generated file must have the header |
| Frontend Build | `npm run build` (in src/ECC.UI/) | PR blocked — TypeScript compilation errors must be resolved |
| Frontend Lint | `npm run lint` (in src/ECC.UI/) | PR blocked — ESLint rules must pass |

The pipeline runs in this order. A failure at any step halts the pipeline — subsequent steps are not executed. This ensures the developer fixes the most fundamental issue (compilation) before addressing higher-level concerns (test failures, lint).

---

## Workflow Summary Diagram

```
PLAN MODE (Custom GPT)
  │
  ├── Feature spec → Task decomposition → Micro-prompts → PR-NNN entries
  │
  ▼
THREE-FILE RULE (Developer)
  │
  ├── Open: canonical example + similar existing file + dependency file
  │
  ▼
TDD RED (Copilot tdd-red.agent)
  │
  ├── Generate test class → All tests failing with assertion errors
  │
  ▼
TDD GREEN (Copilot tdd-green.agent / security.agent)
  │
  ├── Generate implementation → All tests passing → No test modifications
  │
  ▼
TDD REFACTOR (Copilot tdd-refactor.agent)
  │
  ├── Structural improvements → Tests still passing → No behavioral changes
  │
  ▼
GATE 1 — Automated (CI)
  │
  ├── Build ✓ → Test ✓ → Lint ✓ → Prompt Check ✓
  │
  ▼
GATE 2 — Manual Scan (Developer)
  │
  ├── Business logic correctness ✓ → Architecture smell check ✓ → Readability ✓
  │
  ▼
GATE 3 — Architecture Review (Custom GPT)
  │
  ├── Layer boundaries ✓ → Error handling ✓ → Security ✓ → Audit ✓ → Headers ✓ → JWT ✓
  │
  ▼
MERGE
  │
  └── PR approved → Merged → PR-NNN updated to "executed" → Quality metrics recorded
```

---

## Key Principles

**Determinism over creativity.** Every step in this workflow has a defined input, a defined output, and a defined validation criterion. There is no step where the developer or the AI "figures it out" without constraints. This is deliberate — in a security-critical system like ECC, predictable quality matters more than creative solutions.

**Separation of planning and execution.** The Custom GPT plans. Copilot executes. The developer orchestrates. No tool does another tool's job. This separation prevents the failure mode where an AI tool generates code that is impressive but architecturally wrong.

**Tests define correctness.** The test suite is the behavioral contract. Implementation satisfies tests — not the other way around. Tests are never modified to make implementation pass. This discipline is what makes TDD reliable as a quality mechanism.

**Gates are sequential.** Gate 1 before Gate 2 before Gate 3. Submitting unbuilt code for architecture review wastes a review cycle. Submitting un-reviewed code for merge wastes a reviewer's time. The sequential gate model ensures each quality check receives the cleanest possible input.
