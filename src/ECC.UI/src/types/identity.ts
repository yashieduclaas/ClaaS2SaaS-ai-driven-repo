// ============================================================
// ECC Frontend Type Definitions — Identity Domain
// These interfaces are the frontend's contract with the backend API.
// They mirror the backend DTOs and are used by every component that
// renders user identity, permission, or module data.
//
// RULES:
//   - All interfaces use the [EntityName] naming convention
//   - Component props use [ComponentName]Props convention (defined in component files)
//   - Never use 'any' — if a type is missing, define it here first
//   - Never use 'type' aliases for object shapes — use 'interface'
// ============================================================

/**
 * The authenticated user's complete permission profile.
 * Returned by the /api/identity/profile endpoint.
 * This is the primary data structure that drives the entire frontend
 * rendering decision tree — what modules to show, what actions to enable.
 */
export interface PermissionProfile {
  entraObjectId: string;
  displayName: string;
  isActive: boolean;
  authorizedModules: AuthorizedModule[];
}

/**
 * A single module that the user is authorized to access,
 * including the role they hold and the permission flags for that role.
 */
export interface AuthorizedModule {
  solutionCode: string;
  moduleCode: string;
  moduleName: string;
  solutionName: string;
  roleCode: string;
  roleName: string;
  permissions: ModulePermissions;
  moduleUrl: string;
  moduleDescription: string;
}

/**
 * Boolean permission flags for a user's role within a specific module.
 * Components use these flags for rendering decisions — never compare
 * role name strings (e.g., roleName === 'Admin' is WRONG).
 *
 * ✅ CORRECT: module.permissions.canCreate
 * ❌ WRONG:   module.roleName === 'Contributor'
 */
export interface ModulePermissions {
  canCreate: boolean;
  canRead: boolean;
  canUpdate: boolean;
  canDelete: boolean;
  canViewAllUserData: boolean;
  hasFullModuleAccess: boolean;
  hasFullPlatformAccess: boolean;
}

/**
 * Request payload for assigning a role to a user.
 * Used by the Admin role assignment form.
 */
export interface AssignRoleRequest {
  entraObjectId: string;
  solutionCode: string;
  moduleCode: string;
  roleCode: string;
  assignmentReason: string;
}

/**
 * Response from a successful role assignment operation.
 */
export interface RoleAssignmentResult {
  assignmentId: number;
  roleCode: string;
  solutionCode: string;
  moduleCode: string;
  assignedAt: string;
}

/**
 * A user record as returned by the admin user management endpoints.
 */
export interface UserRecord {
  id: number;
  entraObjectId: string;
  entraEmail: string;
  displayName: string;
  organizationalRole: string | null;
  isActive: boolean;
  lastLoginDate: string | null;
  createdDate: string;
}

/**
 * The standard ECC API error envelope.
 * All API error responses follow this structure.
 */
export interface ApiErrorResponse {
  success: false;
  data: null;
  error: {
    code: string;
    message: string;
  };
}
