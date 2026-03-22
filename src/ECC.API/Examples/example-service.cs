// ============================================================
// CANONICAL EXAMPLE — ECC Service Layer Pattern
// This file is the reference implementation for all ECC services.
// Open this file in a VS Code tab before generating any new service.
// DO NOT MODIFY without Engineering Lead approval.
// ============================================================

using ECC.API.DTOs.Identity;
using ECC.API.Repositories.Identity;
using ECC.Shared.Errors;
using ECC.Shared.Events;
using Microsoft.Extensions.Logging;

namespace ECC.API.Services.Identity;

/// <summary>
/// Resolves user identity from Entra Object ID and returns the user's
/// security profile within the ECC platform. This is the canonical example
/// of how every ECC service should be structured.
/// </summary>
public class UserResolutionService : IUserResolutionService
{
    // Dependencies are injected via constructor through their interfaces.
    // Never instantiate repository or service classes directly — this defeats
    // dependency injection and makes the service untestable with Moq.
    private readonly ISecurityUserRepository _securityUserRepository;
    private readonly ISecurityRolePermissionRepository _securityRolePermissionRepository;
    private readonly IEventDispatcher _eventDispatcher;
    private readonly ILogger<UserResolutionService> _logger;

    public UserResolutionService(
        ISecurityUserRepository securityUserRepository,
        ISecurityRolePermissionRepository securityRolePermissionRepository,
        IEventDispatcher eventDispatcher,
        ILogger<UserResolutionService> logger)
    {
        _securityUserRepository = securityUserRepository;
        _securityRolePermissionRepository = securityRolePermissionRepository;
        _eventDispatcher = eventDispatcher;
        _logger = logger;
    }

    /// <summary>
    /// Resolves a user's security profile by their Entra Object ID.
    /// </summary>
    /// <param name="entraObjectId">The user's Entra Object ID extracted from the JWT claims.</param>
    /// <returns>A UserSecurityProfile containing identity, roles, and permissions.</returns>
    /// <exception cref="AppException">
    /// Thrown with IDENTITY_NOT_FOUND if no user record matches the Entra Object ID.
    /// Thrown with DATABASE_ERROR if the repository encounters a SQL error.
    /// </exception>
    public async Task<UserSecurityProfileDto> ResolveUserAsync(string entraObjectId)
    {
        // Step 1: Look up the user record by Entra Object ID.
        // The Object ID is the stable, unique identity anchor — never use email or display name.
        var user = await _securityUserRepository.GetByEntraObjectIdAsync(entraObjectId);

        if (user is null)
        {
            // IDENTITY_NOT_FOUND is the correct error code for a missing user.
            // The controller layer maps this to HTTP 404.
            throw new AppException(
                "IDENTITY_NOT_FOUND",
                $"No user record found for the provided identity.");
        }

        // Step 2: Verify the user account is active.
        if (!user.IsActive)
        {
            throw new AppException(
                "IDENTITY_NOT_FOUND",
                "User account has been deactivated.");
        }

        // Step 3: Retrieve the user's role permissions across all assigned modules.
        var rolePermissions = await _securityRolePermissionRepository
            .GetPermissionsByUserIdAsync(user.Id);

        // Step 4: Build the security profile DTO.
        // Use records for immutable response DTOs — they are value-equal and self-documenting.
        var profile = new UserSecurityProfileDto(
            EntraObjectId: user.EntraObjectId,
            DisplayName: user.DisplayName,
            IsActive: user.IsActive,
            RolePermissions: rolePermissions.Select(rp => new RolePermissionDto(
                SolutionCode: rp.SolutionCode,
                ModuleCode: rp.ModuleCode,
                RoleCode: rp.RoleCode,
                CanCreate: rp.CanCreate,
                CanRead: rp.CanRead,
                CanUpdate: rp.CanUpdate,
                CanDelete: rp.CanDelete,
                CanViewAllUserData: rp.CanViewAllUserData,
                HasFullModuleAccess: rp.HasFullModuleAccess,
                HasFullPlatformAccess: rp.HasFullPlatformAccess
            )).ToList()
        );

        // Step 5: Dispatch the audit event AFTER the successful operation.
        // IEventDispatcher.Dispatch is mandatory after every state-changing or
        // security-significant operation. This feeds the Audit_Action_Log table.
        await _eventDispatcher.Dispatch(new UserResolvedEvent
        {
            UserId = user.Id,
            Timestamp = DateTimeOffset.UtcNow,
            ModuleCount = profile.RolePermissions.Count
        });

        // Log at Information level — NEVER include PII (email, Object ID, display name).
        // Use counts and correlation IDs, not user identifiers.
        _logger.LogInformation(
            "User resolved successfully. Modules authorized: {ModuleCount}",
            profile.RolePermissions.Count);

        return profile;
    }
}
