using System.Text.Json.Serialization;
using ProjectChveniTema.Enums.CatEnum;
using ProjectChveniTema.Enums.CatEnums;
using ProjectChveniTema.Enums.UserEnums;


namespace ProjectChveniTema.Models;

public class Product : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    // ===== ტიპები =====
    public DealType DealType { get; set; }
    public PropertyType PropertyType { get; set; }
    public PropertyCondition? Condition { get; set; }   // მიწაზე/ავტოფარეხზე არ არის სავალდებულო
    public ListingStatus Status { get; set; } = ListingStatus.Draft;

    // ===== ფასი =====
    public decimal Price { get; set; }
    public string Currency { get; set; } = "USD";       // GEL / USD
    public decimal? PledgeAmount { get; set; }          // გირავნობისთვის
    public decimal? Deposit { get; set; }               // ქირის დეპოზიტი

    // ===== მახასიათებლები =====
    public decimal AreaM2 { get; set; }
    public int? Rooms { get; set; }
    public int? Bedrooms { get; set; }
    public int? Bathrooms { get; set; }
    public int? Floor { get; set; }
    public int? TotalFloors { get; set; }
    public int? YearBuilt { get; set; }
    public decimal? LandAreaM2 { get; set; }

    // ===== მდებარეობა =====
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;

    // ===== გამორჩეული (VIP) =====
    public bool IsPromoted { get; set; }
    public DateTime? PromotedUntil { get; set; }
    public VipLevel? ListingVipLevel { get; set; }
    public string? ListingVipPackageCode { get; set; }
    public string? ListingVipPlacement { get; set; }
    public DateTime? ListingVipExpiresAt { get; set; }

    public DateTime? PublishedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }   // განცხადების ვადა

    // ===== კავშირები =====
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public Guid OwnerId { get; set; }
    public User Owner { get; set; } = null!;

    [JsonIgnore] public ICollection<ProductLike> Likes { get; set; } = new List<ProductLike>();
    [JsonIgnore] public ICollection<ProductComment> Comments { get; set; } = new List<ProductComment>();
    [JsonIgnore] public ICollection<Inquiry> Inquiries { get; set; } = new List<Inquiry>();
    [JsonIgnore] public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();

    public int LikesCount { get; set; }      // ქეში, რომ სიაში ყოველ ჯერზე Count არ გაკეთდეს
    public int CommentsCount { get; set; }
}