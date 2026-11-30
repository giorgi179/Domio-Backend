using System.ComponentModel.DataAnnotations;

namespace ProjectChveniTema.Dto.UserDro;

public class FacebookLoginDto
{
    [Required] public string AccessToken { get; set; } = string.Empty;
}