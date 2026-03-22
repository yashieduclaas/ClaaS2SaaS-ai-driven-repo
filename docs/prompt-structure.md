# ECC Micro-Prompt Structure Reference

> **Purpose:** This document defines the six-section micro-prompt format used throughout the ECC AI-First development workflow. Every prompt that the Custom GPT generates for Copilot execution follows this structure. Understanding the structure is essential for both writing effective prompts and for understanding why Copilot produces the output it does.
>
> **Audience:** Developers executing prompts, the Custom GPT (which generates prompts), and Engineering Leads reviewing prompt quality.

---

## Why a Structured Prompt Format Matters

Copilot's output quality is directly proportional to the precision of its input. An unstructured prompt ("write a service that assigns roles") produces generic code that may compile but violates ECC's architectural contracts. A structured prompt with explicit context, constraints, and acceptance criteria produces code that conforms to the architecture because Copilot knows exactly what "correct" looks like for this specific task.

The six-section format was designed by analyzing which information Copilot needs to produce codebase-native output. Each section provides a distinct signal that eliminates a specific category of ambiguity. Together, the six sections produce a prompt that is precise enough for Copilot to generate code requiring minimal manual correction.

---

## The Six Sections

### Section 1 — CONTEXT

**What it does:** Establishes the architectural environment. Tells Copilot which ECC module this code belongs to, what the feature is about, which files already exist that this new code must interact with, and which files should be open in VS Code tabs (the Three-File Rule).

**Why it matters:** Without CONTEXT, Copilot generates code in isolation — it may produce a valid C# class but one that uses different naming conventions, wrong namespaces, or incompatible dependency injection patterns. CONTEXT anchors Copilot to the specific module and the specific files that surround the new code.

**Structure:**

```
CONTEXT:
MODULE: [Module name from the Module Registry — Identity, Auth, Registry, Audit, UserManagement]
FEATURE: [One-sentence description of the feature being implemented]
EXISTING FILES:
  - [path/to/file.cs — description of what this file is and why it is relevant]
  - [path/to/file.cs — description]
  - [path/to/file.cs — description]
THREE-FILE RULE: Open the following files in VS Code editor tabs before executing:
  1. [Canonical example file for this code type]
  2. [Most similar existing file in this module]
  3. [Interface or DTO this code depends on]
```

**Example:**

```
CONTEXT:
MODULE: Identity
FEATURE: Role Assignment — enables module administrators to assign roles to users
EXISTING FILES:
  - src/ECC.API/DTOs/Identity/AssignRoleRequestDto.cs — the request DTO this service accepts
  - src/ECC.API/Repositories/Identity/ISecurityUserRepository.cs — repository interface for user lookup
  - src/ECC.API/Shared/Events/IEventDispatcher.cs — the event dispatch interface for audit events
  - tests/ECC.API.Tests/Services/Identity/RoleAssignmentServiceTests.cs — the test class to satisfy
THREE-FILE RULE: Open in VS Code tabs:
  1. src/ECC.API/Examples/example-service.cs
  2. src/ECC.API/Services/Identity/UserResolutionService.cs
  3. src/ECC.API/Services/Identity/IRoleAssignmentService.cs
```

---

### Section 2 — FILE

**What it does:** Specifies exactly what file to create or modify, where it goes, which namespace it belongs to, and which interface (if any) it implements.

**Why it matters:** Without FILE, Copilot may generate code in-memory without a clear output target, or it may use a wrong namespace that places the class in the wrong architectural layer. FILE eliminates ambiguity about what artifact is being produced.

**Structure:**

```
FILE:
CREATE: [exact file path relative to repo root]
NAMESPACE: [exact C# namespace or TypeScript module path]
IMPLEMENTS: [interface name, if applicable — "None" if not]
```

**Example:**

```
FILE:
CREATE: src/ECC.API/Services/Identity/RoleAssignmentService.cs
NAMESPACE: ECC.API.Services.Identity
IMPLEMENTS: IRoleAssignmentService
```

---

### Section 3 — TASK

**What it does:** Describes the behavioral specification — what the generated code should do, step by step. This is not pseudocode; it is a precise description of the method's responsibilities, the order of operations, and the side effects.

**Why it matters:** TASK is the behavioral contract. It tells Copilot what "correct" means for this specific method. Without it, Copilot infers behavior from the test expectations and the example files, which may be insufficient for complex business logic.

**Structure:**

```
TASK:
Implement the [MethodName] method on [ClassName].

The method accepts [input description] and performs the following sequence:
1. [First operation — what it does and what happens on failure]
2. [Second operation — what it does and what happens on failure]
3. [Continue for each operation...]
N. [Final operation — return value description]
```

**Example:**

