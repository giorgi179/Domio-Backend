using ProjectChveniTema.Enums.UserEnums;
using ProjectChveniTema.Sealed;

namespace ProjectChveniTema.Services.UserServices;

public static class VipTiers
{
    public const string Currency = "GEL";

    public static readonly IReadOnlyList<VipPerks> All =
    [
        new(VipLevel.Basic,    "Basic",    Price: 0,   DurationDays: 0,  MaxActiveListings: 1,   ListingLifetimeDays: 5,  ShowOnHomePage: false, PrioritySupport: false),
        new(VipLevel.Bronze,   "Bronze",   Price: 15,  DurationDays: 30, MaxActiveListings: 3,   ListingLifetimeDays: 15, ShowOnHomePage: false, PrioritySupport: false),
        new(VipLevel.Silver,   "Silver",   Price: 30,  DurationDays: 30, MaxActiveListings: 10,  ListingLifetimeDays: 30, ShowOnHomePage: false, PrioritySupport: false),
        new(VipLevel.Gold,     "Gold",     Price: 60,  DurationDays: 30, MaxActiveListings: 25,  ListingLifetimeDays: 30, ShowOnHomePage: false, PrioritySupport: false),
        new(VipLevel.Platinum, "Platinum", Price: 120, DurationDays: 30, MaxActiveListings: 50,  ListingLifetimeDays: 45, ShowOnHomePage: true,  PrioritySupport: true),
        new(VipLevel.Diamond,  "Diamond",  Price: 250, DurationDays: 30, MaxActiveListings: 100, ListingLifetimeDays: 60, ShowOnHomePage: true,  PrioritySupport: true),
    ];

    private static readonly Dictionary<VipLevel, VipPerks> ByLevel = All.ToDictionary(t => t.Level);

    /// მინიმალური დონე, რომლიდანაც განცხადება მთავარ გვერდზე ჩანს
    public static readonly VipLevel HomePageMinLevel =
        All.Where(t => t.ShowOnHomePage).Min(t => t.Level);

    public static VipPerks Get(VipLevel level) => ByLevel[level];
}