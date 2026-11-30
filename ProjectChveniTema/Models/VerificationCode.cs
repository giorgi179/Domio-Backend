namespace ProjectChveniTema.Models;

public class VerificationCode : BaseEntity
{
    public string CodeHash { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public DateTime? SentAt { get; set; }

    public int Attempts { get; set; } = 0;

    public bool IsUsed { get; set; } = false;

    public Guid UserId { get; set; }

    public User User { get; set; } = null!;
}