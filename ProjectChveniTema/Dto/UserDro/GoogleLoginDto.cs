using System.ComponentModel.DataAnnotations; 

namespace ProjectChveniTema.Dto.UserDro;

public class GoogleLoginDto
{
    [Required] public string IdToken { get; set; } = string.Empty;
}
