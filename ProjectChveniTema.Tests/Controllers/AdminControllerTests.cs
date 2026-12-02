using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using ProjectChveniTema.Controllers;
using ProjectChveniTema.Data;
using ProjectChveniTema.Models;
using ProjectChveniTema.Services;
using Xunit;

namespace ProjectChveniTema.Tests.Controllers;

public sealed class AdminControllerTests
{
    [Fact]
    public async Task GetUsers_DefaultPageSize_ReturnsUpTo100NonDeletedUsers()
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

        Assert.Equal(100, page.PageSize);
        Assert.Equal(100, page.Items.Count);
        Assert.Equal(103, page.TotalCount);
        Assert.All(page.Items, user => Assert.False(user.IsDeleted));
    }
}
