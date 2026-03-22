namespace ECC.Shared.Events;

/// <summary>
/// Dispatches domain events after state-changing operations.
/// Every service that modifies data (role assignment, user provisioning,
/// permission changes) MUST call Dispatch after the successful operation.
///
/// This interface feeds the Audit_Action_Log table. Missing Dispatch calls
/// mean missing audit records, which breaks ECC's governance contract.
///
/// In unit tests, this interface is mocked via Moq and verified with:
///   _mockEventDispatcher.Verify(d => d.Dispatch(It.IsAny<T>()), Times.Once());
/// </summary>
public interface IEventDispatcher
{
    /// <summary>
    /// Dispatches a domain event to the audit pipeline.
    /// </summary>
    /// <typeparam name="T">The event type (e.g., RoleAssignedEvent, UserResolvedEvent).</typeparam>
    /// <param name="domainEvent">The event payload containing the operation details.</param>
    Task Dispatch<T>(T domainEvent) where T : class;
}

/// <summary>Base class for all ECC domain events with common audit fields.</summary>
public abstract class DomainEvent
{
    /// <summary>UTC timestamp when the event occurred.</summary>
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>Dispatched after a successful user identity resolution.</summary>
public class UserResolvedEvent : DomainEvent
{
    public int UserId { get; set; }
    public int ModuleCount { get; set; }
}

/// <summary>Dispatched after a successful role assignment.</summary>
public class RoleAssignedEvent : DomainEvent
{
    public string EntraObjectId { get; set; } = string.Empty;
    public string SolutionCode { get; set; } = string.Empty;
    public string ModuleCode { get; set; } = string.Empty;
    public string RoleCode { get; set; } = string.Empty;
    public string AssignedByEntraObjectId { get; set; } = string.Empty;
}

/// <summary>Dispatched after a role is revoked (deactivated).</summary>
public class RoleRevokedEvent : DomainEvent
{
    public string EntraObjectId { get; set; } = string.Empty;
    public string SolutionCode { get; set; } = string.Empty;
    public string ModuleCode { get; set; } = string.Empty;
    public string RoleCode { get; set; } = string.Empty;
    public string RevokedByEntraObjectId { get; set; } = string.Empty;
    public string RevocationReason { get; set; } = string.Empty;
}
