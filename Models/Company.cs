namespace DotnetCrm.Models;

/// <summary>
/// Represents a company entity in the CRM system.
/// </summary>
public sealed class Company
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    public string? Industry { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? Website { get; set; }

    public string? Address { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }
}
