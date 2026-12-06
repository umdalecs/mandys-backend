using Amazon.S3.Model;
using Mandys.Domain;
using Mandys.Infrastructure.Persistence.Records;
using Microsoft.EntityFrameworkCore;

namespace Mandys.Infrastructure;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<UserRecord> Users { get; set; }
    public DbSet<BranchRecord> Branches { get; set; }
    public DbSet<ProductRecord> Products { get; set; }
    public DbSet<DishRecord> Dishes { get; set; }
    public DbSet<DishProductRecord> DishProducts { get; set; }
    public DbSet<ComboRecord> Combos { get; set; }
    public DbSet<ComboDishRecord> ComboDishes { get; set; }
    public DbSet<ComboProductRecord> ComboProducts { get; set; }
    public DbSet<BranchStorageRecord> BranchStorages { get; set; }
    public DbSet<BranchStorageHistoryRecord> BranchStorageHistories { get; set; }
    public DbSet<BranchStorageHistoryProductRecord> BranchStorageHistoryProducts { get; set; }
    public DbSet<OrderRecord> Orders { get; set; }
    public DbSet<OrderProductRecord> OrderProducts { get; set; }
    public DbSet<OrderDishRecord> OrderDishes { get; set; }
    public DbSet<OrderComboRecord> OrderCombos { get; set; }
    public DbSet<CashRegisterTransactionRecord> CashRegisterTransactions { get; set; }
    public DbSet<CashRegisterReconciliationRecord> CashRegisterReconciliations { get; set; }
    public DbSet<EmployeeDiscountCodeRecord> EmployeeDiscountCodes { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<LogRecord> Logs { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSeeding((context, _) =>
        {

        });
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        _ = modelBuilder.Entity<UserRecord>(entity =>
        {
            entity.HasOne(u => u.Branch)
                .WithMany(b => b.Users)
                .HasForeignKey(u => u.BranchId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(u => u.BranchId);

            entity.HasIndex(u => u.Email).IsUnique();

            const string hash = "$argon2id$v=19$m=16,t=2,p=1$bWFuZHlzcG9z$C8kgZO6/V+MkFbWFE5pl9Q";
            var seededAt = new DateTime(2026, 9, 9, 0, 0, 0, DateTimeKind.Utc);

            entity.HasData(
                new
                {
                    Id = 1,
                    Email = "admin@mandyspos.com",
                    PasswordHash = hash,
                    FirstName = "Administrador",
                    FatherLastName = "Sistema",
                    Role = Roles.Administrator,
                    BranchId = (int?)null,
                    Points = 0m,
                    CreatedAt = seededAt,
                    UpdatedAt = seededAt,
                },
                new
                {
                    Id = 2,
                    Email = "cliente@mandyspos.com",
                    PasswordHash = hash,
                    FirstName = "Cliente",
                    FatherLastName = "Demo",
                    Role = Roles.Customer,
                    BranchId = (int?)null,
                    Points = 0m,
                    CreatedAt = seededAt,
                    UpdatedAt = seededAt,
                },
                new
                {
                    Id = 3,
                    Email = "operaciones@mandyspos.com",
                    PasswordHash = hash,
                    FirstName = "Gerente",
                    FatherLastName = "Operaciones",
                    Role = Roles.OpChief,
                    BranchId = (int?)null,
                    Points = 0m,
                    CreatedAt = seededAt,
                    UpdatedAt = seededAt,
                }
            );
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasOne<UserRecord>()
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(r => r.TokenHash).IsUnique();
        });

        modelBuilder.Entity<DishProductRecord>(entity =>
        {
            entity.HasOne(dp => dp.Dish)
                .WithMany(d => d.DishProducts)
                .HasForeignKey(dp => dp.DishId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(dp => dp.Product)
                .WithMany(p => p.DishProducts)
                .HasForeignKey(dp => dp.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(dp => dp.DishId);
            entity.HasIndex(dp => dp.ProductId);
        });

        modelBuilder.Entity<ComboDishRecord>(entity =>
        {
            entity.HasOne(cd => cd.Combo)
                .WithMany(c => c.ComboDishes)
                .HasForeignKey(cd => cd.ComboId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(cd => cd.Dish)
                .WithMany(d => d.ComboDishes)
                .HasForeignKey(cd => cd.DishId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(cd => cd.ComboId);
            entity.HasIndex(cd => cd.DishId);
        });

        modelBuilder.Entity<ComboProductRecord>(entity =>
        {
            entity.HasOne(cp => cp.Combo)
                .WithMany(c => c.ComboProducts)
                .HasForeignKey(cp => cp.ComboId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(cp => cp.Product)
                .WithMany(p => p.ComboProducts)
                .HasForeignKey(cp => cp.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(cp => cp.ComboId);
            entity.HasIndex(cp => cp.ProductId);
        });

        modelBuilder.Entity<ProductRecord>(entity =>
        {
            entity.HasIndex(p => p.Description).IsUnique();
        });

        modelBuilder.Entity<BranchStorageRecord>(entity =>
        {
            entity.HasOne(bs => bs.Branch)
                .WithMany(b => b.BranchStorages)
                .HasForeignKey(bs => bs.BranchId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(bs => bs.Product)
                .WithMany(p => p.BranchStorages)
                .HasForeignKey(bs => bs.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(bs => bs.BranchId);
            entity.HasIndex(bs => bs.ProductId);
            entity.HasIndex(bs => new { bs.BranchId, bs.ProductId });
        });

        modelBuilder.Entity<BranchStorageHistoryRecord>(entity =>
        {
            entity.HasOne(bsh => bsh.Branch)
                .WithMany(b => b.BranchStorageHistories)
                .HasForeignKey(bsh => bsh.BranchId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(bsh => bsh.BranchId);
            entity.HasIndex(bsh => new { bsh.BranchId, bsh.Folio });
        });

        modelBuilder.Entity<BranchStorageHistoryProductRecord>(entity =>
        {
            entity.HasOne(bshp => bshp.BranchStorageHistory)
                .WithMany(bsh => bsh.Products)
                .HasForeignKey(bshp => bshp.BranchStorageHistoryId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(bshp => bshp.Product)
                .WithMany(p => p.BranchStorageHistoryProducts)
                .HasForeignKey(bshp => bshp.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(bshp => bshp.BranchStorageHistoryId);
            entity.HasIndex(bshp => bshp.ProductId);
        });

        modelBuilder.Entity<OrderRecord>(entity =>
        {
            entity.HasOne(o => o.Branch)
                .WithMany(b => b.Orders)
                .HasForeignKey(o => o.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(o => o.CreatedByUser)
                .WithMany()
                .HasForeignKey(o => o.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(o => o.Customer)
                .WithMany()
                .HasForeignKey(o => o.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(o => o.Status)
                .HasDefaultValue(OrderStatuses.InPreparation);

            entity.Property(o => o.IsDelayed)
                .HasDefaultValue(false);

            entity.Property(o => o.DiscountPercentage)
                .HasDefaultValue(0m);

            entity.Property(o => o.DiscountAmount)
                .HasDefaultValue(0m);

            entity.HasIndex(o => o.BranchId);
            entity.HasIndex(o => o.CreatedByUserId);
            entity.HasIndex(o => o.CustomerId);
            entity.HasIndex(o => o.Status);
            entity.HasIndex(o => o.CreatedAt);
        });

        modelBuilder.Entity<OrderProductRecord>(entity =>
        {
            entity.HasOne(op => op.Order)
                .WithMany(o => o.OrderProducts)
                .HasForeignKey(op => op.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(op => op.Product)
                .WithMany(p => p.OrderProducts)
                .HasForeignKey(op => op.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(op => op.OrderId);
            entity.HasIndex(op => op.ProductId);
        });

        modelBuilder.Entity<OrderDishRecord>(entity =>
        {
            entity.HasOne(od => od.Order)
                .WithMany(o => o.OrderDishes)
                .HasForeignKey(od => od.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(od => od.Dish)
                .WithMany(d => d.OrderDishes)
                .HasForeignKey(od => od.DishId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(od => od.OrderId);
            entity.HasIndex(od => od.DishId);
        });

        modelBuilder.Entity<OrderComboRecord>(entity =>
        {
            entity.HasOne(oc => oc.Order)
                .WithMany(o => o.OrderCombos)
                .HasForeignKey(oc => oc.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(oc => oc.Combo)
                .WithMany(c => c.OrderCombos)
                .HasForeignKey(oc => oc.ComboId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(oc => oc.OrderId);
            entity.HasIndex(oc => oc.ComboId);
        });

        modelBuilder.Entity<CashRegisterTransactionRecord>(entity =>
        {
            entity.HasOne(dt => dt.Branch)
                .WithMany(b => b.CashRegisterTransactions)
                .HasForeignKey(dt => dt.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(dt => dt.User)
                .WithMany()
                .HasForeignKey(dt => dt.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(dt => dt.Order)
                .WithOne(o => o.CashRegisterTransaction)
                .HasForeignKey<CashRegisterTransactionRecord>(dt => dt.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(dt => new { dt.BranchId, dt.UserId });
            entity.HasIndex(dt => dt.BranchId);
            entity.HasIndex(dt => dt.UserId);
            entity.HasIndex(dt => dt.OrderId).IsUnique();
            entity.HasIndex(dt => dt.Type);
            entity.HasIndex(dt => dt.CreatedAt);
        });

        modelBuilder.Entity<CashRegisterReconciliationRecord>(entity =>
        {
            entity.HasOne(dr => dr.Branch)
                .WithMany()
                .HasForeignKey(dr => dr.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(dr => dr.User)
                .WithMany()
                .HasForeignKey(dr => dr.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(dr => dr.PerformedByUser)
                .WithMany()
                .HasForeignKey(dr => dr.PerformedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(dr => dr.ResolvedByUser)
                .WithMany()
                .HasForeignKey(dr => dr.ResolvedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(dr => dr.AdjustmentTransaction)
                .WithOne()
                .HasForeignKey<CashRegisterReconciliationRecord>(dr => dr.AdjustmentTransactionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(dr => new { dr.BranchId, dr.UserId });
            entity.HasIndex(dr => dr.BranchId);
            entity.HasIndex(dr => dr.UserId);
            entity.HasIndex(dr => dr.Status);
            entity.HasIndex(dr => dr.CreatedAt);
            entity.HasIndex(dr => dr.AdjustmentTransactionId).IsUnique();
        });

        modelBuilder.Entity<EmployeeDiscountCodeRecord>(entity =>
        {
            entity.HasIndex(c => c.Code);
            entity.HasIndex(c => c.ExpiresAt);
        });

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(Record).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = System.Linq.Expressions.Expression.Parameter(entityType.ClrType, "e");
                var property = System.Linq.Expressions.Expression.Property(parameter, nameof(Record.DeletedAt));
                var nullConstant = System.Linq.Expressions.Expression.Constant(null, typeof(DateTime?));
                var filter = System.Linq.Expressions.Expression.Lambda(System.Linq.Expressions.Expression.Equal(property, nullConstant), parameter);
                entityType.SetQueryFilter(filter);
            }
        }
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<Record>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = DateTime.UtcNow;
                entry.Entity.UpdatedAt = DateTime.UtcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = DateTime.UtcNow;
            }
            else if (entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                entry.Entity.DeletedAt = DateTime.UtcNow;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
