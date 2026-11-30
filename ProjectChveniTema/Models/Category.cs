namespace ProjectChveniTema.Models;

public class Category : BaseEntity
{
    public string CategoryName { get; set; } = string.Empty;

    // 1 კატეგორია -> ბევრი პროდუქტი
    public ICollection<Product> Products { get; set; } = new List<Product>();
}