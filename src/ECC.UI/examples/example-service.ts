// ============================================================
// CANONICAL EXAMPLE — ECC React Service Module Pattern
// This file demonstrates how ALL API calls are structured in
// the ECC frontend. Components NEVER call fetch() directly —
// they call functions from service modules like this one.
// Open this file in a VS Code tab before generating any new service module.
// DO NOT MODIFY without Engineering Lead approval.
// ============================================================

import { msalInstance } from '../auth/msalConfig';
import {
  PermissionProfile,
  AuthorizedModule,
} from '../types/identity';

// ---------------------------------------------------------------
// API ERROR TYPE — Typed error that components can catch and display.
// Carries the HTTP status code and the ECC standard error envelope.
// ---------------------------------------------------------------
export class ApiError extends Error {
  public readonly statusCode: number;
  public readonly errorCode: string;

  constructor(statusCode: number, errorCode: string, message: string) {
    super(message);
    this.name = 'ApiError';
    this.statusCode = statusCode;
    this.errorCode = errorCode;
  }
}

// ---------------------------------------------------------------
// API RESPONSE ENVELOPE — Matches the backend's standard response format.
// { success: bool, data: T | null, error: { code, message } | null }
// ---------------------------------------------------------------
interface ApiResponse<T> {
  success: boolean;
  data: T | null;
  error: {
    code: string;
    message: string;
  } | null;
}

// ---------------------------------------------------------------
// AUTH HEADER HELPER — Centralized token acquisition.
// Uses MSAL's acquireTokenSilent with automatic fallback.
// This function is NEVER called from components — only from
// the service functions below.
// ---------------------------------------------------------------
const getAuthHeaders = async (): Promise<HeadersInit> => {
  const accounts = msalInstance.getAllAccounts();

  if (accounts.length === 0) {
    // No authenticated account — redirect to login.
    // This should not happen if the MSAL auth wrapper is configured correctly,
    // but we handle it explicitly rather than failing silently.
    throw new ApiError(401, 'AUTH_ERROR', 'No authenticated account found. Please sign in.');
  }

  try {
    // Attempt silent token acquisition — uses cached/refresh tokens.
    const response = await msalInstance.acquireTokenSilent({
      scopes: ['api://ecc-api/.default'],
      account: accounts[0],
    });

    return {
      'Content-Type': 'application/json',
      Authorization: `Bearer ${response.accessToken}`,
    };
  } catch {
    // Silent acquisition failed — redirect to interactive login.
    // This happens when the refresh token has expired.
    await msalInstance.acquireTokenRedirect({
      scopes: ['api://ecc-api/.default'],
    });
    // The redirect will navigate away from the current page.
    // This throw is a safeguard — it should not be reached.
    throw new ApiError(401, 'AUTH_ERROR', 'Re-authentication required.');
  }
};

// ---------------------------------------------------------------
// RESPONSE HANDLER — Parses the standard API envelope and throws
// ApiError on failure. Used by every service function below.
// ---------------------------------------------------------------
const handleResponse = async <T>(response: Response): Promise<T> => {
  const body: ApiResponse<T> = await response.json();

  if (!response.ok || !body.success) {
    throw new ApiError(
      response.status,
      body.error?.code ?? 'UNKNOWN_ERROR',
      body.error?.message ?? 'An unexpected error occurred.'
    );
  }

  if (body.data === null) {
    throw new ApiError(
      response.status,
      'NULL_RESPONSE',
      'The server returned a successful response with no data.'
    );
  }

  return body.data;
};

// ---------------------------------------------------------------
// SERVICE FUNCTIONS — One function per API endpoint.
// Each function: acquires auth headers → calls fetch → handles response.
// Components call these functions; they never construct URLs or headers.
// ---------------------------------------------------------------

/**
 * Retrieves the authenticated user's complete permission profile,
 * including all authorized modules and their permission flags.
 * This is the primary data source for the Module Discovery Dashboard.
 */
export const getUserPermissionProfile = async (): Promise<PermissionProfile> => {
  const headers = await getAuthHeaders();

  const response = await fetch('/api/identity/profile', {
    method: 'GET',
    headers,
  });

  return handleResponse<PermissionProfile>(response);
};

/**
 * Retrieves the list of modules the authenticated user is authorized to access.
 * Returns only module metadata — use getUserPermissionProfile for full permissions.
 */
export const getAuthorizedModules = async (): Promise<AuthorizedModule[]> => {
  const headers = await getAuthHeaders();

  const response = await fetch('/api/identity/modules', {
    method: 'GET',
    headers,
  });

  return handleResponse<AuthorizedModule[]>(response);
};

/**
 * Assigns a role to a user within a specific solution and module.
 * Only callable by users with Admin or Global Admin authority.
 *
 * @param request The role assignment details (target user, module, role).
 * @returns The assignment result with the new assignment ID and timestamp.
 * @throws ApiError with INSUFFICIENT_AUTHORITY if the caller lacks permission.
 * @throws ApiError with ROLE_ALREADY_ACTIVE if the target user already has the role.
 */
export const assignRole = async (request: {
  entraObjectId: string;
  solutionCode: string;
  moduleCode: string;
  roleCode: string;
  assignmentReason: string;
}): Promise<{ assignmentId: number; roleCode: string; assignedAt: string }> => {
  const headers = await getAuthHeaders();

  const response = await fetch('/api/identity/assign-role', {
    method: 'POST',
    headers,
    body: JSON.stringify(request),
  });

  return handleResponse(response);
};
