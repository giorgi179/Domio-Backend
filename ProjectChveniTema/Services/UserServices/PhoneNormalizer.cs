using System.Text.RegularExpressions;

namespace ProjectChveniTema.Services.UserServices;

public static class PhoneNormalizer
{
    // აბრუნებს E.164 ფორმატს (+995555123456) ან null-ს თუ არასწორია.
    // 555123456 / 0555123456 / 995555123456 / +995 555 12 34 56 -> +995555123456
    public static string? Normalize(string? input, string defaultCountryCode = "995")
    {
        if (string.IsNullOrWhiteSpace(input)) return null;

        string s = Regex.Replace(input.Trim(), @"[\s\-\(\)\.]", "");

        if (s.StartsWith("00")) s = "+" + s[2..];

        if (!s.StartsWith("+"))
        {
            if (s.StartsWith("0")) s = s[1..];                      // ლოკალური 0-ის მოშორება
            if (!s.StartsWith(defaultCountryCode)) s = defaultCountryCode + s;
            s = "+" + s;
        }

        return Regex.IsMatch(s, @"^\+[1-9]\d{7,14}$") ? s : null;
    }
}
