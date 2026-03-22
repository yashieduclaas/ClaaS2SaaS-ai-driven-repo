// ============================================================
// CANONICAL EXAMPLE — ECC xUnit Test Pattern
// This file demonstrates the complete testing structure for an
// ECC service class, including all seven required test categories.
// Open this file in a VS Code tab before generating any new test class.
// DO NOT MODIFY without Engineering Lead approval.
// ============================================================

using ECC.API.DTOs.Identity;
using ECC.API.Repositories.Identity;
using ECC.API.Services.Identity;
using ECC.Shared.Errors;
using ECC.Shared.Events;
using Moq;
using Xunit;

namespace ECC.API.Tests.Services.Identity;

/// <summary>
/// Tests for <see cref="UserResolutionService"/>.
/// Each test class targets exactly ONE service or repository class.
/// The test class name is always [TargetClass]Tests.
/// </summary>
public class UserResolutionServiceTests
{
    // ---------------------------------------------------------------
    // CONSTRUCTOR: Set up all mock dependencies and the SUT (System Under Test).
    // This runs before every [Fact] method, ensuring fresh mocks per test.
    // ---------------------------------------------------------------
    private readonly Mock<ISecurityUserRepository> _mockUserRepo;
    private readonly Mock<ISecurityRolePermissionRepository> _mockRolePermRepo;
    private readonly Mock<IEventDispatcher> _mockEventDispatcher;
    private readonly Mock<ILogger<UserResolutionService>> _mockLogger;
    private readonly UserResolutionService _sut;

    public UserResolutionServiceTests()
    {
        _mockUserRepo = new Mock<ISecurityUserRepository>();
        _mockRolePermRepo = new Mock<ISecurityRolePermissionRepository>();
        _mockEventDispatcher = new Mock<IEventDispatcher>();
        _mockLogger = new Mock<ILogger<UserResolutionService>>();

        // The SUT receives all mock .Object instances through its constructor.
        // This mirrors exactly how DI will wire the real service in production.
        _sut = new UserResolutionService(
            _mockUserRepo.Object,
            _mockRolePermRepo.Object,
            _mockEventDispatcher.Object,
            _mockLogger.Object);
    }

    // ---------------------------------------------------------------
    // CATEGORY A — Happy Path
    // Valid input, expected successful outcome, event dispatch verified.
    // ---------------------------------------------------------------

