using ECC.API.DTOs.Identity;

namespace ECC.API.Services.Identity;

/// <summary>
/// Resolves user identity and builds the user's security profile.
/// Injected into controllers via DI — controllers never instantiate services directly.
/// </summary>
public interface IUserResolutionService
{
    /// <summary>
    /// Resolves a user's complete security profile by their Entra Object ID.
    /// </summary>
    /// <param name="entraObjectId">The user's stable Entra Object ID from JWT claims.</param>
    /// <returns>The user's security profile including all role assignments and permissions.</returns>
    /// <exception cref="AppException">IDENTITY_NOT_FOUND if the user does not exist or is deactivated.</exception>
    Task<UserSecurityProfileDto> ResolveUserAsync(string entraObjectId);

    /// <summary>
    /// Assigns a role to a user within a specific solution and module.
    /// </summary>
    /// <param name="request">The role assignment request details.</param>
    /// <returns>The assignment result with ID, role code, and timestamp.</returns>
    /// <exception cref="AppException">IDENTITY_NOT_FOUND, INSUFFICIENT_AUTHORITY, ROLE_ALREADY_ACTIVE.</exception>
    Task<RoleAssignmentResultDto> AssignRoleAsync(AssignRoleRequestDto request);
}
