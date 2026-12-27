using System.ComponentModel.DataAnnotations;

namespace DotnetCrm.DTOs;

/// <summary>
/// Request payload for updating an existing company.
/// </summary>
public sealed record UpdateCompanyRequest
{
    [Required(ErrorMessage = "Company name is required.")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Company name must be between 1 and 200 characters.")]
    public required string Name { get; init; }

    [StringLength(100, ErrorMessage = "Industry must not exceed 100 characters.")]
    public string? Industry { get; init; }

    [EmailAddress(ErrorMessage = "Email must be a valid email address.")]
    [StringLength(255, ErrorMessage = "Email must not exceed 255 characters.")]
    public string? Email { get; init; }

    [Phone(ErrorMessage = "Phone must be a valid phone number.")]
    [StringLength(30, ErrorMessage = "Phone must not exceed 30 characters.")]
    public string? Phone { get; init; }

    [Url(ErrorMessage = "Website must be a valid URL.")]
    [StringLength(255, ErrorMessage = "Website must not exceed 255 characters.")]
    public string? Website { get; init; }

    public string? Address { get; init; }
}
