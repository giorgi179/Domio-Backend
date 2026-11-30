namespace ProjectChveniTema.Models;

public class ProductImage : BaseEntity
{
    public string Url { get; set; } = string.Empty;
    public string? PublicId { get; set; }
    public int SortOrder { get; set; }
    public bool IsMain { get; set; }
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
}
