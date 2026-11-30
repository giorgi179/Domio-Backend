namespace ProjectChveniTema.Dto.PublicListings;

public sealed record PublicListingCardDto(
    Guid Id,
    string Title,
    string City,
    string District,
    decimal Price,
    string Currency,
    string DealType,
    string PropertyType,
    decimal AreaM2,
    int? Rooms,
    int? Bedrooms,
    int? Bathrooms,
    int? YearBuilt,
    decimal? LandAreaM2,
    string CategoryName,
    string? MainImageUrl,
    string OwnerName,
    string? ContactPhone,
    bool IsPromoted,
    string? PromotionPackageCode,
    string? PromotionLevel,
    string? PromotionPlacement,
    DateTime? PromotionExpiresAt,
    DateTime? PublishedAt);

public sealed record PublicListingDetailsDto(
    Guid Id,
    string Title,
    string? Description,
    string City,
    string District,
    string Address,
    decimal Price,
    string Currency,
    string DealType,
    string PropertyType,
    string? Condition,
    decimal? PledgeAmount,
    decimal? Deposit,
    decimal AreaM2,
    int? Rooms,
    int? Bedrooms,
    int? Bathrooms,
    int? Floor,
    int? TotalFloors,
    int? YearBuilt,
    decimal? LandAreaM2,
    string CategoryName,
    string OwnerName,
    string? ContactPhone,
    bool IsPromoted,
    string? PromotionPackageCode,
    string? PromotionLevel,
    string? PromotionPlacement,
    DateTime? PromotionExpiresAt,
    DateTime? PublishedAt,
    IReadOnlyList<string> Images);

public sealed record PublicListingPageDto<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record CityListingCountDto(string City, int Count);

public sealed record PropertyTypeListingCountDto(string PropertyType, int Count);

public sealed record PublicListingSummaryDto(
    int ActiveListings,
    int CityCount,
    int ActiveAgents,
    IReadOnlyList<CityListingCountDto> Cities,
    IReadOnlyList<PropertyTypeListingCountDto> PropertyTypes);
