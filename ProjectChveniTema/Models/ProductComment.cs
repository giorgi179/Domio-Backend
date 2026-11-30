namespace ProjectChveniTema.Models;

public class ProductComment : BaseEntity
{
    public string Text { get; set; } = string.Empty;

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;

    // პასუხი სხვის კომენტარზე (null = მთავარი კომენტარი)
    public Guid? ParentId { get; set; }
    public ProductComment? Parent { get; set; }
    public ICollection<ProductComment> Replies { get; set; } = new List<ProductComment>();

    public bool IsEdited { get; set; }
}