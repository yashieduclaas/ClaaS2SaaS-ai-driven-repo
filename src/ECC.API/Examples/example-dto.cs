// ============================================================
// CANONICAL EXAMPLE — ECC DTO Layer Pattern
// This file demonstrates both patterns:
//   - Request DTO (class with FluentValidation validator co-located)
//   - Response DTO (immutable record)
// Open this file in a VS Code tab before generating any new DTO.
// DO NOT MODIFY without Engineering Lead approval.
// ============================================================

using FluentValidation;

namespace ECC.API.DTOs.Identity;

// ---------------------------------------------------------------
// REQUEST DTO — Class with FluentValidation
// Request DTOs use 'class' because they carry mutable input data
// from the HTTP request body. Every request DTO MUST have a
// co-located FluentValidation AbstractValidator in the same file.
// ---------------------------------------------------------------

/// <summary>
/// Request payload for assigning a role to a user within a specific
/// solution and module. All fields are validated by the co-located
/// <see cref="AssignRoleRequestDtoValidator"/> before the controller
/// action executes.
/// </summary>
public class AssignRoleRequestDto
{
    /// <summary>The target user's Entra Object ID (stable, unique identity anchor).</summary>
    public string EntraObjectId { get; set; } = string.Empty;

    /// <summary>The solution code (e.g., "AIW", "ADC") identifying the application group.</summary>
    public string SolutionCode { get; set; } = string.Empty;

    /// <summary>The module code (e.g., "CLM", "CMD") identifying the specific module.</summary>
    public string ModuleCode { get; set; } = string.Empty;

    /// <summary>The role code to assign (e.g., "VIEWER", "CONTRIBUTOR", "ADMIN").</summary>
    public string RoleCode { get; set; } = string.Empty;

    /// <summary>
    /// The Entra Object ID of the user performing the assignment.
    /// Populated by the controller from the JWT claims — not submitted by the client.
    /// </summary>
    public string AssignedByEntraObjectId { get; set; } = string.Empty;

    /// <summary>
    /// The business reason for this role assignment. Required for audit trail compliance.
    /// </summary>
    public string AssignmentReason { get; set; } = string.Empty;
}

/// <summary>
/// Validates <see cref="AssignRoleRequestDto"/> fields.
/// This validator is registered in the DI pipeline and executes automatically
/// before the controller action. If validation fails, the pipeline returns
/// a 400 response with the validation errors — the controller action never executes.
/// </summary>
public class AssignRoleRequestDtoValidator : AbstractValidator<AssignRoleRequestDto>
{
    // Valid role codes defined in the ECC standard role model.
    // If a module adds custom roles, extend this list via configuration.
    private static readonly string[] ValidRoleCodes =
        { "VIEWER", "CONTRIBUTOR", "COLLABORATOR", "ADMIN", "GLOBAL_ADMIN" };

    public AssignRoleRequestDtoValidator()
    {
        RuleFor(x => x.EntraObjectId)
            .NotEmpty()
            .WithMessage("Entra Object ID of the target user is required.")
            .WithErrorCode("VALIDATION_FAILED");

        RuleFor(x => x.SolutionCode)
            .NotEmpty()
            .WithMessage("Solution code is required.")
            .MaximumLength(10)
            .WithMessage("Solution code must not exceed 10 characters.")
            .WithErrorCode("VALIDATION_FAILED");

        RuleFor(x => x.ModuleCode)
            .NotEmpty()
            .WithMessage("Module code is required.")
            .MaximumLength(10)
            .WithMessage("Module code must not exceed 10 characters.")
            .WithErrorCode("VALIDATION_FAILED");

        RuleFor(x => x.RoleCode)
            .NotEmpty()
            .WithMessage("Role code is required.")
            .Must(code => ValidRoleCodes.Contains(code))
            .WithMessage("Role code must be one of: VIEWER, CONTRIBUTOR, COLLABORATOR, ADMIN, GLOBAL_ADMIN.")
            .WithErrorCode("VALIDATION_FAILED");

        RuleFor(x => x.AssignmentReason)
            .NotEmpty()
            .WithMessage("Assignment reason is required for the audit trail.")
            .MaximumLength(500)
            .WithMessage("Assignment reason must not exceed 500 characters.")
            .WithErrorCode("VALIDATION_FAILED");
    }
}

// ---------------------------------------------------------------
// RESPONSE DTOs — Immutable Records
// Response DTOs use 'record' because they carry immutable output
// data. Records are value-equal and self-documenting. They do not
// need validators because they are constructed by the service layer,
// not received from external input.
// ---------------------------------------------------------------

/// <summary>
/// The result of a successful role assignment operation.
/// </summary>
/// <param name="AssignmentId">The database-generated assignment record ID.</param>
/// <param name="RoleCode">The role code that was assigned.</param>
/// <param name="SolutionCode">The solution in which the role was assigned.</param>
/// <param name="ModuleCode">The module in which the role was assigned.</param>
/// <param name="AssignedAt">The UTC timestamp when the assignment was created.</param>
public record RoleAssignmentResultDto(
    int AssignmentId,
    string RoleCode,
    string SolutionCode,
    string ModuleCode,
    DateTimeOffset AssignedAt
);

/// <summary>
/// A user's complete security profile including all role assignments and permissions.
/// </summary>
/// <param name="EntraObjectId">The user's stable Entra identity anchor.</param>
/// <param name="DisplayName">The user's display name (for UI rendering only — never use as an identity key).</param>
/// <param name="IsActive">Whether the user account is currently active.</param>
/// <param name="RolePermissions">The user's role permissions across all assigned modules.</param>
public record UserSecurityProfileDto(
    string EntraObjectId,
    string DisplayName,
    bool IsActive,
    List<RolePermissionDto> RolePermissions
);

/// <summary>
/// A single role permission entry for one module.
/// </summary>
public record RolePermissionDto(
    string SolutionCode,
    string ModuleCode,
    string RoleCode,
    bool CanCreate,
    bool CanRead,
    bool CanUpdate,
    bool CanDelete,
    bool CanViewAllUserData,
    bool HasFullModuleAccess,
    bool HasFullPlatformAccess
);