```
TASK:
Implement the AssignRoleAsync method on RoleAssignmentService.

The method accepts an AssignRoleRequestDto and performs the following sequence:
1. Resolve the target user by EntraObjectId via ISecurityUserRepository.GetByEntraObjectIdAsync.
   If not found, throw AppException with error code IDENTITY_NOT_FOUND.
2. Resolve the assigning user by AssignedByEntraObjectId via the same repository.
   If not found, throw AppException with error code IDENTITY_NOT_FOUND.
3. Retrieve the assigning user's role permissions for the target solution and module
   via ISecurityRolePermissionRepository.GetByRoleCodeAsync.
4. Verify the assigning user has authority to assign the requested role.
   If the target role is ADMIN and the assigner does not have hasFullPlatformAccess,
   throw AppException with error code INSUFFICIENT_AUTHORITY.
5. Check for an existing active assignment for the target user in the target module
   via ISecurityUserRoleRepository.GetActiveAssignmentAsync.
   If found, throw AppException with error code ROLE_ALREADY_ACTIVE.
6. Create the new role assignment via ISecurityUserRoleRepository.CreateAssignmentAsync.
7. Dispatch a RoleAssignedEvent via IEventDispatcher.Dispatch with full event payload.
8. Return a RoleAssignmentResult record with assignmentId, roleCode, and timestamp.
```

---

### Section 4 — CONSTRAINTS

**What it does:** Lists the specific Rule-IDs from the ECC architecture that this code must comply with. Each constraint is a verifiable rule that will be checked during Gate 3 review.

**Why it matters:** CONSTRAINTS convert architectural principles into specific, checkable requirements. Without them, Copilot follows the general instruction files but may miss rules that are especially critical for this particular task. CONSTRAINTS highlight the rules that matter most for this code.

**Structure:**

```
CONSTRAINTS:
- RULE-[LAYER]-[NNN]: [Rule description — what to do and why]
- RULE-[LAYER]-[NNN]: [Rule description]
- RULE-SEC-[NNN]: [Security-specific rule, if applicable]
- RULE-HDR-001: PROMPT-ID header block immediately after namespace declaration.
```

**Standard Rule-ID Prefixes:**

| Prefix | Layer | Examples |
|--------|-------|----------|
| RULE-CTRL | Controller | RULE-CTRL-001: [Authorize] on every action |
| RULE-SVC | Service | RULE-SVC-001: Dependencies via constructor interfaces |
| RULE-REPO | Repository | RULE-REPO-001: SqlCommand.Parameters only |
| RULE-DTO | DTO | RULE-DTO-001: FluentValidation validator co-located |
| RULE-SEC | Security | RULE-SEC-001: Privilege escalation guard |
| RULE-FE | Frontend | RULE-FE-001: No direct fetch in components |
| RULE-HDR | Header | RULE-HDR-001: PROMPT-ID header block |

---

### Section 5 — ACCEPTANCE

**What it does:** Defines the conditions under which this code is considered complete. Each acceptance condition maps to a specific behavioral expectation — typically derived from the feature specification's acceptance criteria.

**Why it matters:** ACCEPTANCE provides the "definition of done" for this specific task. Copilot and the developer can check each condition after generation to confirm completeness. During Gate 3 review, the GPT checks these conditions against the actual code.

**Structure:**

```
ACCEPTANCE:
- [ ] [Specific, testable behavioral condition]
- [ ] [Another condition]
- [ ] [Continue for each acceptance criterion]
```

**Example:**

```
ACCEPTANCE:
- [ ] AssignRoleAsync resolves target user and throws IDENTITY_NOT_FOUND when not found.
- [ ] AssignRoleAsync validates assigning user's authority and throws INSUFFICIENT_AUTHORITY when insufficient.
- [ ] AssignRoleAsync detects duplicate active assignments and throws ROLE_ALREADY_ACTIVE.
- [ ] AssignRoleAsync creates the role assignment record on success.
- [ ] AssignRoleAsync dispatches RoleAssignedEvent after successful assignment.
- [ ] Privilege escalation guard prevents Admin from assigning Admin role.
- [ ] PROMPT-ID header is present and populated with FEAT-ID, TASK-ID, and PROMPT-ID.
- [ ] All methods are async. No .Result or .Wait() calls anywhere in the file.
```

---

### Section 6 — TESTS

**What it does:** Specifies the validation command, the test class that this implementation must satisfy, and the expected result.

