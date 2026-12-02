using System.ComponentModel.DataAnnotations;
using ProjectChveniTema.Enums.PaymentEnums;
using ProjectChveniTema.Enums.UserEnums;

namespace ProjectChveniTema.Dto.ListingVip;

public sealed record ListingVipPackageDto(
    Guid Id,
    string Code,
    VipLevel Level,
    string Name,
    decimal Price,
    string Currency,
    int DurationDays,
    string BenefitDescription,
    string Placement,
    int SortOrder);

public sealed class CreateListingPackageOrderDto
{
    public Guid PackageId { get; set; }
    public PaymentProvider Provider { get; set; }
    public Guid IdempotencyKey { get; set; }
}

public sealed record ListingPackageOrderDto(
    Guid Id,
    Guid ListingId,
    Guid PackageId,
    string PackageCode,
    VipLevel Level,
    decimal Amount,
    string Currency,
    PaymentProvider Provider,
    string Status,
    DateTime CreatedAt);

public sealed class CreateWalletTopUpDto
{
    [Range(typeof(decimal), "0.01", "1000000", ParseLimitsInInvariantCulture = true)]
    public decimal Amount { get; set; }

    public PaymentProvider Provider { get; set; }
    public Guid IdempotencyKey { get; set; }
}

public sealed record WalletBalanceDto(decimal Balance, string Currency);

public sealed record WalletTopUpDto(
    Guid Id,
    decimal Amount,
    string Currency,
    PaymentProvider Provider,
    string Status,
    DateTime CreatedAt);
