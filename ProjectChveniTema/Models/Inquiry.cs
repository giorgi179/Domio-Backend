namespace ProjectChveniTema.Models;

public class Inquiry : BaseEntity            // "დაუკავშირდი აგენტს"
{
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public Guid? FromUserId { get; set; }    // სტუმარიც შეიძლება
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Message { get; set; }
    public bool IsRead { get; set; }
}
