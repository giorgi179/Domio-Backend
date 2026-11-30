using ProjectChveniTema.Enums.UserEnums;

namespace ProjectChveniTema.Models;

public sealed class ListingVipPackage
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public VipLevel Level { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Currency { get; set; } = "GEL";
    public int DurationDays { get; set; }
    public string BenefitDescription { get; set; } = string.Empty;
    public string Placement { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
    public bool IsOrderable { get; set; }

    public static readonly ListingVipPackage[] SeedData =
    [
        new()
        {
            Id = Guid.Parse("96d8cb37-7d09-4a47-8998-8ee2a3ae9001"),
            Code = "basic", Level = VipLevel.Basic, Name = "Basic", Price = 0.20m,
            Currency = "GEL", DurationDays = 0,
            BenefitDescription = "Standard listing publication with no promotion benefit.",
            Placement = "Standard listing", SortOrder = 0, IsActive = true, IsOrderable = true
        },
        new()
        {
            Id = Guid.Parse("96d8cb37-7d09-4a47-8998-8ee2a3ae9002"),
            Code = "bronze", Level = VipLevel.Bronze, Name = "Bronze", Price = 15m,
            Currency = "GEL", DurationDays = 30,
            BenefitDescription = "Bronze promotion for this listing.",
            Placement = "Standard listings", SortOrder = 1, IsActive = true, IsOrderable = true
        },
        new()
        {
            Id = Guid.Parse("96d8cb37-7d09-4a47-8998-8ee2a3ae9003"),
            Code = "silver", Level = VipLevel.Silver, Name = "Silver", Price = 30m,
            Currency = "GEL", DurationDays = 30,
            BenefitDescription = "Silver promotion for this listing.",
            Placement = "Standard listings", SortOrder = 2, IsActive = true, IsOrderable = true
        },
        new()
        {
            Id = Guid.Parse("96d8cb37-7d09-4a47-8998-8ee2a3ae9004"),
            Code = "gold", Level = VipLevel.Gold, Name = "Gold", Price = 60m,
            Currency = "GEL", DurationDays = 30,
            BenefitDescription = "Gold promotion for this listing.",
            Placement = "Standard listings", SortOrder = 3, IsActive = true, IsOrderable = true
        },
        new()
        {
            Id = Guid.Parse("96d8cb37-7d09-4a47-8998-8ee2a3ae9005"),
            Code = "platinum", Level = VipLevel.Platinum, Name = "Platinum", Price = 120m,
            Currency = "GEL", DurationDays = 30,
            BenefitDescription = "Featured near the bottom of the homepage.",
            Placement = "Homepage bottom", SortOrder = 4, IsActive = true, IsOrderable = true
        },
        new()
        {
            Id = Guid.Parse("96d8cb37-7d09-4a47-8998-8ee2a3ae9006"),
            Code = "diamond", Level = VipLevel.Diamond, Name = "Diamond", Price = 250m,
            Currency = "GEL", DurationDays = 30,
            BenefitDescription = "Featured at the top of the homepage, directly under filters.",
            Placement = "Homepage top below filters", SortOrder = 5, IsActive = true, IsOrderable = true
        }
    ];
}
