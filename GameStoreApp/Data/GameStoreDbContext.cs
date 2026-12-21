using GameStoreApp.Models;
using Microsoft.EntityFrameworkCore;

namespace GameStoreApp.Data;

public class GameStoreDbContext : DbContext
{
    private readonly bool _usePostgres;
    private readonly string _connectionString;

    public GameStoreDbContext()
    {
        _usePostgres = AppConfig.ActiveIsPostgreSql;
        _connectionString = _usePostgres
            ? AppConfig.Current.PostgreSqlConnection
            : AppConfig.GetSqliteConnectionString();
    }

    public GameStoreDbContext(bool usePostgres, string connectionString)
    {
        _usePostgres = usePostgres;
        _connectionString = connectionString;
    }

    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<Platform> Platforms => Set<Platform>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<Publisher> Publishers => Set<Publisher>();
    public DbSet<Game> Games => Set<Game>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<EmployeeRole> EmployeeRoles => Set<EmployeeRole>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<OrderStatus> OrderStatuses => Set<OrderStatus>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderPosition> OrderPositions => Set<OrderPosition>();
    public DbSet<ReportRecord> Reports => Set<ReportRecord>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            if (_usePostgres)
                optionsBuilder.UseNpgsql(_connectionString);
            else
                optionsBuilder.UseSqlite(_connectionString);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Genre>(e =>
        {
            e.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Platform>(e =>
        {
            e.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Country>(e =>
        {
            e.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Publisher>(e =>
        {
            e.HasOne(x => x.Country)
             .WithMany(c => c.Publishers)
             .HasForeignKey(x => x.IdCountry)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Game>(e =>
        {
            e.HasIndex(x => x.Article).IsUnique();
            e.Property(x => x.Price).HasPrecision(10, 2);

            e.HasOne(x => x.Genre)
             .WithMany(g => g.Games)
             .HasForeignKey(x => x.IdGenre)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Platform)
             .WithMany(p => p.Games)
             .HasForeignKey(x => x.IdPlatform)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Publisher)
             .WithMany(p => p.Games)
             .HasForeignKey(x => x.IdPublisher)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Customer>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Review>(e =>
        {
            e.HasOne(x => x.Customer)
             .WithMany(c => c.Reviews)
             .HasForeignKey(x => x.IdCustomer)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Game)
             .WithMany(g => g.Reviews)
             .HasForeignKey(x => x.IdGame)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EmployeeRole>(e =>
        {
            e.HasIndex(x => x.RoleName).IsUnique();
        });

        modelBuilder.Entity<Employee>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
            e.HasOne(x => x.Role)
             .WithMany(r => r.Employees)
             .HasForeignKey(x => x.IdRole)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderStatus>(e =>
        {
            e.HasIndex(x => x.StatusName).IsUnique();
        });

        modelBuilder.Entity<PaymentMethod>(e =>
        {
            e.HasIndex(x => x.MethodName).IsUnique();
        });

        modelBuilder.Entity<Order>(e =>
        {
            e.HasIndex(x => x.OrderNumber).IsUnique();
            e.Property(x => x.TotalAmount).HasPrecision(10, 2);

            e.HasOne(x => x.Customer)
             .WithMany(c => c.Orders)
             .HasForeignKey(x => x.IdCustomer)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Employee)
             .WithMany(emp => emp.Orders)
             .HasForeignKey(x => x.IdEmployee)
             .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(x => x.OrderStatus)
             .WithMany(s => s.Orders)
             .HasForeignKey(x => x.IdOrderStatus)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.PaymentMethod)
             .WithMany(pm => pm.Orders)
             .HasForeignKey(x => x.IdPaymentMethod)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderPosition>(e =>
        {
            e.Property(x => x.Price).HasPrecision(10, 2);

            e.HasOne(x => x.Game)
             .WithMany(g => g.OrderPositions)
             .HasForeignKey(x => x.IdGame)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Order)
             .WithMany(o => o.Positions)
             .HasForeignKey(x => x.IdOrder)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReportRecord>(e =>
        {
            e.HasOne(x => x.Employee)
             .WithMany(emp => emp.Reports)
             .HasForeignKey(x => x.IdEmployee)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
