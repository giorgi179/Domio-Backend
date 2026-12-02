using Microsoft.EntityFrameworkCore;
using ProjectChveniTema.Enums.UserEnums;
using ProjectChveniTema.Models;

namespace ProjectChveniTema.Data;

public class DataBase(DbContextOptions<DataBase> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<VerificationCode> VerificationCodes => Set<VerificationCode>();
    public DbSet<Balance> Balances => Set<Balance>();
    public DbSet<BalanceTransaction> BalanceTransactions => Set<BalanceTransaction>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<ListingVipPackage> ListingVipPackages => Set<ListingVipPackage>();
    public DbSet<ListingPackageOrder> ListingPackageOrders => Set<ListingPackageOrder>();
    public DbSet<WalletTopUp> WalletTopUps => Set<WalletTopUp>();
    public DbSet<SupportConversation> SupportConversations => Set<SupportConversation>();
    public DbSet<SupportMessage> SupportMessages => Set<SupportMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email)
                .IsUnique()
                .HasFilter("\"IsDeleted\" = false");
            e.Property(u => u.Email).HasMaxLength(256).IsRequired();

            e.Property(u => u.FirstName).HasMaxLength(100);
            e.Property(u => u.LastName).HasMaxLength(100);

            e.Property(u => u.VipLevel).HasConversion<string>().HasMaxLength(20);
            e.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);

            e.Property(u => u.PasswordHash).IsRequired();

            // რეიტინგის query-ებისთვის
            e.HasIndex(u => new { u.VipLevel, u.VipExpiresAt });

            e.HasOne(u => u.VerificationCode)
             .WithOne(v => v.User)
             .HasForeignKey<VerificationCode>(v => v.UserId);

            e.Ignore(u => u.FullName);
        });

        modelBuilder.Entity<Balance>(e =>
        {
            e.Property(balance => balance.Amount).HasPrecision(18, 2);
            e.HasIndex(balance => balance.UserId).IsUnique();
            e.HasOne(balance => balance.User).WithOne(user => user.Balance)
                .HasForeignKey<Balance>(balance => balance.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BalanceTransaction>(e =>
        {
            e.Property(transaction => transaction.Type).HasConversion<string>().HasMaxLength(30);
            e.Property(transaction => transaction.Amount).HasPrecision(18, 2);
            e.Property(transaction => transaction.BalanceAfter).HasPrecision(18, 2);
            e.Property(transaction => transaction.Note).HasMaxLength(300);
            e.HasOne(transaction => transaction.User).WithMany()
                .HasForeignKey(transaction => transaction.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(transaction => new { transaction.UserId, transaction.CreatedAt });
            e.HasIndex(transaction => transaction.OrderId);
        });

        modelBuilder.Entity<Category>(e =>
        {
            e.Property(c => c.CategoryName).HasMaxLength(100).IsRequired();
            e.HasIndex(c => c.CategoryName).IsUnique();
        });

        modelBuilder.Entity<Product>(e =>
        {
            e.Property(p => p.Title).HasMaxLength(200).IsRequired();
            e.Property(p => p.Description).HasMaxLength(4000);

            // enum-ები სტრინგად ბაზაში
            e.Property(p => p.DealType).HasConversion<string>().HasMaxLength(20);
            e.Property(p => p.PropertyType).HasConversion<string>().HasMaxLength(20);
            e.Property(p => p.Condition).HasConversion<string>().HasMaxLength(30);
            e.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(p => p.ListingVipLevel).HasConversion<string>().HasMaxLength(20);
            e.Property(p => p.ListingVipPackageCode).HasMaxLength(30);
            e.Property(p => p.ListingVipPlacement).HasMaxLength(100);

            e.Property(p => p.Price).HasPrecision(18, 2);
            e.Property(p => p.PledgeAmount).HasPrecision(18, 2);
            e.Property(p => p.Deposit).HasPrecision(18, 2);
            e.Property(p => p.AreaM2).HasPrecision(10, 2);
            e.Property(p => p.LandAreaM2).HasPrecision(10, 2);
            e.Property(p => p.Currency).HasMaxLength(3).IsRequired();

            e.Property(p => p.City).HasMaxLength(100);
            e.Property(p => p.District).HasMaxLength(100);
            e.Property(p => p.Address).HasMaxLength(300);

            // კატეგორიის წაშლა არ უნდა წაშლიდეს პროდუქტებს
            e.HasOne(p => p.Category)
             .WithMany(c => c.Products)
             .HasForeignKey(p => p.CategoryId)
             .OnDelete(DeleteBehavior.Restrict);

            // მომხმარებლის წაშლაც არ უნდა წაშლიდეს პროდუქტებს ავტომატურად
            e.HasOne(p => p.Owner)
             .WithMany(u => u.Products)
             .HasForeignKey(p => p.OwnerId)
             .OnDelete(DeleteBehavior.Restrict);

            // ფილტრაციისთვის
            e.HasIndex(p => p.CategoryId);
            e.HasIndex(p => p.OwnerId);
            e.HasIndex(p => new { p.Status, p.DealType, p.PropertyType });
            e.HasIndex(p => new { p.City, p.District });
            e.HasIndex(p => new { p.Status, p.City });
            e.HasIndex(p => new { p.Status, p.PropertyType });
            e.HasIndex(p => new { p.Status, p.IsPromoted, p.PromotedUntil, p.PublishedAt });
            e.HasIndex(p => new { p.Status, p.ListingVipLevel, p.ListingVipExpiresAt, p.PublishedAt });

            // აქტიური განცხადებების ვადისა და რეიტინგისთვის
            e.HasIndex(p => new { p.Status, p.ExpiresAt, p.PublishedAt });
        });

        modelBuilder.Entity<ProductImage>(e =>
        {
            e.Property(image => image.Url).HasMaxLength(500).IsRequired();
            e.Property(image => image.PublicId).HasMaxLength(255);
            e.HasOne(image => image.Product)
                .WithMany(product => product.Images)
                .HasForeignKey(image => image.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(image => new { image.ProductId, image.SortOrder });
        });

        modelBuilder.Entity<Order>(e =>
        {
            e.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(o => o.Currency).HasMaxLength(3).IsRequired();
            e.Property(o => o.PaymentReference).HasMaxLength(100);

            // PostgreSQL uses xmin as the row version for concurrent webhook updates.
            e.Property(o => o.RowVersion).IsRowVersion();

            e.HasOne(o => o.User)
             .WithMany(u => u.Orders)
             .HasForeignKey(o => o.UserId)
             .OnDelete(DeleteBehavior.Restrict);   // იუზერის წაშლა არ შლის ფინანსურ ისტორიას

            e.HasIndex(o => o.PaymentReference);
            e.HasIndex(o => new { o.UserId, o.Status });

            e.Ignore(o => o.TotalAmount);
        });

        modelBuilder.Entity<OrderItem>(e =>
        {
            e.Property(i => i.VipLevel).HasConversion<string>().HasMaxLength(20);
            e.Property(i => i.UnitPrice).HasPrecision(18, 2);

            e.HasOne(i => i.Order)
             .WithMany(o => o.Items)
             .HasForeignKey(i => i.OrderId)
             .OnDelete(DeleteBehavior.Cascade);

            e.Ignore(i => i.Total);
        });

        modelBuilder.Entity<ListingVipPackage>(e =>
        {
            e.Property(package => package.Code).HasMaxLength(30).IsRequired();
            e.Property(package => package.Name).HasMaxLength(50).IsRequired();
            e.Property(package => package.Level).HasConversion<string>().HasMaxLength(20);
            e.Property(package => package.Price).HasPrecision(18, 2);
            e.Property(package => package.Currency).HasMaxLength(3).IsRequired();
            e.Property(package => package.BenefitDescription).HasMaxLength(500).IsRequired();
            e.Property(package => package.Placement).HasMaxLength(100).IsRequired();
            e.HasIndex(package => package.Code).IsUnique();
            e.HasIndex(package => new { package.IsActive, package.SortOrder });
            e.HasData(ListingVipPackage.SeedData);
        });

        modelBuilder.Entity<ListingPackageOrder>(e =>
        {
            e.Property(order => order.Level).HasConversion<string>().HasMaxLength(20);
            e.Property(order => order.Price).HasPrecision(18, 2);
            e.Property(order => order.Currency).HasMaxLength(3).IsRequired();
            e.Property(order => order.PackageCodeSnapshot).HasMaxLength(30).IsRequired();
            e.Property(order => order.PackageNameSnapshot).HasMaxLength(50).IsRequired();
            e.Property(order => order.BenefitDescriptionSnapshot).HasMaxLength(500).IsRequired();
            e.Property(order => order.PlacementSnapshot).HasMaxLength(100).IsRequired();
            e.Property(order => order.Provider).HasConversion<string>().HasMaxLength(20);
            e.Property(order => order.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(order => order.ProviderReference).HasMaxLength(100);
            e.Property(order => order.RowVersion).IsRowVersion();
            e.HasOne(order => order.User).WithMany()
                .HasForeignKey(order => order.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(order => order.Product).WithMany()
                .HasForeignKey(order => order.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(order => order.Package).WithMany()
                .HasForeignKey(order => order.PackageId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(order => new { order.UserId, order.IdempotencyKey }).IsUnique();
            e.HasIndex(order => new { order.ProductId, order.Status });
            e.HasIndex(order => new { order.UserId, order.Status });
            e.HasIndex(order => order.ProviderReference);
        });

        modelBuilder.Entity<WalletTopUp>(e =>
        {
            e.Property(topUp => topUp.Amount).HasPrecision(18, 2);
            e.Property(topUp => topUp.Currency).HasMaxLength(3).IsRequired();
            e.Property(topUp => topUp.Provider).HasConversion<string>().HasMaxLength(20);
            e.Property(topUp => topUp.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(topUp => topUp.ProviderReference).HasMaxLength(100);
            e.HasOne(topUp => topUp.User).WithMany()
                .HasForeignKey(topUp => topUp.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(topUp => new { topUp.UserId, topUp.IdempotencyKey }).IsUnique();
            e.HasIndex(topUp => new { topUp.UserId, topUp.Status });
            e.HasIndex(topUp => topUp.ProviderReference);
        });
        modelBuilder.Entity<ProductLike>(e =>
        {
            // ერთმა იუზერმა ერთ განცხადებაზე მხოლოდ ერთი ლაიქი
            e.HasIndex(l => new { l.UserId, l.ProductId }).IsUnique();

            e.HasOne(l => l.User).WithMany().HasForeignKey(l => l.UserId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(l => l.Product).WithMany(p => p.Likes).HasForeignKey(l => l.ProductId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProductComment>(e =>
        {
            e.Property(c => c.Text).HasMaxLength(1000).IsRequired();

            e.HasOne(c => c.User).WithMany().HasForeignKey(c => c.UserId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.Product).WithMany(p => p.Comments).HasForeignKey(c => c.ProductId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(c => c.Parent).WithMany(c => c.Replies).HasForeignKey(c => c.ParentId)
             .OnDelete(DeleteBehavior.Restrict);   // SQL Server-ზე cascade ციკლს ქმნის

            e.HasIndex(c => new { c.ProductId, c.CreatedAt });
        });

        modelBuilder.Entity<Inquiry>(e =>
        {
            e.Property(i => i.Name).HasMaxLength(100).IsRequired();
            e.Property(i => i.Phone).HasMaxLength(20).IsRequired();
            e.Property(i => i.Message).HasMaxLength(1000);

            e.HasOne(i => i.Product).WithMany(p => p.Inquiries).HasForeignKey(i => i.ProductId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(i => new { i.ProductId, i.IsRead });
        });

        modelBuilder.Entity<SupportConversation>(e =>
        {
            e.Property(conversation => conversation.Subject).HasMaxLength(120).IsRequired();
            e.Property(conversation => conversation.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .HasDefaultValue(SupportConversationStatus.Open);

            e.HasOne(conversation => conversation.User)
                .WithMany()
                .HasForeignKey(conversation => conversation.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasMany(conversation => conversation.Messages)
                .WithOne(message => message.Conversation)
                .HasForeignKey(message => message.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(conversation => new { conversation.UserId, conversation.LastMessageAt });
            e.HasIndex(conversation => conversation.LastMessageAt);
        });

        modelBuilder.Entity<SupportMessage>(e =>
        {
            e.Property(message => message.SenderFirstName).HasMaxLength(100).IsRequired();
            e.Property(message => message.SenderLastName).HasMaxLength(100).IsRequired();
            e.Property(message => message.SenderEmail).HasMaxLength(256).IsRequired();
            e.Property(message => message.SenderRole).HasMaxLength(20).IsRequired();
            e.Property(message => message.Message).HasMaxLength(5000).IsRequired();

            e.HasOne(message => message.SenderUser)
                .WithMany()
                .HasForeignKey(message => message.SenderUserId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(message => new { message.ConversationId, message.CreatedAt });
        });
    }
}