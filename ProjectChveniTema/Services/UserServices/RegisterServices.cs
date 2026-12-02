using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using ProjectChveniTema.Data;
using ProjectChveniTema.Dto.UserDro;
using ProjectChveniTema.Enums.UserEnums;
using ProjectChveniTema.Interfaces;
using ProjectChveniTema.Localization;
using ProjectChveniTema.Models;


namespace ProjectChveniTema.Services.UserServices;

public enum RegisterFailure
{
    EmailAlreadyExists,
    EmailDeliveryFailed
}

public sealed record RegisterResult(bool Success, string Message, RegisterFailure? Failure = null);

public class RegisterServices
{
    private readonly DataBase _db;
    private readonly IEmailSender _emailSender;

    public RegisterServices(DataBase db, IEmailSender emailSender)
    {
        _db = db;
        _emailSender = emailSender;
    }

    public async Task<RegisterResult> RegisterAsync(RegisterUserDto dto)
    {
        string email = dto.Email.Trim().ToLowerInvariant();

        var existingUser = await _db.Users
            .FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted);

        if (existingUser != null)
        {
            if (existingUser.IsVerified)
                return new(false, ApiTexts.Get("register.emailTaken"), RegisterFailure.EmailAlreadyExists);

            var resendResult = await RegisterVerificationCode(new ResendVerificationDto { Email = email });
            return new(resendResult.Success, resendResult.Message);
        }

        // მომხმარებლის შექმნა
        User user = new User
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Email = email,
            Role = UserEnum.Customer
        };

        user.SetPassword(dto.Password);

        // ვერიფიკაციის კოდის გენერაცია
        string code = VerificationCodeGenerator.Generate();

        // კოდის Hash
        string codeHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(code))
        );

        // ვერიფიკაციის ჩანაწერი
        VerificationCode verification = new VerificationCode
        {
            User = user,
            CodeHash = codeHash,
            ExpiresAt = DateTime.UtcNow.AddMinutes(5)
        };

        // კოდის გაგზავნა Email-ზე
        bool sent = await _emailSender.SendEmailAsync(
            email,
            ApiTexts.Get("email.subject"),
            ApiTexts.Get("email.body", code)
        );

        if (!sent)
            return new(false, ApiTexts.Get("register.emailFailed"), RegisterFailure.EmailDeliveryFailed);

        verification.SentAt = DateTime.UtcNow;
        verification.ExpiresAt = verification.SentAt.Value.AddMinutes(5);
        _db.Users.Add(user);
        _db.VerificationCodes.Add(verification);
        await _db.SaveChangesAsync();

        return new(true, ApiTexts.Get("register.success"));
    }

    public async Task<(bool Success, string Message)> RegisterVerificationCode(
        ResendVerificationDto dto)
    {
        string email = dto.Email.Trim().ToLowerInvariant();

        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted);

        if (user == null)
            return (false, ApiTexts.Get("register.userNotFound"));

        if (user.IsVerified)
            return (false, ApiTexts.Get("register.alreadyVerified"));

        var verification = await _db.VerificationCodes
            .Where(c => c.UserId == user.Id)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync();

        DateTime now = DateTime.UtcNow;
        if (verification?.SentAt is DateTime lastSentAt)
        {
            DateTime nextAllowedAt = lastSentAt.AddMinutes(2);
            if (now < nextAllowedAt)
            {
                int secondsRemaining = (int)Math.Ceiling((nextAllowedAt - now).TotalSeconds);
                return (false, ApiTexts.Get("register.waitSeconds", secondsRemaining));
            }
        }

        string code = VerificationCodeGenerator.Generate();
        string codeHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(code)));

        bool sent = await _emailSender.SendEmailAsync(
            email,
            ApiTexts.Get("email.subject"),
            ApiTexts.Get("email.body", code));

        if (!sent)
            return (false, ApiTexts.Get("register.emailFailedLater"));

        DateTime sentAt = DateTime.UtcNow;
        if (verification == null)
        {
            verification = new VerificationCode
            {
                UserId = user.Id
            };
            _db.VerificationCodes.Add(verification);
        }

        verification.CodeHash = codeHash;
        verification.SentAt = sentAt;
        verification.ExpiresAt = sentAt.AddMinutes(5);
        verification.Attempts = 0;
        verification.IsUsed = false;

        await _db.SaveChangesAsync();

        return (true, ApiTexts.Get("register.codeSent"));
    }
    public async Task<(bool Success, string Message)> VerifyEmailAsync(VerifyEmailDto dto)
    {
        string email = dto.Email.Trim().ToLowerInvariant();

        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted);

        if (user == null)
            return (false, ApiTexts.Get("register.userNotFound"));

        if (user.IsVerified)
            return (false, ApiTexts.Get("register.alreadyVerified"));

        var verification = await _db.VerificationCodes
            .Where(c => c.UserId == user.Id && !c.IsUsed)
            .OrderByDescending(c => c.Id)
            .FirstOrDefaultAsync();

        if (verification == null)
            return (false, ApiTexts.Get("register.codeNotFound"));

        if (verification.ExpiresAt <= DateTime.UtcNow)
            return (false, ApiTexts.Get("register.codeExpired"));

        if (verification.Attempts >= 5)
            return (false, ApiTexts.Get("register.attemptsExceeded"));

        verification.Attempts++;

        string hash = Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(dto.Code)
            )
        );

        if (!CryptographicOperations.FixedTimeEquals(
            Convert.FromHexString(hash),
            Convert.FromHexString(verification.CodeHash)))
        {
            await _db.SaveChangesAsync();
            return (false, ApiTexts.Get("register.codeInvalid"));
        }

        verification.IsUsed = true;
        user.IsVerified = true;

        await _db.SaveChangesAsync();

        return (true, ApiTexts.Get("register.verified"));
    }

}