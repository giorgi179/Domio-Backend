using ProjectChveniTema.Enums.UserEnums;

namespace ProjectChveniTema.Models;

public sealed class SupportConversation : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public string Subject { get; set; } = string.Empty;
    public SupportConversationStatus Status { get; set; } = SupportConversationStatus.Open;
    public DateTime LastMessageAt { get; set; } = DateTime.UtcNow;
    public ICollection<SupportMessage> Messages { get; set; } = new List<SupportMessage>();
}
