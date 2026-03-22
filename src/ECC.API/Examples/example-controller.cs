// ============================================================
// CANONICAL EXAMPLE — ECC Controller Layer Pattern
// This file is the reference implementation for all ECC controllers.
// Open this file in a VS Code tab before generating any new controller.
// DO NOT MODIFY without Engineering Lead approval.
// ============================================================

using ECC.API.DTOs.Identity;
using ECC.API.Services.Identity;
using ECC.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECC.API.Controllers.Identity;

/// <summary>
/// Handles identity resolution and user profile retrieval.
/// Controllers handle HTTP concerns ONLY — no business logic, no repository access.
/// Every protected action carries [Authorize]. Identity is extracted from JWT claims.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class IdentityController : ControllerBase
{
    // Controllers inject services, NEVER repositories.
    // If you find yourself wanting to inject a repository here, stop —
    // that logic belongs in the service layer.
    private readonly IUserResolutionService _userResolutionService;

    public IdentityController(IUserResolutionService userResolutionService)
    {
        _userResolutionService = userResolutionService;
    }

    /// <summary>
    /// Retrieves the authenticated user's security profile including all role
    /// assignments and permission flags across authorized modules.
    /// </summary>
    /// <returns>The user's complete security profile wrapped in the ECC standard envelope.</returns>
    [Authorize]  // NON-NEGOTIABLE: Every protected endpoint must have [Authorize].
    [HttpGet("profile")]
    public async Task<ActionResult<ApiResponse<UserSecurityProfileDto>>> GetProfile()
    {
        // Step 1: Extract the Entra Object ID from the validated JWT claims.
        // Microsoft.Identity.Web has already validated the token (signature, audience,
        // issuer, expiry) before this code executes. We only extract the identity claim.
        // NEVER parse the JWT manually — the middleware has already done this.
        var entraObjectId = User.FindFirst("oid")?.Value;

        if (string.IsNullOrEmpty(entraObjectId))
        {
            // This should not happen if [Authorize] and MSAL are configured correctly,
            // but we handle it explicitly rather than letting a NullReferenceException propagate.
            return Unauthorized(ApiResponse<UserSecurityProfileDto>.Fail(
                "AUTH_ERROR", "Unable to extract identity from token."));
        }

        // Step 2: Delegate to the service layer. The controller passes the Object ID
        // as a parameter — the service does not access HttpContext.
        try
        {
            var profile = await _userResolutionService.ResolveUserAsync(entraObjectId);

            // Step 3: Return success wrapped in the ECC standard envelope.
            // All API responses use this envelope: { success, data, error }
            return Ok(ApiResponse<UserSecurityProfileDto>.Ok(profile));
        }
        catch (AppException ex) when (ex.ErrorCode == "IDENTITY_NOT_FOUND")
        {
            return NotFound(ApiResponse<UserSecurityProfileDto>.Fail(
                ex.ErrorCode, ex.Message));
        }
    }

    /// <summary>
    /// Assigns a role to a user within a specific solution and module.
    /// Only users with sufficient authority (Admin or Global Admin) can assign roles.
    /// </summary>
    /// <param name="request">The role assignment request containing target user, role, and module details.</param>
    /// <returns>The assignment result wrapped in the ECC standard envelope.</returns>
    [Authorize]  // NON-NEGOTIABLE: [Authorize] on every protected action.
    [HttpPost("assign-role")]
    public async Task<ActionResult<ApiResponse<RoleAssignmentResultDto>>> AssignRole(
        [FromBody] AssignRoleRequestDto request)
    {
        // Extract the assigning user's Entra Object ID from JWT claims.
        var assignerObjectId = User.FindFirst("oid")?.Value;

        if (string.IsNullOrEmpty(assignerObjectId))
        {
            return Unauthorized(ApiResponse<RoleAssignmentResultDto>.Fail(
                "AUTH_ERROR", "Unable to extract identity from token."));
        }

        // Populate the assigner's identity into the request DTO.
        // The controller is the only layer that has access to the JWT claims.
        request.AssignedByEntraObjectId = assignerObjectId;

        try
        {
            var result = await _userResolutionService.AssignRoleAsync(request);
            return Ok(ApiResponse<RoleAssignmentResultDto>.Ok(result));
        }
        catch (AppException ex) when (ex.ErrorCode == "IDENTITY_NOT_FOUND")
        {
            return NotFound(ApiResponse<RoleAssignmentResultDto>.Fail(
                ex.ErrorCode, ex.Message));
        }
        catch (AppException ex) when (ex.ErrorCode == "INSUFFICIENT_AUTHORITY")
        {
            return StatusCode(403, ApiResponse<RoleAssignmentResultDto>.Fail(
                ex.ErrorCode, ex.Message));
        }
        catch (AppException ex) when (ex.ErrorCode == "ROLE_ALREADY_ACTIVE")
        {
            return Conflict(ApiResponse<RoleAssignmentResultDto>.Fail(
                ex.ErrorCode, ex.Message));
        }
        catch (AppException ex) when (ex.ErrorCode == "VALIDATION_FAILED")
        {
            return BadRequest(ApiResponse<RoleAssignmentResultDto>.Fail(
                ex.ErrorCode, ex.Message));
        }
    }
}
