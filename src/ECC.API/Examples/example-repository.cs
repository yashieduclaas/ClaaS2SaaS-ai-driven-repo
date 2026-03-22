// ============================================================
// CANONICAL EXAMPLE — ECC Repository Layer Pattern
// This file is the reference implementation for all ECC repositories.
// Open this file in a VS Code tab before generating any new repository.
// DO NOT MODIFY without Engineering Lead approval.
// ============================================================

using System.Data;
using ECC.API.DTOs.Identity;
using ECC.Shared.Errors;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace ECC.API.Repositories.Identity;

/// <summary>
/// Provides data access to the Security_User table in SQL Server.
/// Repositories handle ALL SQL Server access and NOTHING else.
/// No business logic. No event dispatch. No cross-module imports.
/// </summary>
public class SecurityUserRepository : ISecurityUserRepository
{
    // Connection string injected via configuration — never hardcoded.
    private readonly string _connectionString;

    public SecurityUserRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("EccDatabase")
            ?? throw new AppException("DATABASE_ERROR", "Database connection string is not configured.");
    }

    /// <summary>
    /// Retrieves a user record by their Entra Object ID.
    /// </summary>
    /// <param name="entraObjectId">The user's stable Entra Object ID.</param>
    /// <returns>The SecurityUser domain object, or null if no matching record exists.</returns>
    /// <exception cref="AppException">Thrown with DATABASE_ERROR if a SQL error occurs.</exception>
    public async Task<SecurityUser?> GetByEntraObjectIdAsync(string entraObjectId)
    {
        try
        {
            // Step 1: Open a connection. Use 'await using' for deterministic disposal.
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            // Step 2: Create the command with a parameterized query.
            // CRITICAL: SqlCommand.Parameters ONLY. Zero string interpolation.
            // Zero string concatenation with variable values. This is the single
            // most important security rule in the repository layer.
            await using var command = new SqlCommand(
                "SELECT Id, EntraObjectId, EntraEmail, DisplayName, " +
                "OrganizationalRole, ManagerEntraObjectId, IsActive, " +
                "LastLoginDate, CreatedDate " +
                "FROM Security_User " +
                "WHERE EntraObjectId = @EntraObjectId",
                connection);

            // Step 3: Add parameters. Every variable value goes through Parameters.
            // The '+' operator above joins LITERAL string segments for readability —
            // it never joins variable values into the SQL string.
            command.Parameters.AddWithValue("@EntraObjectId", entraObjectId);

            // Step 4: Execute and read results.
            await using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                // Returning null is correct here — the service layer decides whether
                // a missing user is an error (it throws IDENTITY_NOT_FOUND).
                // The repository does not make that decision.
                return null;
            }

            // Step 5: Map from SqlDataReader to domain object.
            // Always use GetOrdinal("ColumnName") — never integer indices.
            // Ordinal-by-name is self-documenting and resilient to column reordering.
            return MapToSecurityUser(reader);
        }
        catch (SqlException ex)
        {
            // Step 6: Catch SqlException and rethrow as AppException.
            // Raw SQL exceptions must never propagate to the service layer.
            // Log the SQL error number (not the message — it may contain PII or schema info).
            throw new AppException(
                "DATABASE_ERROR",
                $"Failed to retrieve user record. SQL Error Number: {ex.Number}",
                ex);
        }
    }

    /// <summary>
    /// Updates the user's last login date to the current UTC time.
    /// </summary>
    /// <param name="userId">The internal user ID (not the Entra Object ID).</param>
    /// <exception cref="AppException">Thrown with DATABASE_ERROR if a SQL error occurs.</exception>
    public async Task UpdateLastLoginDateAsync(int userId)
    {
        try
        {
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = new SqlCommand(
                "UPDATE Security_User " +
                "SET LastLoginDate = @LastLoginDate " +
                "WHERE Id = @UserId",
                connection);

            command.Parameters.AddWithValue("@LastLoginDate", DateTimeOffset.UtcNow);
            command.Parameters.AddWithValue("@UserId", userId);

            var rowsAffected = await command.ExecuteNonQueryAsync();

            if (rowsAffected == 0)
            {
                throw new AppException(
                    "IDENTITY_NOT_FOUND",
                    "No user record found for the provided ID.");
            }
        }
        catch (SqlException ex)
        {
            throw new AppException(
                "DATABASE_ERROR",
                $"Failed to update last login date. SQL Error Number: {ex.Number}",
                ex);
        }
    }

    /// <summary>
    /// Maps a SqlDataReader row to a SecurityUser domain object.
    /// This private method centralizes the mapping logic so it is consistent
    /// across all query methods in this repository.
    /// </summary>
    private static SecurityUser MapToSecurityUser(SqlDataReader reader)
    {
        return new SecurityUser
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            EntraObjectId = reader.GetString(reader.GetOrdinal("EntraObjectId")),
            EntraEmail = reader.GetString(reader.GetOrdinal("EntraEmail")),
            DisplayName = reader.GetString(reader.GetOrdinal("DisplayName")),
            OrganizationalRole = reader.IsDBNull(reader.GetOrdinal("OrganizationalRole"))
                ? null
                : reader.GetString(reader.GetOrdinal("OrganizationalRole")),
            ManagerEntraObjectId = reader.IsDBNull(reader.GetOrdinal("ManagerEntraObjectId"))
                ? null
                : reader.GetString(reader.GetOrdinal("ManagerEntraObjectId")),
            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
            LastLoginDate = reader.IsDBNull(reader.GetOrdinal("LastLoginDate"))
                ? null
                : reader.GetDateTimeOffset(reader.GetOrdinal("LastLoginDate")),
            CreatedDate = reader.GetDateTimeOffset(reader.GetOrdinal("CreatedDate"))
        };
    }
}
