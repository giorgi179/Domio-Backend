using System.Security.Cryptography;

namespace ProjectChveniTema.Services.UserServices
{
    public class VerificationCodeGenerator
    {
        public static string Generate(int length = 6)
        {
            if (length != 6)
                throw new ArgumentOutOfRangeException(nameof(length));

            return RandomNumberGenerator
                .GetInt32(100000, 1000000)
                .ToString();
        }
    }
}
