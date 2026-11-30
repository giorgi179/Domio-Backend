namespace ProjectChveniTema.Dto.UserDro;

public class AuthUserDto
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? UserIMG { get; set; }
    public string Role { get; set; } = string.Empty;
}