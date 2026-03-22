// ============================================================
// CANONICAL EXAMPLE — ECC React Component Pattern
// This file demonstrates how every ECC React component should be
// structured: typed props, service module calls, permission-based
// rendering, loading/error states, and useCallback/useMemo usage.
// Open this file in a VS Code tab before generating any new component.
// DO NOT MODIFY without Engineering Lead approval.
// ============================================================

import React, { useState, useEffect, useCallback, useMemo } from 'react';
import { getUserPermissionProfile } from '../services/identityService';
import { PermissionProfile, AuthorizedModule } from '../types/identity';
import { LoadingSpinner } from '../components/LoadingSpinner';
import { ErrorDisplay } from '../components/ErrorDisplay';
import { AccessRequestPrompt } from '../components/AccessRequestPrompt';

// ---------------------------------------------------------------
// PROPS INTERFACE — Named with [ComponentName]Props convention.
// All props are typed with named interfaces. Never use 'any'.
// Never use inline object types. Export for testing and composition.
// ---------------------------------------------------------------
export interface ModuleDiscoveryDashboardProps {
  /** Optional callback invoked when the user selects a module. */
  onModuleSelected?: (moduleCode: string) => void;
}

// ---------------------------------------------------------------
// COMPONENT — Functional with hooks only. No class components.
// ---------------------------------------------------------------
/**
 * The Module Discovery Dashboard is the main landing page for authenticated
 * ECC users. It displays only the modules the user is authorized to access.
 * Unauthorized modules are NOT rendered — no hidden elements, no disabled
 * states, no CSS display:none. If the user has no authorized modules,
 * the AccessRequestPrompt is shown instead.
 */
const ModuleDiscoveryDashboard: React.FC<ModuleDiscoveryDashboardProps> = ({
  onModuleSelected,
}) => {
  // ---------------------------------------------------------------
  // STATE — Three states for every async operation: loading, error, data.
  // ---------------------------------------------------------------
  const [permissionProfile, setPermissionProfile] = useState<PermissionProfile | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);

  // ---------------------------------------------------------------
  // DATA FETCHING — All API calls go through service modules.
  // Components NEVER call fetch() or axios directly.
  // ---------------------------------------------------------------
  useEffect(() => {
    const loadProfile = async () => {
      try {
        setIsLoading(true);
        setError(null);

        // Call the service module — it handles token acquisition,
        // header attachment, and response typing internally.
        const profile = await getUserPermissionProfile();
        setPermissionProfile(profile);
      } catch (err) {
        // Display a user-friendly message. The service module throws
        // typed ApiError instances with structured error information.
        setError(
          err instanceof Error
            ? err.message
            : 'Failed to load your permission profile. Please try again.'
        );
      } finally {
        setIsLoading(false);
      }
    };

    loadProfile();
  }, []); // Empty dependency array — fetch once on mount.

  // ---------------------------------------------------------------
  // MEMOIZED COMPUTATION — Expensive operations wrapped in useMemo.
  // Sorting the module list is done once per profile change, not per render.
  // ---------------------------------------------------------------
  const sortedModules = useMemo(() => {
    if (!permissionProfile) return [];
    return [...permissionProfile.authorizedModules].sort((a, b) =>
      a.moduleName.localeCompare(b.moduleName)
    );
  }, [permissionProfile]);

  // ---------------------------------------------------------------
  // CALLBACKS — Every function passed to child components is wrapped
  // in useCallback to prevent unnecessary child re-renders.
  // ---------------------------------------------------------------
  const handleModuleClick = useCallback(
    (moduleCode: string) => {
      onModuleSelected?.(moduleCode);
    },
    [onModuleSelected]
  );

  // ---------------------------------------------------------------
  // RENDER — Three states: loading, error, and success.
  // NEVER render partial or stale data while loading.
  // ---------------------------------------------------------------

  // Loading state — completely replaces the content area.
  if (isLoading) {
    return <LoadingSpinner message="Loading your modules..." />;
  }

  // Error state — display the error with a retry option.
  if (error) {
    return <ErrorDisplay message={error} />;
  }

  // No authorized modules — show the access request prompt.
  // This is the correct zero-trust default for new/unprovisioned users.
  if (!permissionProfile || sortedModules.length === 0) {
    return <AccessRequestPrompt />;
  }

  // Success state — render ONLY authorized modules.
  // Unauthorized modules do not exist in the DOM.
  return (
    <div className="module-discovery-dashboard">
      <h1>Enterprise Control Center</h1>
      <p>Welcome, {permissionProfile.displayName}. Select a module to continue.</p>

      <div className="module-grid">
        {sortedModules.map((module) => (
          <ModuleCard
            key={`${module.solutionCode}-${module.moduleCode}`}
            module={module}
            onModuleClick={handleModuleClick}
          />
        ))}
      </div>
    </div>
  );
};

// ---------------------------------------------------------------
// CHILD COMPONENT — Receives data via typed props, not via context
// or direct service calls. Uses permission flags for conditional
// rendering (never role name string comparison).
// ---------------------------------------------------------------

interface ModuleCardProps {
  module: AuthorizedModule;
  onModuleClick: (moduleCode: string) => void;
}

const ModuleCard: React.FC<ModuleCardProps> = ({ module, onModuleClick }) => {
  // Use permission flags from the profile, not role name strings.
  // ✅ CORRECT: module.permissions.canCreate
  // ❌ WRONG: module.roleName === 'Admin'
  const accessLevel = module.permissions.hasFullModuleAccess
    ? 'Full Access'
    : module.permissions.canCreate
      ? 'Contributor'
      : 'View Only';

  const handleClick = useCallback(() => {
    onModuleClick(module.moduleCode);
  }, [module.moduleCode, onModuleClick]);

  return (
    <div className="module-card" onClick={handleClick} role="button" tabIndex={0}>
      <h3>{module.moduleName}</h3>
      <span className="module-solution">{module.solutionCode}</span>
      <span className="module-role">{module.roleName}</span>
      <span className="module-access-level">{accessLevel}</span>
    </div>
  );
};

export default ModuleDiscoveryDashboard;
