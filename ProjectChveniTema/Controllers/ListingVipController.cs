using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectChveniTema.Data;
using ProjectChveniTema.Dto.ListingVip;

namespace ProjectChveniTema.Controllers;

[ApiController]
[Route("api/listing-vip")]
[AllowAnonymous]
public sealed class ListingVipController(DataBase db) : ControllerBase
{
    [HttpGet("packages")]
    public async Task<ActionResult<IReadOnlyList<ListingVipPackageDto>>> GetPackages(
        CancellationToken cancellationToken)
    {
        var packages = await db.ListingVipPackages.AsNoTracking()
            .Where(package => package.IsActive && package.IsOrderable)
            .OrderBy(package => package.SortOrder)
            .Select(package => new ListingVipPackageDto(
                package.Id,
                package.Code,
                package.Level,
                package.Name,
                package.Price,
                package.Currency,
                package.DurationDays,
                package.BenefitDescription,
                package.Placement,
                package.SortOrder))
            .ToListAsync(cancellationToken);

        return Ok(packages);
    }
}
