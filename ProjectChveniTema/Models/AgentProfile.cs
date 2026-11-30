namespace ProjectChveniTema.Models;

public class AgentProfile : BaseEntity       // აგენტის საჯარო გვერდი
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public string? Bio { get; set; }
    public string? CompanyName { get; set; }
    public string? LicenseNumber { get; set; }
    public bool IsApproved { get; set; }
}