using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectChveniTema.Data;
using ProjectChveniTema.Dto.Admin;
using ProjectChveniTema.Enums.CatEnums;
using ProjectChveniTema.Enums.OrderEnums;
using ProjectChveniTema.Enums.UserEnums;
using ProjectChveniTema.Models;
using ProjectChveniTema.Services;
using ProjectChveniTema.Services.UserServices;

namespace ProjectChveniTema.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin,Agent")]
public sealed class AdminController(
    DataBase db,
    IWebHostEnvironment environment,
    CloudinaryImageStorage cloudinaryImages,
    ILogger<AdminController> logger) : ControllerBase
{
    private const int DefaultPageSize = 20;
    private const int MaximumProductImages = 6;
    private const long MaximumImageSize = 8 * 1024 * 1024;
    private const int MaximumPageNumber = 1_000_000;
    private const int MaximumSearchLength = 100;
    private const string ProductImagePublicDirectory = "/uploads/products/";
    private string ProductImageDirectory => Path.Combine(
        environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"),
        "uploads", "products");
    private const int MaximumPageSize = 100;

    [HttpGet("dashboard")]
    [Authorize(Roles = nameof(UserEnum.Admin))]
    public async Task<ActionResult<AdminDashboardDto>> GetDashboard(CancellationToken cancellationToken)
    {
        var paidOrderIds = db.Orders
            .Where(order => order.PaidAt != null || order.Status == OrderStatus.Paid)
            .Select(order => order.Id);

        decimal paidOrderTotal = await db.OrderItems
            .Where(item => paidOrderIds.Contains(item.OrderId))
            .Select(item => (decimal?)(item.UnitPrice * item.Quantity))
            .SumAsync(cancellationToken) ?? 0m;

        var result = new AdminDashboardDto(
            TotalUsers: await db.Users.CountAsync(user => !user.IsDeleted, cancellationToken),
            ActiveUsers: await db.Users.CountAsync(user => !user.IsDeleted && user.IsActive, cancellationToken),
            UnverifiedUsers: await db.Users.CountAsync(user => !user.IsDeleted && !user.IsVerified, cancellationToken),
            TotalProducts: await db.Products.CountAsync(product => !product.IsDeleted, cancellationToken),
            PendingProducts: await db.Products.CountAsync(product => !product.IsDeleted && product.Status == ListingStatus.Pending, cancellationToken),
            ActiveProducts: await db.Products.CountAsync(product => !product.IsDeleted && product.Status == ListingStatus.Active, cancellationToken),
            TotalCategories: await db.Categories.CountAsync(cancellationToken),
            TotalOrders: await db.Orders.CountAsync(cancellationToken),
            PendingOrders: await db.Orders.CountAsync(order => order.Status == OrderStatus.Pending, cancellationToken),
            PaidOrders: await db.Orders.CountAsync(order => order.Status == OrderStatus.Paid || order.PaidAt != null, cancellationToken),
            PaidOrderTotal: paidOrderTotal);

        return Ok(result);
    }

    [HttpGet("users")]
    [Authorize(Roles = nameof(UserEnum.Admin))]
    public async Task<ActionResult<PagedResult<AdminUserDto>>> GetUsers(
        [FromQuery] string? search,
        [FromQuery] UserEnum? role,
        [FromQuery] bool? isActive,
        [FromQuery] bool? isVerified,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = DefaultPageSize,
        [FromQuery] bool vipOnly = false,
        [FromQuery] bool includeDeleted = false,
        CancellationToken cancellationToken = default)
    {
        if (role.HasValue && !Enum.IsDefined(role.Value))
            return BadRequest(new { message = "Invalid user role." });
        if (search?.Length > MaximumSearchLength)
            return BadRequest(new { message = $"Search text must be {MaximumSearchLength} characters or fewer." });

        page = Math.Clamp(page, 1, MaximumPageNumber);
        pageSize = Math.Clamp(pageSize, 1, MaximumPageSize);

        var query = db.Users.AsNoTracking();
        if (!includeDeleted)
            query = query.Where(user => !user.IsDeleted);
        if (role.HasValue) query = query.Where(user => user.Role == role.Value);
        if (isActive.HasValue) query = query.Where(user => user.IsActive == isActive.Value);
        if (isVerified.HasValue) query = query.Where(user => user.IsVerified == isVerified.Value);
        if (vipOnly)
        {
            DateTime now = DateTime.UtcNow;
            query = query.Where(user => user.VipLevel != VipLevel.Basic
                && user.VipExpiresAt.HasValue
                && user.VipExpiresAt.Value > now);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(user => user.Email.Contains(term)
                || user.FirstName.Contains(term)
                || user.LastName.Contains(term));
        }

        int total = await query.CountAsync(cancellationToken);
        var users = await query
            .OrderByDescending(user => user.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(user => new AdminUserDto(
                user.Id, user.FirstName, user.LastName, user.Email, user.Phone,
                user.Role.ToString(), user.IsActive, user.IsVerified, user.IsDeleted,
                user.VipLevel.ToString(), user.VipExpiresAt, user.CreatedAt))
            .ToListAsync(cancellationToken);

        return Ok(new PagedResult<AdminUserDto>(users, page, pageSize, total));
    }

    [HttpGet("users/identities")]
    [Authorize(Roles = nameof(UserEnum.Admin))]
    public async Task<ActionResult<IReadOnlyList<AdminUserIdentityDto>>> GetUserIdentities(
        [FromQuery] bool includeDeleted = false,
        CancellationToken cancellationToken = default)
    {
        var query = db.Users.AsNoTracking();
        if (!includeDeleted)
            query = query.Where(user => !user.IsDeleted);

        var users = await query
            .OrderByDescending(user => user.CreatedAt)
            .Select(user => new AdminUserIdentityDto(user.Id, user.Email))
            .ToListAsync(cancellationToken);

        return Ok(users);
    }

    [HttpPost("users/admin")]
    [Authorize(Roles = nameof(UserEnum.Admin))]
    public async Task<ActionResult<AdminUserDto>> RegisterAdmin(
        AdminRegistrationDto dto,
        CancellationToken cancellationToken)
    {
        string email = dto.Email.Trim().ToLowerInvariant();
        bool emailExists = await db.Users.AnyAsync(user => user.Email == email && !user.IsDeleted, cancellationToken);
        if (emailExists)
            return Conflict(new { message = "An account with this email already exists." });

        var admin = new User
        {
            Email = email,
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Phone = PhoneNormalizer.Normalize(dto.Phone),
            Role = UserEnum.Admin,
            IsActive = true,
            IsVerified = true
        };
        admin.SetPassword(dto.Password);

        db.Users.Add(admin);
        await db.SaveChangesAsync(cancellationToken);

        var result = new AdminUserDto(
            admin.Id, admin.FirstName, admin.LastName, admin.Email, admin.Phone,
            admin.Role.ToString(), admin.IsActive, admin.IsVerified, admin.IsDeleted,
            admin.VipLevel.ToString(), admin.VipExpiresAt, admin.CreatedAt);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpPost("users/staff")]
    [Authorize(Roles = nameof(UserEnum.Admin))]
    public async Task<ActionResult<AdminUserDto>> RegisterStaff(
        StaffRegistrationDto dto,
        CancellationToken cancellationToken)
    {
        if (dto.Role != UserEnum.Support)
            return BadRequest(new { message = "Only Support users can be registered through this endpoint." });

        return await CreateStaffUserAsync(
            dto.Email, dto.FirstName, dto.LastName, dto.Phone, dto.Password,
            UserEnum.Support, cancellationToken);
    }

    [HttpPost("users/agent")]
    [Authorize(Roles = nameof(UserEnum.Admin))]
    public Task<ActionResult<AdminUserDto>> RegisterAgent(
        StaffProfileRegistrationDto dto,
        CancellationToken cancellationToken)
        => CreateStaffUserAsync(
            dto.Email, dto.FirstName, dto.LastName, dto.Phone, dto.Password,
            UserEnum.Agent, cancellationToken);

    [HttpPost("users/support")]
    [Authorize(Roles = nameof(UserEnum.Admin))]
    public Task<ActionResult<AdminUserDto>> RegisterSupport(
        StaffProfileRegistrationDto dto,
        CancellationToken cancellationToken)
        => CreateStaffUserAsync(
            dto.Email, dto.FirstName, dto.LastName, dto.Phone, dto.Password,
            UserEnum.Support, cancellationToken);

    [HttpDelete("users/{id:guid}")]
    [Authorize(Roles = nameof(UserEnum.Admin))]
    public async Task<IActionResult> DeleteUser(Guid id, CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstOrDefaultAsync(item => item.Id == id && !item.IsDeleted, cancellationToken);
        if (user == null)
            return NotFound(new { message = "User not found." });

        if (GetActorId() == id)
            return Forbid();

        if (user.Role == UserEnum.Admin)
        {
            bool anotherAdminExists = await db.Users.AnyAsync(
                item => item.Id != id && !item.IsDeleted && item.Role == UserEnum.Admin,
                cancellationToken);
            if (!anotherAdminExists)
                return BadRequest(new { message = "The last administrator cannot be deleted." });

            if (user.IsActive && !await db.Users.AnyAsync(
                    item => item.Id != id && !item.IsDeleted && item.IsActive && item.Role == UserEnum.Admin,
                    cancellationToken))
                return BadRequest(new { message = "The last active administrator cannot be deleted." });
        }

        DateTime now = DateTime.UtcNow;
        user.IsDeleted = true;
        user.DeletedAt = now;
        user.IsActive = false;
        user.UpdatedAt = now;
        await RevokeRefreshTokensAsync(id, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    [HttpPatch("users/{id:guid}/active")]
    [Authorize(Roles = nameof(UserEnum.Admin))]
    public async Task<IActionResult> SetUserActive(Guid id, AdminUserActiveDto dto, CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (user == null) return NotFound(new { message = "User not found." });

        Guid? actorId = GetActorId();
        if (actorId == id && !dto.IsActive)
            return Conflict(new { message = "You cannot deactivate your own administrator account." });

        if (!dto.IsActive && user.IsActive && user.Role == UserEnum.Admin
            && await CountOtherActiveAdminsAsync(id, cancellationToken) == 0)
            return Conflict(new { message = "The last active administrator cannot be deactivated." });

        user.IsActive = dto.IsActive;
        user.UpdatedAt = DateTime.UtcNow;
        if (!dto.IsActive)
            await RevokeRefreshTokensAsync(id, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPatch("users/{id:guid}/role")]
    [Authorize(Roles = nameof(UserEnum.Admin))]
    public async Task<IActionResult> SetUserRole(Guid id, AdminUserRoleDto dto, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(dto.Role))
            return BadRequest(new { message = "Invalid user role." });

        var user = await db.Users.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (user == null) return NotFound(new { message = "User not found." });

        if (GetActorId() == id && dto.Role != UserEnum.Admin)
            return Conflict(new { message = "You cannot remove your own administrator role." });

        if (user.Role == UserEnum.Admin && dto.Role != UserEnum.Admin && user.IsActive
            && await CountOtherActiveAdminsAsync(id, cancellationToken) == 0)
            return Conflict(new { message = "The last active administrator cannot be demoted." });

        bool removedAdminRole = user.Role == UserEnum.Admin && dto.Role != UserEnum.Admin;
        user.Role = dto.Role;
        user.UpdatedAt = DateTime.UtcNow;
        if (removedAdminRole)
            await RevokeRefreshTokensAsync(id, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPatch("users/{id:guid}/verification")]
    [Authorize(Roles = nameof(UserEnum.Admin))]
    public async Task<IActionResult> SetUserVerified(Guid id, AdminUserVerifiedDto dto, CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (user == null) return NotFound(new { message = "User not found." });

        user.IsVerified = dto.IsVerified;
        user.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("users/{id:guid}/vip")]
    [Authorize(Roles = nameof(UserEnum.Admin))]
    public async Task<IActionResult> SetUserVip(Guid id, AdminUserVipDto dto, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(dto.VipLevel))
            return BadRequest(new { message = "Invalid VIP level." });

        var user = await db.Users.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (user == null) return NotFound(new { message = "User not found." });

        user.VipLevel = dto.VipLevel;
        user.VipExpiresAt = dto.VipLevel == VipLevel.Basic ? null : dto.VipExpiresAt;
        user.VipUpdatedAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("products")]
    public async Task<ActionResult<PagedResult<AdminProductListItemDto>>> GetProducts(
        [FromQuery] string? search,
        [FromQuery] ListingStatus? status,
        [FromQuery] bool includeArchived = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (status.HasValue && !Enum.IsDefined(status.Value))
            return BadRequest(new { message = "Invalid listing status." });
        if (search?.Length > MaximumSearchLength)
            return BadRequest(new { message = $"Search text must be {MaximumSearchLength} characters or fewer." });

        page = Math.Clamp(page, 1, MaximumPageNumber);
        pageSize = Math.Clamp(pageSize, 1, MaximumPageSize);

        var query = db.Products.AsNoTracking().AsQueryable();
        if (!IsAdmin)
        {
            Guid? actorId = GetActorId();
            if (!actorId.HasValue) return Forbid();
            query = query.Where(product => product.OwnerId == actorId.Value);
        }
        if (!includeArchived)
            query = query.Where(product => !product.IsDeleted && product.Status != ListingStatus.Archived);
        if (status.HasValue) query = query.Where(product => product.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(product => product.Title.Contains(term)
                || product.City.Contains(term)
                || product.District.Contains(term));
        }

        int total = await query.CountAsync(cancellationToken);
        var products = await query
            .OrderByDescending(product => product.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(product => new AdminProductListItemDto(
                product.Id, product.Title, product.City, product.District,
                product.Price, product.Currency, product.DealType.ToString(),
                product.PropertyType.ToString(), product.Status.ToString(),
                product.Category.CategoryName, product.Owner.Email,
                product.Images.Where(image => !image.IsDeleted && image.IsMain)
                    .Select(image => image.Url).FirstOrDefault()
                    ?? product.Images.Where(image => !image.IsDeleted)
                        .OrderBy(image => image.SortOrder)
                        .Select(image => image.Url).FirstOrDefault(),
                product.CreatedAt, product.PublishedAt, product.ExpiresAt))
            .ToListAsync(cancellationToken);

        return Ok(new PagedResult<AdminProductListItemDto>(products, page, pageSize, total));
    }

    [HttpGet("products/{id:guid}")]
    public async Task<ActionResult<AdminProductDetailsDto>> GetProduct(Guid id, CancellationToken cancellationToken)
    {
        Guid? actorId = GetActorId();
        var product = await db.Products.AsNoTracking()
            .Where(item => item.Id == id
                && (IsAdmin || (!item.IsDeleted && actorId.HasValue && item.OwnerId == actorId.Value)))
            .Select(item => new AdminProductDetailsDto
            {
                Title = item.Title,
                Description = item.Description,
                DealType = item.DealType,
                PropertyType = item.PropertyType,
                Condition = item.Condition,
                Status = item.Status,
                Price = item.Price,
                Currency = item.Currency,
                PledgeAmount = item.PledgeAmount,
                Deposit = item.Deposit,
                AreaM2 = item.AreaM2,
                Rooms = item.Rooms,
                Bedrooms = item.Bedrooms,
                Bathrooms = item.Bathrooms,
                Floor = item.Floor,
                TotalFloors = item.TotalFloors,
                YearBuilt = item.YearBuilt,
                LandAreaM2 = item.LandAreaM2,
                City = item.City,
                District = item.District,
                Address = item.Address,
                IsPromoted = item.IsPromoted,
                PromotedUntil = item.PromotedUntil,
                ExpiresAt = item.ExpiresAt,
                CategoryId = item.CategoryId,
                OwnerId = item.OwnerId,
                Images = item.Images.Where(image => !image.IsDeleted)
                    .OrderBy(image => image.SortOrder)
                    .Select(image => new AdminProductImageDto(
                        image.Id, image.Url, image.SortOrder, image.IsMain))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return product == null ? NotFound(new { message = "Product not found." }) : Ok(product);
    }

    [HttpPost("products")]
    public async Task<ActionResult<Guid>> CreateProduct(AdminProductDto dto, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(dto.DealType))
            return ProductValidationError("dealType", "Select a valid deal type.");
        if (!Enum.IsDefined(dto.PropertyType))
            return ProductValidationError("propertyType", "Select a valid property type.");
        if (dto.Condition.HasValue && !Enum.IsDefined(dto.Condition.Value))
            return ProductValidationError("condition", "Select a valid property condition.");
        if (!Enum.IsDefined(dto.Status))
            return ProductValidationError("status", "Select a valid listing status.");

        if (!await db.Categories.AnyAsync(category => category.Id == dto.CategoryId, cancellationToken))
            return ProductValidationError("categoryId", "Select an existing category.");
        Guid? actorId = GetActorId();
        if (!IsAdmin && !actorId.HasValue) return Forbid();
        Guid ownerId = IsAdmin && dto.OwnerId != Guid.Empty
            ? dto.OwnerId
            : actorId ?? Guid.Empty;
        var owner = await db.Users.AsNoTracking()
            .Where(user => user.Id == ownerId && !user.IsDeleted)
            .Select(user => new { user.Id, user.Phone })
            .FirstOrDefaultAsync(cancellationToken);
        if (owner == null)
            return ProductValidationError("ownerId", "Select an existing listing owner.");
        if (dto.Status == ListingStatus.Active && string.IsNullOrWhiteSpace(owner.Phone))
            return ProductValidationError("ownerId", "The listing owner must have a phone number before activation.");

        var product = new Product();
        ApplyProductDto(product, dto, owner.Id, IsAdmin);
        if (!IsAdmin)
            product.Status = ListingStatus.Draft;
        product.CreatedAt = DateTime.UtcNow;
        if (product.Status == ListingStatus.Active)
        {
            product.PublishedAt = DateTime.UtcNow;
            product.ExpiresAt ??= DateTime.UtcNow.AddDays(90);
        }

        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product.Id);
    }

    [HttpPut("products/{id:guid}")]
    public async Task<IActionResult> UpdateProduct(Guid id, AdminProductDto dto, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(dto.DealType))
            return ProductValidationError("dealType", "Select a valid deal type.");
        if (!Enum.IsDefined(dto.PropertyType))
            return ProductValidationError("propertyType", "Select a valid property type.");
        if (dto.Condition.HasValue && !Enum.IsDefined(dto.Condition.Value))
            return ProductValidationError("condition", "Select a valid property condition.");
        if (!Enum.IsDefined(dto.Status))
            return ProductValidationError("status", "Select a valid listing status.");

        var product = await db.Products.FirstOrDefaultAsync(
            item => item.Id == id && !item.IsDeleted, cancellationToken);
        if (product == null) return NotFound(new { message = "Product not found." });
        if (!CanManageProduct(product)) return Forbid();
        if (!IsAdmin && dto.Status == ListingStatus.Active
            && product.Status == ListingStatus.Active
            && product.ExpiresAt <= DateTime.UtcNow)
            return Conflict(new { message = "An expired listing requires a new paid package before it can be republished." });
        if (!IsAdmin && dto.Status == ListingStatus.Active
            && product.Status != ListingStatus.Active
            && !await HasPaidListingPackageOrderAsync(product, cancellationToken))
            return Conflict(new { message = "A listing must have a paid package before it can be activated." });

        if (!await db.Categories.AnyAsync(category => category.Id == dto.CategoryId, cancellationToken))
            return ProductValidationError("categoryId", "Select an existing category.");
        Guid ownerId = IsAdmin && dto.OwnerId != Guid.Empty ? dto.OwnerId : product.OwnerId;
        var owner = await db.Users.AsNoTracking()
            .Where(user => user.Id == ownerId && !user.IsDeleted)
            .Select(user => new { user.Id, user.Phone })
            .FirstOrDefaultAsync(cancellationToken);
        if (owner == null)
            return ProductValidationError("ownerId", "Select an existing listing owner.");
        if (dto.Status == ListingStatus.Active && string.IsNullOrWhiteSpace(owner.Phone))
            return ProductValidationError("ownerId", "The listing owner must have a phone number before activation.");

        ApplyProductDto(product, dto, owner.Id, IsAdmin);
        product.UpdatedAt = DateTime.UtcNow;
        if (product.Status == ListingStatus.Active)
        {
            product.PublishedAt ??= DateTime.UtcNow;
            if (!product.ExpiresAt.HasValue || product.ExpiresAt <= DateTime.UtcNow)
                product.ExpiresAt = DateTime.UtcNow.AddDays(90);
        }

        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPatch("products/{id:guid}/status")]
    public async Task<IActionResult> SetProductStatus(Guid id, AdminProductStatusDto dto, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(dto.Status))
            return BadRequest(new { message = "Invalid listing status." });

        var product = await db.Products.FirstOrDefaultAsync(
            item => item.Id == id && (IsAdmin || !item.IsDeleted), cancellationToken);
        if (product == null) return NotFound(new { message = "Product not found." });
        if (!CanManageProduct(product)) return Forbid();
        if (!IsAdmin && dto.Status == ListingStatus.Active && product.ExpiresAt <= DateTime.UtcNow)
            return Conflict(new { message = "An expired listing requires a new paid package before it can be republished." });
        if (!IsAdmin && dto.Status == ListingStatus.Active
            && product.Status != ListingStatus.Active
            && !await HasPaidListingPackageOrderAsync(product, cancellationToken))
            return Conflict(new { message = "A listing must have a paid package before it can be activated." });
        if (dto.Status == ListingStatus.Active
            && !await db.Users.AnyAsync(user => user.Id == product.OwnerId && !user.IsDeleted
                && user.Phone != null && user.Phone.Trim() != "", cancellationToken))
            return BadRequest(new { message = "A listing owner must have a phone number before activation." });

        product.Status = dto.Status;
        if (IsAdmin)
        {
            product.IsDeleted = false;
            product.DeletedAt = null;
        }
        product.UpdatedAt = DateTime.UtcNow;
        if (dto.Status == ListingStatus.Active)
        {
            product.PublishedAt ??= DateTime.UtcNow;
            if (!product.ExpiresAt.HasValue || product.ExpiresAt <= DateTime.UtcNow)
                product.ExpiresAt = DateTime.UtcNow.AddDays(90);
        }

        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("products/{id:guid}/images")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(50 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 50 * 1024 * 1024)]
    public async Task<ActionResult<IReadOnlyList<AdminProductImageDto>>> UploadProductImages(
        Guid id,
        [FromForm] AdminProductImageUploadDto dto,
        CancellationToken cancellationToken)
    {
        var product = await db.Products.FirstOrDefaultAsync(
            item => item.Id == id && !item.IsDeleted, cancellationToken);
        if (product == null) return NotFound(new { message = "Product not found." });
        if (!CanManageProduct(product)) return Forbid();
        if (dto.Images.Count == 0 || dto.Images.Count > MaximumProductImages)
            return BadRequest(new { message = "Upload between 1 and 6 images per request." });

        var existingImages = await db.ProductImages
            .Where(image => image.ProductId == id && !image.IsDeleted)
            .OrderBy(image => image.SortOrder)
            .ToListAsync(cancellationToken);
        if (existingImages.Count + dto.Images.Count > MaximumProductImages)
            return Conflict(new { message = "A product can have at most 6 images." });

        var validatedFiles = new List<(IFormFile File, string Extension)>();
        foreach (var file in dto.Images)
        {
            var validation = await ValidateProductImageAsync(file, cancellationToken);
            if (validation.Error != null)
                return BadRequest(new { message = validation.Error });
            validatedFiles.Add((file, validation.Extension!));
        }

        var addedImages = new List<ProductImage>();
        try
        {
            foreach (var (file, extension) in validatedFiles)
            {
                var uploaded = await cloudinaryImages.UploadAsync(file, id, extension, cancellationToken);
                addedImages.Add(new ProductImage
                {
                    ProductId = id,
                    Url = uploaded.Url,
                    PublicId = uploaded.PublicId,
                    SortOrder = (existingImages.Count == 0 ? -1 : existingImages.Max(image => image.SortOrder))
                        + addedImages.Count + 1,
                    IsMain = !existingImages.Any(image => image.IsMain) && addedImages.Count == 0
                });
            }

            db.ProductImages.AddRange(addedImages);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            foreach (var image in addedImages)
            {
                try
                {
                    await cloudinaryImages.DeleteAsync(image.PublicId!);
                }
                catch (Exception cleanupException)
                {
                    logger.LogError(cleanupException,
                        "Failed to clean up Cloudinary image {PublicId} after an upload operation failed.",
                        image.PublicId);
                }
            }

            throw;
        }

        var response = addedImages.Select(image => new AdminProductImageDto(
            image.Id, image.Url, image.SortOrder, image.IsMain)).ToList();
        return Ok(response);
    }

    [HttpPatch("products/{id:guid}/images/{imageId:guid}/main")]
    public async Task<IActionResult> SetMainProductImage(
        Guid id, Guid imageId, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id && !item.IsDeleted, cancellationToken);
        if (product == null) return NotFound(new { message = "Product not found." });
        if (!CanManageProduct(product)) return Forbid();

        var images = await db.ProductImages
            .Where(image => image.ProductId == id && !image.IsDeleted)
            .ToListAsync(cancellationToken);
        var selectedImage = images.FirstOrDefault(image => image.Id == imageId);
        if (selectedImage == null) return NotFound(new { message = "Product image not found." });

        foreach (var image in images)
            image.IsMain = image.Id == imageId;

        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("products/{id:guid}/images/{imageId:guid}")]
    public async Task<IActionResult> DeleteProductImage(
        Guid id, Guid imageId, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id && !item.IsDeleted, cancellationToken);
        if (product == null) return NotFound(new { message = "Product not found." });
        if (!CanManageProduct(product)) return Forbid();

        var images = await db.ProductImages
            .Where(image => image.ProductId == id && !image.IsDeleted)
            .OrderBy(image => image.SortOrder)
            .ToListAsync(cancellationToken);
        var imageToDelete = images.FirstOrDefault(image => image.Id == imageId);
        if (imageToDelete == null) return NotFound(new { message = "Product image not found." });

        if (!string.IsNullOrWhiteSpace(imageToDelete.PublicId))
            await cloudinaryImages.DeleteAsync(imageToDelete.PublicId);
        else
            DeleteProductImageFile(imageToDelete.Url);

        imageToDelete.IsDeleted = true;
        imageToDelete.DeletedAt = DateTime.UtcNow;
        imageToDelete.UpdatedAt = DateTime.UtcNow;
        if (imageToDelete.IsMain)
        {
            var nextMain = images.FirstOrDefault(image => image.Id != imageId);
            if (nextMain != null) nextMain.IsMain = true;
        }

        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("products/{id:guid}")]
    public async Task<IActionResult> ArchiveProduct(Guid id, CancellationToken cancellationToken)
    {
        var product = await db.Products.FirstOrDefaultAsync(item => item.Id == id && !item.IsDeleted, cancellationToken);
        if (product == null) return NotFound(new { message = "Product not found." });
        if (!CanManageProduct(product)) return Forbid();

        product.UpdatedAt = DateTime.UtcNow;
        product.Status = ListingStatus.Archived;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("categories")]
    public async Task<ActionResult<IReadOnlyList<AdminCategoryDto>>> GetCategories(CancellationToken cancellationToken)
    {
        var categories = await db.Categories.AsNoTracking()
            .OrderBy(category => category.CategoryName)
            .Select(category => new AdminCategoryDto(
                category.Id, category.CategoryName, category.Products.Count))
            .ToListAsync(cancellationToken);
        return Ok(categories);
    }

    [HttpPost("categories")]
    [Authorize(Roles = nameof(UserEnum.Admin))]
    public async Task<ActionResult<Guid>> CreateCategory(AdminCategoryRequestDto dto, CancellationToken cancellationToken)
    {
        string name = dto.CategoryName.Trim();
        bool exists = await db.Categories.AnyAsync(category => category.CategoryName == name, cancellationToken);
        if (exists) return Conflict(new { message = "A category with this name already exists." });

        var category = new Category { CategoryName = name };
        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetCategories), new { }, category.Id);
    }

    [HttpPut("categories/{id:guid}")]
    [Authorize(Roles = nameof(UserEnum.Admin))]
    public async Task<IActionResult> UpdateCategory(Guid id, AdminCategoryRequestDto dto, CancellationToken cancellationToken)
    {
        var category = await db.Categories.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (category == null) return NotFound(new { message = "Category not found." });

        string name = dto.CategoryName.Trim();
        bool duplicate = await db.Categories.AnyAsync(item => item.Id != id && item.CategoryName == name, cancellationToken);
        if (duplicate) return Conflict(new { message = "A category with this name already exists." });

        category.CategoryName = name;
        category.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("categories/{id:guid}")]
    [Authorize(Roles = nameof(UserEnum.Admin))]
    public async Task<IActionResult> DeleteCategory(Guid id, CancellationToken cancellationToken)
    {
        var category = await db.Categories.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (category == null) return NotFound(new { message = "Category not found." });
        if (await db.Products.AnyAsync(product => product.CategoryId == id, cancellationToken))
            return Conflict(new { message = "Category cannot be deleted while products are linked to it." });

        db.Categories.Remove(category);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<(string? Extension, string? Error)> ValidateProductImageAsync(
        IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length == 0)
            return (null, "An uploaded image cannot be empty.");
        if (file.Length > MaximumImageSize)
            return (null, "Each image must be 8 MB or smaller.");

        byte[] header = new byte[12];
        await using var stream = file.OpenReadStream();
        int bytesRead = await stream.ReadAsync(header.AsMemory(), cancellationToken);

        if (bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return (".jpg", null);
        if (bytesRead >= 8
            && header.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return (".png", null);
        if (bytesRead >= 12
            && header.AsSpan(0, 4).SequenceEqual("RIFF"u8)
            && header.AsSpan(8, 4).SequenceEqual("WEBP"u8))
            return (".webp", null);

        return (null, "Only JPEG, PNG, and WebP image files are supported.");
    }

    private void DeleteProductImageFile(string url)
    {
        if (!url.StartsWith(ProductImagePublicDirectory, StringComparison.Ordinal))
            throw new InvalidOperationException("The image URL is outside the product image storage path.");

        string fileName = url[ProductImagePublicDirectory.Length..];
        string extension = Path.GetExtension(fileName);
        string name = Path.GetFileNameWithoutExtension(fileName);
        if (!Guid.TryParseExact(name, "N", out _)
            || extension is not (".jpg" or ".png" or ".webp")
            || fileName.Contains(Path.DirectorySeparatorChar)
            || fileName.Contains(Path.AltDirectorySeparatorChar))
            throw new InvalidOperationException("The product image URL is invalid.");

        string filePath = Path.Combine(ProductImageDirectory, fileName);
        if (System.IO.File.Exists(filePath))
            System.IO.File.Delete(filePath);
    }

    private bool IsAdmin => User.IsInRole(nameof(UserEnum.Admin));

    private static BadRequestObjectResult ProductValidationError(string field, string error)
    {
        string fieldName = System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(field);
        return new BadRequestObjectResult(new
        {
            message = "The product listing is invalid.",
            errors = new Dictionary<string, string[]> { [fieldName] = [error] }
        });
    }

    private bool CanManageProduct(Product product) =>
        IsAdmin || (GetActorId() is Guid actorId && product.OwnerId == actorId);

    private Task<bool> HasPaidListingPackageOrderAsync(Product product, CancellationToken cancellationToken)
    {
        DateTime now = DateTime.UtcNow;
        DateTime? publishedAt = product.PublishedAt;
        DateTime? expiresAt = product.ExpiresAt;
        return db.ListingPackageOrders.AnyAsync(order => order.ProductId == product.Id
            && order.Status == OrderStatus.Paid
            && order.PaidAt.HasValue
            && (!publishedAt.HasValue || order.PaidAt >= publishedAt)
            && (!expiresAt.HasValue || expiresAt > now), cancellationToken);
    }

    private async Task<ActionResult<AdminUserDto>> CreateStaffUserAsync(
        string email,
        string firstName,
        string lastName,
        string phone,
        string password,
        UserEnum role,
        CancellationToken cancellationToken)
    {
        email = email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(user => user.Email == email && !user.IsDeleted, cancellationToken))
            return Conflict(new { message = "An account with this email already exists." });

        var staff = new User
        {
            Email = email,
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            Phone = PhoneNormalizer.Normalize(phone),
            Role = role,
            IsActive = true,
            IsVerified = true
        };
        staff.SetPassword(password);
        db.Users.Add(staff);
        await db.SaveChangesAsync(cancellationToken);

        var result = new AdminUserDto(
            staff.Id, staff.FirstName, staff.LastName, staff.Email, staff.Phone,
            staff.Role.ToString(), staff.IsActive, staff.IsVerified, staff.IsDeleted,
            staff.VipLevel.ToString(), staff.VipExpiresAt, staff.CreatedAt);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    private static void ApplyProductDto(Product product, AdminProductDto dto, Guid ownerId, bool allowPromotion)
    {
        product.Title = dto.Title.Trim();
        product.Description = dto.Description?.Trim();
        product.DealType = dto.DealType;
        product.PropertyType = dto.PropertyType;
        product.Condition = dto.Condition;
        product.Status = dto.Status;
        product.Price = dto.Price;
        product.Currency = dto.Currency.Trim().ToUpperInvariant();
        product.PledgeAmount = dto.PledgeAmount;
        product.Deposit = dto.Deposit;
        product.AreaM2 = dto.AreaM2;
        product.Rooms = dto.Rooms;
        product.Bedrooms = dto.Bedrooms;
        product.Bathrooms = dto.Bathrooms;
        product.Floor = dto.Floor;
        product.TotalFloors = dto.TotalFloors;
        product.YearBuilt = dto.YearBuilt;
        product.LandAreaM2 = dto.LandAreaM2;
        product.City = dto.City.Trim();
        product.District = dto.District.Trim();
        product.Address = dto.Address.Trim();
        if (allowPromotion)
        {
            product.IsPromoted = dto.IsPromoted;
            product.PromotedUntil = dto.IsPromoted ? dto.PromotedUntil : null;
        }
        if (allowPromotion)
            product.ExpiresAt = dto.ExpiresAt;
        product.CategoryId = dto.CategoryId;
        product.OwnerId = ownerId;
    }

    private Guid? GetActorId()
    {
        string? value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out Guid id) ? id : null;
    }

    private Task<int> CountOtherActiveAdminsAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Users.CountAsync(user => user.Id != userId && user.IsActive && user.Role == UserEnum.Admin, cancellationToken);

    private async Task RevokeRefreshTokensAsync(Guid userId, CancellationToken cancellationToken)
    {
        var activeTokens = await db.Set<RefreshToken>()
            .Where(token => token.UserId == userId && token.RevokedAt == null)
            .ToListAsync(cancellationToken);

        DateTime now = DateTime.UtcNow;
        foreach (var token in activeTokens)
            token.RevokedAt = now;
    }
}