**Why it matters:** TESTS closes the loop. After Copilot generates code, the developer (or the TDD Green agent's self-verification loop) runs this exact command to verify correctness. Without TESTS, there is no automated way to confirm the generated code actually works.

**Structure:**

```
TESTS:
VALIDATION COMMAND: dotnet test --filter [TestClassName]
TEST CLASS: [full path to the test file]
EXPECTED RESULT: [what a successful run looks like]
```

**Example:**

```
TESTS:
VALIDATION COMMAND: dotnet test --filter RoleAssignmentServiceTests
TEST CLASS: tests/ECC.API.Tests/Services/Identity/RoleAssignmentServiceTests.cs
EXPECTED RESULT: All tests pass green with zero failures. Expected test count: 12.
```

---

## Complete Micro-Prompt Example

Below is a complete, production-quality micro-prompt demonstrating all six sections working together.

```
CONTEXT:
MODULE: Identity
FEATURE: Role Assignment — enables module administrators to assign roles to users within their module scope
EXISTING FILES:
  - src/ECC.API/DTOs/Identity/AssignRoleRequestDto.cs — request DTO with FluentValidation
  - src/ECC.API/DTOs/Identity/RoleAssignmentResult.cs — response record
  - src/ECC.API/Repositories/Identity/ISecurityUserRepository.cs — user lookup interface
  - src/ECC.API/Repositories/Identity/ISecurityUserRoleRepository.cs — role assignment CRUD
  - src/ECC.API/Repositories/Identity/ISecurityRolePermissionRepository.cs — permission lookup
  - tests/ECC.API.Tests/Services/Identity/RoleAssignmentServiceTests.cs — 12 tests, all failing
THREE-FILE RULE: Open in VS Code tabs:
  1. src/ECC.API/Examples/example-service.cs
  2. src/ECC.API/Services/Identity/UserResolutionService.cs
  3. src/ECC.API/Services/Identity/IRoleAssignmentService.cs

FILE:
CREATE: src/ECC.API/Services/Identity/RoleAssignmentService.cs
NAMESPACE: ECC.API.Services.Identity
IMPLEMENTS: IRoleAssignmentService

TASK:
Implement the AssignRoleAsync method on RoleAssignmentService.

The method accepts an AssignRoleRequestDto and performs:
1. Resolve target user by EntraObjectId — throw IDENTITY_NOT_FOUND if not found.
2. Resolve assigning user by AssignedByEntraObjectId — throw IDENTITY_NOT_FOUND if not found.
3. Retrieve assigning user's role permissions for the target module.
4. Verify authority — throw INSUFFICIENT_AUTHORITY if insufficient. Guard: Admin cannot assign Admin.
5. Check for existing active assignment — throw ROLE_ALREADY_ACTIVE if found.
6. Create new role assignment record.
7. Dispatch RoleAssignedEvent via IEventDispatcher.
8. Return RoleAssignmentResult with assignmentId, roleCode, and timestamp.

CONSTRAINTS:
- RULE-SVC-001: All dependencies injected via constructor interfaces.
- RULE-SVC-002: No HttpContext or HttpRequest imports.
- RULE-SVC-003: Exceptions as AppException only (IDENTITY_NOT_FOUND, INSUFFICIENT_AUTHORITY, ROLE_ALREADY_ACTIVE, DATABASE_ERROR).
- RULE-SVC-004: IEventDispatcher.Dispatch after every successful state change.
- RULE-SVC-005: async/await throughout. Zero .Result or .Wait().
- RULE-SEC-001: Privilege escalation guard — Admin cannot assign Admin. Only Global Admin can.
- RULE-SEC-002: No PII in log statements.
- RULE-HDR-001: PROMPT-ID header block after namespace declaration.

ACCEPTANCE:
- [ ] Target user resolved; IDENTITY_NOT_FOUND on missing.
- [ ] Assigning user resolved; IDENTITY_NOT_FOUND on missing.
- [ ] Authority validated; INSUFFICIENT_AUTHORITY on insufficient.
- [ ] Duplicate detected; ROLE_ALREADY_ACTIVE on conflict.
- [ ] Assignment created on success.
- [ ] RoleAssignedEvent dispatched after successful assignment.
- [ ] Privilege escalation guard enforced.
- [ ] PROMPT-ID header present and populated.

TESTS:
VALIDATION COMMAND: dotnet test --filter RoleAssignmentServiceTests
TEST CLASS: tests/ECC.API.Tests/Services/Identity/RoleAssignmentServiceTests.cs
EXPECTED RESULT: All 12 tests pass green with zero failures.
```

---

## How Prompt Quality Affects Copilot Output

The relationship between prompt quality and output quality is not linear — it is exponential. A prompt that is 80% complete produces code that is maybe 50% correct (requiring significant manual editing). A prompt that is 100% complete produces code that is 95%+ correct (requiring only minor adjustments). The last 20% of prompt effort eliminates 90% of the manual correction work.

The most common prompt quality failures are: missing EXISTING FILES (Copilot cannot see what already exists), missing CONSTRAINTS (Copilot follows general rules but misses task-specific requirements), and vague TASK descriptions (Copilot fills in the ambiguity with generic patterns that do not match ECC conventions).

Invest the effort in making each section precise and complete. The three minutes you spend on a high-quality prompt save thirty minutes of manual code correction after generation.
