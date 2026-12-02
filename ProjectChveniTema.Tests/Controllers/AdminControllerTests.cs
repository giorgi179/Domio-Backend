using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using ProjectChveniTema.Controllers;
using ProjectChveniTema.Data;
using ProjectChveniTema.Dto.Admin;
using ProjectChveniTema.Enums.UserEnums;
using ProjectChveniTema.Models;
using ProjectChveniTema.Services;
using Xunit;

namespace ProjectChveniTema.Tests.Controllers;

public sealed class AdminControllerTests
{
    [Fact]
    public async Task GetUsers_DefaultPageSize_Remains20()
    {
        var options = new DbContextOptionsBuilder<DataBase>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var database = new DataBase(options);
        for (int index = 0; index < 103; index++)
        {
            database.Users.Add(new User
            {
                FirstName = $"User{index}",
                Email = $"user{index}@example.com"
            });
        }

        database.Users.Add(new User
        {
            FirstName = "Deleted",
            Email = "deleted@example.com",
            IsDeleted = true
        });
        await database.SaveChangesAsync();

        var controller = new AdminController(
            database,
            null!,
            new CloudinaryImageStorage(new ConfigurationBuilder().Build()),
            NullLogger<AdminController>.Instance);

        var action = await controller.GetUsers(search: null, role: null, isActive: null, isVerified: null);
        var result = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(action.Result);
        var page = Assert.IsType<ProjectChveniTema.Dto.Admin.PagedResult<ProjectChveniTema.Dto.Admin.AdminUserDto>>(result.Value);

        Assert.Equal(20, page.PageSize);
        Assert.Equal(20, page.Items.Count);
        Assert.Equal(103, page.TotalCount);
        Assert.All(page.Items, user => Assert.False(user.IsDeleted));
    }

    [Fact]
    public async Task GetUserIdentities_ReturnsAllUsersWithOnlyIdAndEmail_AndExcludesDeletedByDefault()
    {
        var options = new DbContextOptionsBuilder<DataBase>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var database = new DataBase(options);
        for (int index = 0; index < 103; index++)
        {
            database.Users.Add(new User
            {
                FirstName = $"User{index}",
                Email = $"user{index}@example.com"
            });
        }

        var deletedUser = new User
        {
            FirstName = "Deleted",
            Email = "deleted@example.com",
            IsDeleted = true
        };
        database.Users.Add(deletedUser);
        await database.SaveChangesAsync();

        var controller = CreateController(database);

        var action = await controller.GetUserIdentities();
        var result = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(action.Result);
        var identities = Assert.IsType<List<AdminUserIdentityDto>>(result.Value);

        Assert.Equal(103, identities.Count);
        Assert.DoesNotContain(identities, identity => identity.Id == deletedUser.Id);
        Assert.Equal(
            new[] { "Email", "Id" },
            typeof(AdminUserIdentityDto).GetProperties().Select(property => property.Name).OrderBy(name => name));
        Assert.Equal(
            database.Users
                .Where(user => !user.IsDeleted)
                .Select(user => new AdminUserIdentityDto(user.Id, user.Email))
                .OrderBy(identity => identity.Id),
            identities.OrderBy(identity => identity.Id));

        var includeDeletedAction = await controller.GetUserIdentities(includeDeleted: true);
        var includeDeletedResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(includeDeletedAction.Result);
        var allIdentities = Assert.IsType<List<AdminUserIdentityDto>>(includeDeletedResult.Value);
        Assert.Equal(104, allIdentities.Count);
        Assert.Contains(allIdentities, identity => identity.Id == deletedUser.Id && identity.Email == deletedUser.Email);

        var authorize = typeof(AdminController)
            .GetMethod(nameof(AdminController.GetUserIdentities))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();
        Assert.Equal(nameof(UserEnum.Admin), authorize.Roles);
    }

    private static AdminController CreateController(DataBase database) => new(
        database,
        null!,
        new CloudinaryImageStorage(new ConfigurationBuilder().Build()),
        NullLogger<AdminController>.Instance);
}
