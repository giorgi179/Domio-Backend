using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectChveniTema.Data;
using ProjectChveniTema.Dto.PublicListings;
using ProjectChveniTema.Enums.CatEnum;
using ProjectChveniTema.Enums.CatEnums;
using ProjectChveniTema.Enums.UserEnums;

namespace ProjectChveniTema.Controllers;

[ApiController]
[Route("api/products")]
[AllowAnonymous]
public sealed class PublicListingsController(DataBase db) : ControllerBase
{
    private const int DefaultPageSize = 20;
    private const int MaximumPageSize = 100;

    [HttpGet]
    public async Task<ActionResult<PublicListingPageDto<PublicListingCardDto>>> GetListings(
        [FromQuery] DealType? dealType,
        [FromQuery] PropertyType? propertyType,
        [FromQuery] string? city,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (dealType.HasValue && !Enum.IsDefined(dealType.Value))
            return BadRequest(new { message = "Invalid deal type." });
        if (propertyType.HasValue && !Enum.IsDefined(propertyType.Value))
            return BadRequest(new { message = "Invalid property type." });
        if (search?.Length > 100)
            return BadRequest(new { message = "Search text must be 100 characters or fewer." });

        page = Math.Clamp(page, 1, 1_000_000);
        pageSize = Math.Clamp(pageSize, 1, MaximumPageSize);
        DateTime now = DateTime.UtcNow;

        var query = ActiveListings(now);
        if (dealType.HasValue)
            query = query.Where(product => product.DealType == dealType.Value);
        if (propertyType.HasValue)
            query = query.Where(product => product.PropertyType == propertyType.Value);
        if (!string.IsNullOrWhiteSpace(city))
        {
            string cityTerm = city.Trim();
            query = query.Where(product => product.City == cityTerm);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(product => product.Title.Contains(term)
                || (product.Description != null && product.Description.Contains(term))
                || product.City.Contains(term)
                || product.District.Contains(term)
                || product.Address.Contains(term));
        }

        int total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(product => product.ListingVipLevel == VipLevel.Diamond
                && product.ListingVipLevel != VipLevel.Basic
                && product.ListingVipExpiresAt > now)
            .ThenBy(product => product.ListingVipLevel == VipLevel.Platinum
                && product.ListingVipExpiresAt > now)
            .ThenByDescending(product => product.ListingVipLevel.HasValue
                && product.ListingVipLevel != VipLevel.Basic
                && product.ListingVipExpiresAt > now
                    && product.ListingVipLevel != VipLevel.Platinum
                    ? product.ListingVipLevel
                    : VipLevel.Basic)
            .ThenByDescending(product => product.IsPromoted && product.PromotedUntil > now)
            .ThenByDescending(product => product.PublishedAt)
            .ThenByDescending(product => product.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(product => new PublicListingCardDto(
                product.Id,
                product.Title,
                product.City,
                product.District,
                product.Price,
                product.Currency,
                product.DealType.ToString(),
                product.PropertyType.ToString(),
                product.AreaM2,
                product.Rooms,
                product.Bedrooms,
                product.Bathrooms,
                product.YearBuilt,
                product.LandAreaM2,
                product.Category.CategoryName,
                product.Images.Where(image => !image.IsDeleted && image.IsMain)
                    .Select(image => image.Url)
                    .FirstOrDefault()
                    ?? product.Images.Where(image => !image.IsDeleted)
                        .OrderBy(image => image.SortOrder)
                        .Select(image => image.Url)
                        .FirstOrDefault(),
                product.Owner.FirstName + " " + product.Owner.LastName,
                product.Owner.Role == UserEnum.Agent ? product.Owner.Phone : null,
                (product.IsPromoted && product.PromotedUntil > now)
                    || (product.ListingVipLevel.HasValue
                        && product.ListingVipLevel != VipLevel.Basic
                        && product.ListingVipExpiresAt > now),
                product.ListingVipPackageCode,
                product.ListingVipLevel.HasValue ? product.ListingVipLevel.Value.ToString() : null,
                product.ListingVipPlacement,
                product.ListingVipExpiresAt,
                product.PublishedAt))
            .ToListAsync(cancellationToken);

        return Ok(new PublicListingPageDto<PublicListingCardDto>(items, page, pageSize, total));
    }

    [HttpGet("summary")]
    public async Task<ActionResult<PublicListingSummaryDto>> GetSummary(
        CancellationToken cancellationToken)
    {
        DateTime now = DateTime.UtcNow;
        var active = ActiveListings(now);
        int activeCount = await active.CountAsync(cancellationToken);
        var cityValues = active.Select(product => product.City).Distinct();
        var cityCounts = await cityValues
            .Select(city => new
            {
                City = city,
                Count = active.Count(product => product.City == city)
            })
            .OrderByDescending(item => item.Count)
            .ThenBy(item => item.City)
            .Take(12)
            .ToListAsync(cancellationToken);
        var cities = cityCounts
            .Select(item => new CityListingCountDto(item.City, item.Count))
            .ToList();
        var propertyTypeValues = active.Select(product => product.PropertyType).Distinct();
        var propertyTypeCounts = await propertyTypeValues
            .Select(propertyType => new
            {
                PropertyType = propertyType,
                Count = active.Count(product => product.PropertyType == propertyType)
            })
            .ToListAsync(cancellationToken);
        var propertyTypes = propertyTypeCounts
            .Select(item => new PropertyTypeListingCountDto(
                item.PropertyType.ToString(), item.Count))
            .OrderBy(item => item.PropertyType, StringComparer.Ordinal)
            .ToList();
        int cityCount = await active.Select(product => product.City)
            .Distinct()
            .CountAsync(cancellationToken);
        int activeAgents = await db.Users.CountAsync(user =>
            !user.IsDeleted && user.IsActive && user.Role == UserEnum.Agent,
            cancellationToken);

        return Ok(new PublicListingSummaryDto(
            activeCount,
            cityCount,
            activeAgents,
            cities,
            propertyTypes));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PublicListingDetailsDto>> GetListing(
        Guid id,
        CancellationToken cancellationToken)
    {
        DateTime now = DateTime.UtcNow;
        var listing = await ActiveListings(now)
            .Where(product => product.Id == id)
            .Select(product => new PublicListingDetailsDto(
                product.Id,
                product.Title,
                product.Description,
                product.City,
                product.District,
                product.Address,
                product.Price,
                product.Currency,
                product.DealType.ToString(),
                product.PropertyType.ToString(),
                product.Condition.HasValue ? product.Condition.Value.ToString() : null,
                product.PledgeAmount,
                product.Deposit,
                product.AreaM2,
                product.Rooms,
                product.Bedrooms,
                product.Bathrooms,
                product.Floor,
                product.TotalFloors,
                product.YearBuilt,
                product.LandAreaM2,
                product.Category.CategoryName,
                product.Owner.FirstName + " " + product.Owner.LastName,
                product.Owner.Role == UserEnum.Agent ? product.Owner.Phone : null,
                (product.IsPromoted && product.PromotedUntil > now)
                    || (product.ListingVipLevel.HasValue
                        && product.ListingVipLevel != VipLevel.Basic
                        && product.ListingVipExpiresAt > now),
                product.ListingVipPackageCode,
                product.ListingVipLevel.HasValue ? product.ListingVipLevel.Value.ToString() : null,
                product.ListingVipPlacement,
                product.ListingVipExpiresAt,
                product.PublishedAt,
                product.Images.Where(image => !image.IsDeleted)
                    .OrderBy(image => image.SortOrder)
                    .Select(image => image.Url)
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        return listing == null
            ? NotFound(new { message = "Listing not found." })
            : Ok(listing);
    }

    private IQueryable<Models.Product> ActiveListings(DateTime now) =>
        db.Products.AsNoTracking().Where(product =>
            !product.IsDeleted
            && product.Status == ListingStatus.Active
            && (!product.ExpiresAt.HasValue || product.ExpiresAt > now));
}
