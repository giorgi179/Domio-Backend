using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;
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

    [Fact]
    public async Task CreateProduct_UsesAuthenticatedAdminAsOwnerWhenOwnerIdIsOmitted()
    {
        var options = new DbContextOptionsBuilder<DataBase>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var database = new DataBase(options);
        var admin = new User { FirstName = "Admin", Email = "admin@example.com" };
        var category = new Category { CategoryName = "Residential" };
        database.Users.Add(admin);
        database.Categories.Add(category);
        await database.SaveChangesAsync();

        var controller = CreateController(database, admin.Id);
        var dto = new AdminProductDto
        {
            Title = "Family house",
            City = "Tbilisi",
            District = "Vake",
            Address = "1 Example Street",
            CategoryId = category.Id
        };

        var action = await controller.CreateProduct(dto, CancellationToken.None);

        Assert.IsType<Microsoft.AspNetCore.Mvc.CreatedAtActionResult>(action.Result);
        var product = await database.Products.SingleAsync();
        Assert.Equal(admin.Id, product.OwnerId);
    }

    [Fact]
    public async Task UpdateProduct_PreservesExistingOwnerWhenOwnerIdIsOmitted()
    {
        var options = new DbContextOptionsBuilder<DataBase>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var database = new DataBase(options);
        var admin = new User { FirstName = "Admin", Email = "admin@example.com" };
        var owner = new User { FirstName = "Owner", Email = "owner@example.com" };
        var category = new Category { CategoryName = "Residential" };
        var product = new Product
        {
            Title = "Old title",
            City = "Tbilisi",
            District = "Vake",
            Address = "1 Example Street",
            Category = category,
            Owner = owner
        };
        database.Users.AddRange(admin, owner);
        database.Categories.Add(category);
        database.Products.Add(product);
        await database.SaveChangesAsync();

        var controller = CreateController(database, admin.Id);
        var dto = new AdminProductDto
        {
            Title = "Updated house",
            City = "Tbilisi",
            District = "Vake",
            Address = "1 Example Street",
            CategoryId = category.Id
        };

        var result = await controller.UpdateProduct(product.Id, dto, CancellationToken.None);

        Assert.IsType<Microsoft.AspNetCore.Mvc.NoContentResult>(result);
        Assert.Equal(owner.Id, product.OwnerId);
    }

    [Fact]
    public void AdminProductDto_ValidatesDecimalRangesWithCommaDecimalCulture()
    {
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        CultureInfo originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");

            var dto = new AdminProductDto
            {
                Title = "Family house",
                Price = 100m,
                AreaM2 = 80m,
                City = "Tbilisi",
                District = "Vake",
                Address = "1 Example Street",
                CategoryId = Guid.NewGuid()
            };
            var validationResults = new List<ValidationResult>();

            bool isValid = Validator.TryValidateObject(
                dto,
                new ValidationContext(dto),
                validationResults,
                validateAllProperties: true);

            Assert.True(isValid, string.Join("; ", validationResults.Select(result => result.ErrorMessage)));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    private static AdminController CreateController(DataBase database, Guid? actorId = null)
    {
        var controller = new AdminController(
            database,
            null!,
            new CloudinaryImageStorage(new ConfigurationBuilder().Build()),
            NullLogger<AdminController>.Instance);
        var claims = new List<Claim>
        {
            new(ClaimTypes.Role, nameof(UserEnum.Admin))
        };
        if (actorId.HasValue)
            claims.Add(new Claim(ClaimTypes.NameIdentifier, actorId.Value.ToString()));

        controller.ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"))
            }
        };
        return controller;
    }
}
