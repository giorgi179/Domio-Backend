using ProjectChveniTema.Enums.UserEnums;

namespace ProjectChveniTema.Sealed;

public sealed record VipPerks(
    VipLevel Level,
    string Name,
    decimal Price,               // 0 = უფასო
    int DurationDays,            // რამდენი დღე მოქმედებს ნაყიდი VIP
    int MaxActiveListings,       // ერთდროულად რამდენი აქტიური განცხადება
    int ListingLifetimeDays,     // ერთი განცხადების სიცოცხლის ვადა
    bool ShowOnHomePage,
    bool PrioritySupport)
{
    public decimal DiscountPercent { get; init; }
    public decimal? FreeShippingThreshold { get; init; }
    public decimal CashbackPercent { get; init; }

    public bool IsFree => Price == 0m;
}