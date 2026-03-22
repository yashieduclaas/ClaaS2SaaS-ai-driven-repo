# Enterprise Control Center (ECC)

> Centralized RBAC Control Plane for the CLaaS2SaaS Platform

**Stack:** React 18 · ASP.NET Core 8 · Microsoft SQL Server · Microsoft Entra ID

---

## What is ECC?

ECC is the authorization authority for the CLaaS2SaaS ecosystem. It governs which users can access which modules, with what level of permission, and records a traceable audit log of every access decision. Think of it as the combination of AWS IAM and the AWS Management Console — but built for the CLaaS2SaaS platform on a Microsoft pro-code stack.

ECC does **not** contain the business logic of any external module. Its responsibility ends at the authorization boundary.

---

## AI-First Development System

ECC uses a two-engine AI-assisted development workflow:

**Custom GPT (Decision Engine)** — Plans features, decomposes into tasks, generates micro-prompts, performs architecture review. Never writes code.

**GitHub Copilot (Execution Engine)** — Receives micro-prompts, reads the repository, generates code that conforms to ECC's architectural contracts. Never plans or reviews.

### Key Configuration Files

| File | Purpose |
|------|---------|
| `.github/copilot-instructions.md` | Primary Copilot instruction file — loaded for every interaction |
| `.github/instructions/backend.instructions.md` | ASP.NET Core rules — loaded for `src/ECC.API/**` |
| `.github/instructions/frontend.instructions.md` | React/TypeScript rules — loaded for `src/ECC.UI/**` |
| `.github/agents/tdd-red.agent.md` | TDD Red phase — test generation only |
| `.github/agents/tdd-green.agent.md` | TDD Green phase — implementation |
| `.github/agents/tdd-refactor.agent.md` | TDD Refactor phase — structural improvement |
| `.github/agents/security.agent.md` | Security-sensitive implementation |
| `AI_CONTEXT.md` | Repository structure map for Copilot and GPT |

### Workflow Documentation

| Document | Purpose |
|----------|---------|
| `docs/copilot-workflow.md` | Complete step-by-step execution workflow |
| `docs/prompt-structure.md` | Six-section micro-prompt format reference |
| `docs/features/FEAT-NNN-template.md` | Feature specification template |
| `docs/ai-governance/prompt-registry/PR-NNN-template.md` | Prompt audit trail template |

---

## Quick Start

### Prerequisites

- VS Code with GitHub Copilot Pro+ extension
- .NET 8 SDK
- Node.js 18+ and npm
- Access to the ECC Custom GPT

### Getting Started

1. Clone this repository and open it in VS Code.
2. Copilot automatically loads `.github/copilot-instructions.md` for every interaction.
3. Before generating any code, read `docs/copilot-workflow.md` for the full workflow.
4. Before your first Copilot session, open the Three-File Rule files (see `AI_CONTEXT.md`).

### Running the Backend

```bash
cd src/ECC.API
dotnet restore
dotnet build
dotnet test --project ../../tests/ECC.API.Tests/
```

### Running the Frontend

```bash
cd src/ECC.UI
npm install
npm run build
npm start
```

---

## Architecture

ECC enforces a strict three-layer architecture with zero exceptions:

**Controller → Service → Repository**

- **Controllers** handle HTTP concerns only — authorization, identity extraction, response formatting.
- **Services** contain all business logic and RBAC evaluation — no HTTP awareness.
- **Repositories** handle all SQL Server access — parameterized queries only, no business logic.

See `.github/copilot-instructions.md` for the complete rule set.

---

## Security

ECC is a security-critical system. These rules are non-negotiable:

- `[Authorize]` on every protected controller action
- `SqlCommand.Parameters` only — zero string concatenation in SQL
- No PII in log statements
- `IEventDispatcher.Dispatch` after every state change
- FluentValidation on every request DTO

---

## Contributing

1. Create a feature spec using `docs/features/FEAT-NNN-template.md`.
2. Follow the workflow in `docs/copilot-workflow.md`.
3. All AI-generated code requires PROMPT-ID headers and Gate 3 architecture review.
4. PRs require all three validation gates to pass before merge.
