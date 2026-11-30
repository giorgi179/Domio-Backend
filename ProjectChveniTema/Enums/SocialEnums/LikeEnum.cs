namespace ProjectChveniTema.Enums.SocialEnums;

public class LikeEnum
{
   public Guid productId { get; set; }
   public Guid userId { get; set; }
   public CancellationToken ct { get; set; }
}
