namespace ECC.API.Repositories.Identity;

/// <summary>
/// Domain model representing a row in the Security_User table.
/// Repositories return this type; services consume it.
/// This is NOT a DTO — it is an internal domain object that never
/// crosses the API boundary. Controllers and clients never see this type.
/// </summary>
public class SecurityUser
{
    public int Id { get; set; }
    public string EntraObjectId { get; set; } = string.Empty;
    public string EntraEmail { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? OrganizationalRole { get; set; }
    public string? ManagerEntraObjectId { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset? LastLoginDate { get; set; }
    public DateTimeOffset CreatedDate { get; set; }
}

/// <summary>
/// Domain model representing a row in the Security_Role_Permission table.
/// </summary>
public class SecurityRolePermission
{
    public int Id { get; set; }
    public string SolutionCode { get; set; } = string.Empty;
    public string ModuleCode { get; set; } = string.Empty;
    public string RoleCode { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public bool CanCreate { get; set; }
    public bool CanRead { get; set; }
    public bool CanUpdate { get; set; }
    public bool CanDelete { get; set; }
    public bool CanViewAllUserData { get; set; }
    public bool HasFullModuleAccess { get; set; }
    public bool HasFullPlatformAccess { get; set; }
    public bool IsSystemRole { get; set; }
}

/// <summary>
/// Domain model representing a row in the Security_User_Role table.
/// </summary>
public class SecurityUserRole
{
    public int Id { get; set; }
    public string EntraEmail { get; set; } = string.Empty;
    public string SolutionCode { get; set; } = string.Empty;
    public string ModuleCode { get; set; } = string.Empty;
    public string RoleCode { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string AssignedBy { get; set; } = string.Empty;
    public string AssignmentReason { get; set; } = string.Empty;
    public DateTimeOffset AssignedDate { get; set; }
    public DateTimeOffset? DisabledDate { get; set; }
}

// ---------------------------------------------------------------
// REPOSITORY INTERFACES — Services inject these via constructor DI.
// Concrete implementations live in the same namespace.
// ---------------------------------------------------------------

/// <summary>Data access interface for the Security_User table.</summary>
public interface ISecurityUserRepository
{
    Task<SecurityUser?> GetByEntraObjectIdAsync(string entraObjectId);
    Task UpdateLastLoginDateAsync(int userId);
    Task<SecurityUser> CreateUserAsync(SecurityUser user);
}

/// <summary>Data access interface for the Security_Role_Permission table.</summary>
public interface ISecurityRolePermissionRepository
{
    Task<List<SecurityRolePermission>> GetPermissionsByUserIdAsync(int userId);
    Task<SecurityRolePermission?> GetByRoleCodeAsync(string roleCode, string solutionCode, string moduleCode);
}

/// <summary>Data access interface for the Security_User_Role table.</summary>
public interface ISecurityUserRoleRepository
{
    Task<SecurityUserRole?> GetActiveAssignmentAsync(string entraObjectId, string solutionCode, string moduleCode);
    Task<SecurityUserRole> CreateAssignmentAsync(SecurityUserRole assignment);
    Task DeactivateAssignmentAsync(int assignmentId, string reason);
}
