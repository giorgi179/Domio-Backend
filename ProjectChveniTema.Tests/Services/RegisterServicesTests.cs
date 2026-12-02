using Microsoft.EntityFrameworkCore;
using ProjectChveniTema.Data;
using ProjectChveniTema.Dto.UserDro;
using ProjectChveniTema.Interfaces;
using ProjectChveniTema.Localization;
using ProjectChveniTema.Models;
using ProjectChveniTema.Services.UserServices;
using Xunit;

namespace ProjectChveniTema.Tests.Services;

public sealed class RegisterServicesTests
{
    [Fact]
    public async Task RegisterAsync_NewUser_CreatesAccountAndSendsFirstCode()
    {
        var options = new DbContextOptionsBuilder<DataBase>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var database = new DataBase(options);
        var emailSender = new RecordingEmailSender();
        var service = new RegisterServices(database, emailSender);

        var result = await service.RegisterAsync(new RegisterUserDto
        {
            FirstName = "New",
            LastName = "User",
            Email = "new@example.com",
            Password = "new-password"
        });

        Assert.True(result.Success);
        Assert.Equal(ApiTexts.Get("register.success"), result.Message);
        Assert.Single(emailSender.SentMessages);
        Assert.Equal("new@example.com", emailSender.SentMessages[0].To);

        var user = await database.Users.SingleAsync();
        Assert.Equal("New", user.FirstName);
        Assert.Equal("User", user.LastName);
        Assert.False(user.IsVerified);
        Assert.True(user.VerifyPassword("new-password"));

        var verification = await database.VerificationCodes.SingleAsync();
        Assert.Equal(user.Id, verification.UserId);
        Assert.False(string.IsNullOrEmpty(verification.CodeHash));
        Assert.NotNull(verification.SentAt);
        Assert.InRange(verification.ExpiresAt, DateTime.UtcNow.AddMinutes(4), DateTime.UtcNow.AddMinutes(5));
    }

    [Fact]
    public async Task RegisterAsync_ExistingUnverifiedUser_ResendsCodeWithoutChangingAccount()
    {
        var options = new DbContextOptionsBuilder<DataBase>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var database = new DataBase(options);
        var user = new User
        {
            FirstName = "Original",
            LastName = "Account",
            Email = "person@example.com"
        };
        user.SetPassword("original-password");
        var originalPasswordHash = user.PasswordHash;
        var verification = new VerificationCode
        {
            User = user,
            CodeHash = "OLD_HASH",
            SentAt = DateTime.UtcNow.AddMinutes(-3),
            ExpiresAt = DateTime.UtcNow.AddMinutes(-1),
            Attempts = 4,
            IsUsed = true
        };
        database.Users.Add(user);
        database.VerificationCodes.Add(verification);
        await database.SaveChangesAsync();

        var emailSender = new RecordingEmailSender();
        var service = new RegisterServices(database, emailSender);

        var result = await service.RegisterAsync(new RegisterUserDto
        {
            FirstName = "Replacement",
            LastName = "Profile",
            Email = " PERSON@example.com ",
            Password = "replacement-password"
        });

        Assert.True(result.Success);
        Assert.Equal(ApiTexts.Get("register.codeSent"), result.Message);
        Assert.Single(emailSender.SentMessages);
        Assert.Equal("person@example.com", emailSender.SentMessages[0].To);

        var savedUser = await database.Users.SingleAsync();
        Assert.Equal(user.Id, savedUser.Id);
        Assert.Equal("Original", savedUser.FirstName);
        Assert.Equal("Account", savedUser.LastName);
        Assert.Equal(originalPasswordHash, savedUser.PasswordHash);
        Assert.True(savedUser.VerifyPassword("original-password"));
        Assert.False(savedUser.VerifyPassword("replacement-password"));

        var savedVerification = await database.VerificationCodes.SingleAsync();
        Assert.NotEqual("OLD_HASH", savedVerification.CodeHash);
        Assert.NotNull(savedVerification.SentAt);
        Assert.InRange(savedVerification.SentAt.Value, DateTime.UtcNow.AddSeconds(-10), DateTime.UtcNow);
        Assert.InRange(savedVerification.ExpiresAt, DateTime.UtcNow.AddMinutes(4), DateTime.UtcNow.AddMinutes(5));
        Assert.Equal(0, savedVerification.Attempts);
        Assert.False(savedVerification.IsUsed);
    }

    [Fact]
    public async Task RegisterAsync_ExistingVerifiedUser_ReturnsExistingEmailFailureWithoutSending()
    {
        var options = new DbContextOptionsBuilder<DataBase>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var database = new DataBase(options);
        var user = new User
        {
            FirstName = "Verified",
            LastName = "Account",
            Email = "person@example.com",
            IsVerified = true
        };
        user.SetPassword("original-password");
        database.Users.Add(user);
        await database.SaveChangesAsync();

        var emailSender = new RecordingEmailSender();
        var service = new RegisterServices(database, emailSender);

        var result = await service.RegisterAsync(new RegisterUserDto
        {
            FirstName = "Replacement",
            LastName = "Profile",
            Email = "person@example.com",
            Password = "replacement-password"
        });

        Assert.False(result.Success);
        Assert.Equal(RegisterFailure.EmailAlreadyExists, result.Failure);
        Assert.Equal(ApiTexts.Get("register.emailTaken"), result.Message);
        Assert.Empty(emailSender.SentMessages);
        Assert.Equal("Verified", user.FirstName);
        Assert.Equal("Account", user.LastName);
        Assert.True(user.VerifyPassword("original-password"));
        Assert.Single(database.Users);
        Assert.Empty(database.VerificationCodes);
    }

    private sealed class RecordingEmailSender : IEmailSender
    {
        public List<(string To, string Subject, string HtmlBody)> SentMessages { get; } = [];

        public Task<bool> SendEmailAsync(
            string to,
            string subject,
            string htmlBody,
            CancellationToken ct = default)
        {
            SentMessages.Add((to, subject, htmlBody));
            return Task.FromResult(true);
        }
    }
}
