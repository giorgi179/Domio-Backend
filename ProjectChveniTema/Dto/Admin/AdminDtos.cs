using System.ComponentModel.DataAnnotations;
using ProjectChveniTema.Enums.CatEnum;
using ProjectChveniTema.Enums.CatEnums;
using ProjectChveniTema.Enums.UserEnums;
using ProjectChveniTema.Services.UserServices;

namespace ProjectChveniTema.Dto.Admin;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public sealed record AdminDashboardDto(
    int TotalUsers,
    int ActiveUsers,
    int UnverifiedUsers,
    int TotalProducts,
    int PendingProducts,
    int ActiveProducts,
    int TotalCategories,
    int TotalOrders,
    int PendingOrders,
    int PaidOrders,
    decimal PaidOrderTotal);

public sealed record AdminUserDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string Role,
    bool IsActive,
    bool IsVerified,
    bool IsDeleted,
    string VipLevel,
    DateTime? VipExpiresAt,
    DateTime CreatedAt);

public sealed record AdminUserIdentityDto(Guid Id, string Email);

public sealed class StaffProfileRegistrationDto : IValidatableObject
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 1)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 1)]
    public string LastName { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 12)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).+$",
        ErrorMessage = "Password must include lowercase, uppercase, a number, and a symbol.")]
    public string Password { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(FirstName)
            || string.IsNullOrWhiteSpace(LastName))
            yield return new ValidationResult("Email and names cannot be blank.",
                [nameof(Email), nameof(FirstName), nameof(LastName)]);

        if (PhoneNormalizer.Normalize(Phone) is null)
            yield return new ValidationResult("A valid phone number is required.", [nameof(Phone)]);
    }
}

public sealed class StaffRegistrationDto : IValidatableObject
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 1)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 1)]
    public string LastName { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [EnumDataType(typeof(UserEnum))]
    public UserEnum Role { get; set; } = UserEnum.Support;

    [Required, StringLength(128, MinimumLength = 12)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).+$",
        ErrorMessage = "Password must include lowercase, uppercase, a number, and a symbol.")]
    public string Password { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Role != UserEnum.Support)
            yield return new ValidationResult("Only Support users can be registered through this endpoint.", [nameof(Role)]);

        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(FirstName)
            || string.IsNullOrWhiteSpace(LastName))
            yield return new ValidationResult("Email and names cannot be blank.",
                [nameof(Email), nameof(FirstName), nameof(LastName)]);

        if (PhoneNormalizer.Normalize(Phone) is null)
            yield return new ValidationResult("A valid phone number is required.", [nameof(Phone)]);
    }
}

public sealed class AdminRegistrationDto : IValidatableObject
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 1)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 1)]
    public string LastName { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 12)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).+$",
        ErrorMessage = "Password must include lowercase, uppercase, a number, and a symbol.")]
    public string Password { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(FirstName)
            || string.IsNullOrWhiteSpace(LastName))
            yield return new ValidationResult("Email and names cannot be blank.", [nameof(Email), nameof(FirstName), nameof(LastName)]);

        if (PhoneNormalizer.Normalize(Phone) is null)
            yield return new ValidationResult("A valid phone number is required.", [nameof(Phone)]);
    }
}

public sealed record AdminProductListItemDto(
    Guid Id,
    string Title,
    string City,
    string District,
    decimal Price,
    string Currency,
    string DealType,
    string PropertyType,
    string Status,
    string CategoryName,
    string OwnerEmail,
    string? MainImageUrl,
    DateTime CreatedAt,
    DateTime? PublishedAt,
    DateTime? ExpiresAt);

public sealed record AdminProductImageDto(Guid Id, string Url, int SortOrder, bool IsMain);

public sealed class AdminProductImageUploadDto
{
    public List<IFormFile> Images { get; set; } = [];
}

public sealed record AdminCategoryDto(Guid Id, string CategoryName, int ProductCount);

public class AdminProductDto : IValidatableObject
{
    [Required, StringLength(200, MinimumLength = 5)]
    public string Title { get; set; } = string.Empty;

    [StringLength(4000)]
    public string? Description { get; set; }

    [EnumDataType(typeof(DealType))]
    public DealType DealType { get; set; }

    [EnumDataType(typeof(PropertyType))]
    public PropertyType PropertyType { get; set; }

    [EnumDataType(typeof(PropertyCondition))]
    public PropertyCondition? Condition { get; set; }

    [EnumDataType(typeof(ListingStatus))]
    public ListingStatus Status { get; set; } = ListingStatus.Pending;

    [Range(typeof(decimal), "0.01", "1000000000", ParseLimitsInInvariantCulture = true)]
    public decimal Price { get; set; }

