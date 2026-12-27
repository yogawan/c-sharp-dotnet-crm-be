using DotnetCrm.Data;
using DotnetCrm.DTOs;
using DotnetCrm.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DotnetCrm.Controllers;

/// <summary>
/// Manages CRUD operations for companies.
/// </summary>
[ApiController]
[Route("api/companies")]
[Produces("application/json")]
public sealed class CompaniesController(
    CrmDbContext dbContext,
    ILogger<CompaniesController> logger) : ControllerBase
{
    /// <summary>
    /// Creates a new company.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(Company), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Company>> Create(
        [FromBody] CreateCompanyRequest request,
        CancellationToken cancellationToken)
    {
        var trimmedName = request.Name.Trim();
        if (string.IsNullOrEmpty(trimmedName))
        {
            ModelState.AddModelError(nameof(request.Name), "Company name cannot be whitespace.");
            return ValidationProblem(ModelState);
        }

        var company = new Company
        {
            Id = Guid.NewGuid(),
            Name = trimmedName,
            Industry = NormalizeOptional(request.Industry),
            Email = NormalizeOptional(request.Email),
            Phone = NormalizeOptional(request.Phone),
            Website = NormalizeOptional(request.Website),
            Address = NormalizeOptional(request.Address),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = null
        };

        dbContext.Companies.Add(company);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Created company {CompanyId} ({CompanyName})", company.Id, company.Name);

        return CreatedAtAction(nameof(GetById), new { id = company.Id }, company);
    }

    /// <summary>
    /// Retrieves all companies.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<Company>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<Company>>> GetAll(CancellationToken cancellationToken)
    {
        var companies = await dbContext.Companies
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(companies);
    }

    /// <summary>
    /// Retrieves a company by its unique identifier.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(Company), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Company>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var company = await dbContext.Companies
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (company is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Company not found",
                Detail = $"Company with ID '{id}' was not found.",
                Status = StatusCodes.Status404NotFound
            });
        }

        return Ok(company);
    }

    /// <summary>
    /// Updates an existing company.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(Company), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Company>> Update(
        Guid id,
        [FromBody] UpdateCompanyRequest request,
        CancellationToken cancellationToken)
    {
        var trimmedName = request.Name.Trim();
        if (string.IsNullOrEmpty(trimmedName))
        {
            ModelState.AddModelError(nameof(request.Name), "Company name cannot be whitespace.");
            return ValidationProblem(ModelState);
        }

        var company = await dbContext.Companies
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (company is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Company not found",
                Detail = $"Company with ID '{id}' was not found.",
                Status = StatusCodes.Status404NotFound
            });
        }

        company.Name = trimmedName;
        company.Industry = NormalizeOptional(request.Industry);
        company.Email = NormalizeOptional(request.Email);
        company.Phone = NormalizeOptional(request.Phone);
        company.Website = NormalizeOptional(request.Website);
        company.Address = NormalizeOptional(request.Address);
        company.UpdatedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Updated company {CompanyId}", company.Id);

        return Ok(company);
    }

    /// <summary>
    /// Deletes a company by its unique identifier.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var company = await dbContext.Companies
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (company is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Company not found",
                Detail = $"Company with ID '{id}' was not found.",
                Status = StatusCodes.Status404NotFound
            });
        }

        dbContext.Companies.Remove(company);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Deleted company {CompanyId}", id);

        return NoContent();
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