    [Fact]
    public async Task ResolveUser_ValidEntraObjectId_ReturnsSecurityProfile()
    {
        // Arrange
        var entraObjectId = "valid-entra-oid-12345";
        var expectedUser = new SecurityUser
        {
            Id = 1,
            EntraObjectId = entraObjectId,
            EntraEmail = "test@example.com",
            DisplayName = "Test User",
            IsActive = true
        };
        var expectedPermissions = new List<SecurityRolePermission>
        {
            new()
            {
                SolutionCode = "AIW",
                ModuleCode = "CLM",
                RoleCode = "CONTRIBUTOR",
                CanCreate = true,
                CanRead = true,
                CanUpdate = true,
                CanDelete = false,
                CanViewAllUserData = false,
                HasFullModuleAccess = false,
                HasFullPlatformAccess = false
            }
        };

        _mockUserRepo.Setup(r => r.GetByEntraObjectIdAsync(entraObjectId))
            .ReturnsAsync(expectedUser);
        _mockRolePermRepo.Setup(r => r.GetPermissionsByUserIdAsync(1))
            .ReturnsAsync(expectedPermissions);

        // Act
        var result = await _sut.ResolveUserAsync(entraObjectId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(entraObjectId, result.EntraObjectId);
        Assert.Single(result.RolePermissions);
        Assert.Equal("CONTRIBUTOR", result.RolePermissions[0].RoleCode);
    }

    [Fact]
    public async Task ResolveUser_ValidRequest_DispatchesUserResolvedEvent()
    {
        // Arrange
        var entraObjectId = "valid-entra-oid-12345";
        _mockUserRepo.Setup(r => r.GetByEntraObjectIdAsync(entraObjectId))
            .ReturnsAsync(new SecurityUser
            {
                Id = 1, EntraObjectId = entraObjectId,
                EntraEmail = "test@example.com", DisplayName = "Test User",
                IsActive = true
            });
        _mockRolePermRepo.Setup(r => r.GetPermissionsByUserIdAsync(1))
            .ReturnsAsync(new List<SecurityRolePermission>());

        // Act
        await _sut.ResolveUserAsync(entraObjectId);

        // Assert — verify IEventDispatcher.Dispatch was called exactly once
        // with the correct event type and payload.
        _mockEventDispatcher.Verify(
            d => d.Dispatch(It.Is<UserResolvedEvent>(
                e => e.UserId == 1)),
            Times.Once(),
            "IEventDispatcher.Dispatch must be called after successful user resolution.");
    }

    // ---------------------------------------------------------------
    // CATEGORY B — Validation Failures
    // Invalid input that should be rejected before business logic executes.
    // ---------------------------------------------------------------

    [Fact]
    public async Task ResolveUser_EmptyEntraObjectId_ThrowsValidationFailed()
    {
        // Arrange
        var emptyObjectId = string.Empty;

        // Act
        var act = () => _sut.ResolveUserAsync(emptyObjectId);

        // Assert
        var exception = await Assert.ThrowsAsync<AppException>(act);
        Assert.Equal("VALIDATION_FAILED", exception.ErrorCode);
    }

    // ---------------------------------------------------------------
    // CATEGORY C — Identity Not Found
    // The Entra Object ID does not match any user record.
    // ---------------------------------------------------------------

    [Fact]
    public async Task ResolveUser_UserNotFound_ThrowsIdentityNotFoundException()
    {
        // Arrange
        var unknownObjectId = "unknown-entra-oid";
        _mockUserRepo.Setup(r => r.GetByEntraObjectIdAsync(unknownObjectId))
            .ReturnsAsync((SecurityUser?)null);

        // Act
        var act = () => _sut.ResolveUserAsync(unknownObjectId);

        // Assert
        var exception = await Assert.ThrowsAsync<AppException>(act);
        Assert.Equal("IDENTITY_NOT_FOUND", exception.ErrorCode);
    }

    [Fact]
    public async Task ResolveUser_UserDeactivated_ThrowsIdentityNotFoundException()
    {
        // Arrange
        var deactivatedUser = new SecurityUser
        {
            Id = 2, EntraObjectId = "deactivated-oid",
            EntraEmail = "deactivated@example.com", DisplayName = "Deactivated User",
            IsActive = false  // Account has been deactivated
        };
        _mockUserRepo.Setup(r => r.GetByEntraObjectIdAsync("deactivated-oid"))
            .ReturnsAsync(deactivatedUser);

        // Act
        var act = () => _sut.ResolveUserAsync("deactivated-oid");

        // Assert
        var exception = await Assert.ThrowsAsync<AppException>(act);
        Assert.Equal("IDENTITY_NOT_FOUND", exception.ErrorCode);
    }

    // ---------------------------------------------------------------
    // CATEGORY D — Insufficient Authority
    // (Not applicable for user resolution — no authority check required.
    //  Included as a comment to show where it would go for services
    //  that do require authority validation, like role assignment.)
    // ---------------------------------------------------------------

    // ---------------------------------------------------------------
    // CATEGORY E — Conflict / Duplicate State
    // (Not applicable for user resolution — this is a read operation.
    //  Included as a comment for services that write data.)
    // ---------------------------------------------------------------

    // ---------------------------------------------------------------
    // CATEGORY F — Database Error
    // The repository throws an exception simulating a SQL failure.
    // ---------------------------------------------------------------

    [Fact]
    public async Task ResolveUser_DatabaseFailure_ThrowsDatabaseError()
    {
        // Arrange
        _mockUserRepo.Setup(r => r.GetByEntraObjectIdAsync(It.IsAny<string>()))
            .ThrowsAsync(new AppException("DATABASE_ERROR", "Simulated SQL failure."));

        // Act
        var act = () => _sut.ResolveUserAsync("any-oid");

        // Assert
        var exception = await Assert.ThrowsAsync<AppException>(act);
        Assert.Equal("DATABASE_ERROR", exception.ErrorCode);
    }

    // ---------------------------------------------------------------
    // CATEGORY G — Boundary and Edge Cases
    // ---------------------------------------------------------------

    [Fact]
    public async Task ResolveUser_UserWithNoRoleAssignments_ReturnsEmptyPermissionsList()
    {
        // Arrange — user exists but has no role assignments (new user, no modules authorized).
        var newUser = new SecurityUser
        {
            Id = 3, EntraObjectId = "new-user-oid",
            EntraEmail = "new@example.com", DisplayName = "New User",
            IsActive = true
        };
        _mockUserRepo.Setup(r => r.GetByEntraObjectIdAsync("new-user-oid"))
            .ReturnsAsync(newUser);
        _mockRolePermRepo.Setup(r => r.GetPermissionsByUserIdAsync(3))
            .ReturnsAsync(new List<SecurityRolePermission>());

        // Act
        var result = await _sut.ResolveUserAsync("new-user-oid");

        // Assert — the profile is returned but with zero authorized modules.
        Assert.NotNull(result);
        Assert.Empty(result.RolePermissions);
    }

    [Fact]
    public async Task ResolveUser_UserNotFound_DoesNotDispatchEvent()
    {
        // Arrange
        _mockUserRepo.Setup(r => r.GetByEntraObjectIdAsync(It.IsAny<string>()))
            .ReturnsAsync((SecurityUser?)null);

        // Act
        try { await _sut.ResolveUserAsync("missing-oid"); } catch { /* expected */ }

        // Assert — event dispatch should NOT happen on failure.
        _mockEventDispatcher.Verify(
            d => d.Dispatch(It.IsAny<UserResolvedEvent>()),
            Times.Never(),
            "IEventDispatcher.Dispatch must NOT be called when user resolution fails.");
    }
}