    [Required, RegularExpression("(?i)^(GEL|USD|EUR)$")]
    public string Currency { get; set; } = "GEL";

    [Range(typeof(decimal), "0", "1000000000", ParseLimitsInInvariantCulture = true)]
    public decimal? PledgeAmount { get; set; }

    [Range(typeof(decimal), "0", "1000000000", ParseLimitsInInvariantCulture = true)]
    public decimal? Deposit { get; set; }

    [Range(typeof(decimal), "0.01", "1000000", ParseLimitsInInvariantCulture = true)]
    public decimal AreaM2 { get; set; }

    [Range(0, 100)]
    public int? Rooms { get; set; }

    [Range(0, 100)]
    public int? Bedrooms { get; set; }

    [Range(0, 100)]
    public int? Bathrooms { get; set; }

    [Range(0, 300)]
    public int? Floor { get; set; }

    [Range(1, 300)]
    public int? TotalFloors { get; set; }

    public int? YearBuilt { get; set; }

    [Range(typeof(decimal), "0.01", "99999999.99", ParseLimitsInInvariantCulture = true)]
    public decimal? LandAreaM2 { get; set; }

    [Required, StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string District { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Address { get; set; } = string.Empty;

    public bool IsPromoted { get; set; }
    public DateTime? PromotedUntil { get; set; }
    public DateTime? ExpiresAt { get; set; }

    public Guid CategoryId { get; set; }
    public Guid OwnerId { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CategoryId == Guid.Empty)
            yield return new ValidationResult("A category is required.", [nameof(CategoryId)]);

        if (string.IsNullOrWhiteSpace(Title) || string.IsNullOrWhiteSpace(City)
            || string.IsNullOrWhiteSpace(District) || string.IsNullOrWhiteSpace(Address))
            yield return new ValidationResult("Title and location fields cannot be blank.", [nameof(Title), nameof(City), nameof(District), nameof(Address)]);

        if (DealType == DealType.Pledge && (!PledgeAmount.HasValue || PledgeAmount <= 0))
            yield return new ValidationResult("A positive pledge amount is required for pledge listings.", [nameof(PledgeAmount)]);

        if (Bedrooms.HasValue && Rooms.HasValue && Bedrooms > Rooms)
            yield return new ValidationResult("Bedrooms cannot exceed rooms.", [nameof(Bedrooms), nameof(Rooms)]);

        if (YearBuilt.HasValue && (YearBuilt < 1800 || YearBuilt > DateTime.UtcNow.Year + 5))
            yield return new ValidationResult(
                $"Year built must be between 1800 and {DateTime.UtcNow.Year + 5}.",
                [nameof(YearBuilt)]);

        if (Floor.HasValue && TotalFloors.HasValue && Floor > TotalFloors)
            yield return new ValidationResult("Floor cannot exceed total floors.", [nameof(Floor), nameof(TotalFloors)]);

        if (IsPromoted && PromotedUntil <= DateTime.UtcNow)
            yield return new ValidationResult("A promoted listing must have a future promotion end date.", [nameof(PromotedUntil)]);

        if (ExpiresAt.HasValue && ExpiresAt.Value <= DateTime.UtcNow)
            yield return new ValidationResult("Expiry date must be in the future.", [nameof(ExpiresAt)]);
    }
}

public sealed class AdminProductDetailsDto : AdminProductDto
{
    public List<AdminProductImageDto> Images { get; set; } = [];
}

public sealed class AdminCategoryRequestDto
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string CategoryName { get; set; } = string.Empty;
}

public sealed class AdminUserRoleDto
{
    [EnumDataType(typeof(UserEnum))]
    public UserEnum Role { get; set; }
}

public sealed class AdminUserActiveDto
{
    public bool IsActive { get; set; }
}

public sealed class AdminUserVerifiedDto
{
    public bool IsVerified { get; set; }
}

public sealed class AdminUserVipDto : IValidatableObject
{
    [EnumDataType(typeof(VipLevel))]
    public VipLevel VipLevel { get; set; }

    public DateTime? VipExpiresAt { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (VipLevel == VipLevel.Basic && VipExpiresAt.HasValue)
            yield return new ValidationResult("Basic VIP level must not have an expiry date.", [nameof(VipExpiresAt)]);

        if (VipLevel != VipLevel.Basic && (!VipExpiresAt.HasValue || VipExpiresAt <= DateTime.UtcNow))
            yield return new ValidationResult("A future expiry date is required for paid VIP levels.", [nameof(VipExpiresAt)]);
    }
}

public sealed class AdminProductStatusDto
{
    [EnumDataType(typeof(ListingStatus))]
    public ListingStatus Status { get; set; }
}
