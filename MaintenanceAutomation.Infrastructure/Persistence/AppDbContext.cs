using Microsoft.EntityFrameworkCore;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Domain.Entities;
using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    private readonly ICurrentCompanyProvider? _companyProvider;
    private readonly ICurrentUserService? _currentUserService;

    public AppDbContext(
        DbContextOptions<AppDbContext> options,
        ICurrentCompanyProvider? companyProvider = null,
        ICurrentUserService? currentUserService = null)
        : base(options)
    {
        _companyProvider = companyProvider;
        _currentUserService = currentUserService;
    }

    public DbSet<Company>               Companies               => Set<Company>();
    public DbSet<Customer>              Customers               => Set<Customer>();
    public DbSet<Device>                Devices                 => Set<Device>();
    public DbSet<ElevatorDetail>        ElevatorDetails         => Set<ElevatorDetail>();
    public DbSet<BoilerDetail>          BoilerDetails           => Set<BoilerDetail>();
    public DbSet<WaterPurifierDetail>   WaterPurifierDetails    => Set<WaterPurifierDetail>();
    public DbSet<MaintenanceRecord>     MaintenanceRecords      => Set<MaintenanceRecord>();
    public DbSet<MaintenanceCostItem>   MaintenanceCostItems    => Set<MaintenanceCostItem>();
    public DbSet<AppUser>               AppUsers                => Set<AppUser>();
    
    public DbSet<ServiceOrder>          ServiceOrders           => Set<ServiceOrder>();
    public DbSet<ServiceOrderCostItem>  ServiceOrderCostItems   => Set<ServiceOrderCostItem>();
    public DbSet<NotificationLog>       NotificationLogs        => Set<NotificationLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        modelBuilder.Entity<Device>()
            .Property(d => d.Category)
            .HasColumnName("Category")
            .HasConversion<int>()
            .HasDefaultValue(DeviceCategory.Elevator);

        modelBuilder.Entity<ElevatorDetail>(e =>
        {
            e.ToTable("ElevatorDetails");
            e.HasKey(x => x.DeviceId);
            e.HasOne(x => x.Device)
             .WithOne(d => d.ElevatorDetail)
             .HasForeignKey<ElevatorDetail>(x => x.DeviceId)
             .OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.CapacityKg).HasPrecision(8, 2);
        });

        modelBuilder.Entity<BoilerDetail>(b =>
        {
            b.ToTable("BoilerDetails");
            b.HasKey(x => x.DeviceId);
            b.HasOne(x => x.Device)
             .WithOne(d => d.BoilerDetail)
             .HasForeignKey<BoilerDetail>(x => x.DeviceId)
             .OnDelete(DeleteBehavior.Cascade);
            b.Property(x => x.FuelType).HasConversion<int>();
        });

        modelBuilder.Entity<WaterPurifierDetail>(w =>
        {
            w.ToTable("WaterPurifierDetails");
            w.HasKey(x => x.DeviceId);
            w.HasOne(x => x.Device)
             .WithOne(d => d.WaterPurifierDetail)
             .HasForeignKey<WaterPurifierDetail>(x => x.DeviceId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Customer>()
            .HasOne(c => c.Company)
            .WithMany(co => co.Customers)
            .HasForeignKey(c => c.CompanyId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Customer>()
            .HasQueryFilter(c =>
                (_companyProvider == null || _companyProvider.CompanyId == null || c.CompanyId == _companyProvider.CompanyId) &&
                (_currentUserService == null || 
                 !_currentUserService.IsAuthenticated ||
                 _currentUserService.Role == UserRole.Admin ||
                 (_currentUserService.Role == UserRole.ShopOwner && c.OwnerUserId == _currentUserService.UserId) ||
                 (_currentUserService.Role == UserRole.Technician && c.OwnerUserId == _currentUserService.OwnerUserId))
            );

        modelBuilder.Entity<Customer>()
            .HasOne(c => c.OwnerUser)
            .WithMany()
            .HasForeignKey(c => c.OwnerUserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<MaintenanceCostItem>(mci =>
        {
            mci.ToTable("MaintenanceCostItems");
            mci.HasKey(x => x.Id);
            mci.Property(x => x.Amount).HasPrecision(18, 2);
            mci.HasOne(x => x.MaintenanceRecord)
               .WithMany(mr => mr.CostItems)
               .HasForeignKey(x => x.MaintenanceRecordId)
               .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MaintenanceRecord>()
            .Property(mr => mr.PersonnelCost)
            .HasPrecision(18, 2)
            .IsRequired(false);

        modelBuilder.Entity<MaintenanceRecord>()
            .Property(mr => mr.ChargedServiceFee)
            .HasPrecision(18, 2)
            .IsRequired(false);

        modelBuilder.Entity<MaintenanceRecord>()
            .Property(mr => mr.Type)
            .HasConversion<int>()
            .HasDefaultValue(MaintenanceRecordType.PreventiveMaintenance);

        modelBuilder.Entity<MaintenanceRecord>()
            .Property(mr => mr.Status)
            .HasConversion<int>()
            .HasDefaultValue(MaintenanceStatus.Planned);

        modelBuilder.Entity<MaintenanceRecord>()
            .HasOne(mr => mr.CreatedByUser)
            .WithMany()
            .HasForeignKey(mr => mr.CreatedByUserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<MaintenanceRecord>()
            .HasOne(mr => mr.AssignedTechnician)
            .WithMany()
            .HasForeignKey(mr => mr.AssignedTechnicianUserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<MaintenanceRecord>()
            .HasIndex(mr => mr.Status);

        modelBuilder.Entity<MaintenanceRecord>()
            .HasIndex(mr => new { mr.AssignedTechnicianUserId, mr.Status });

        modelBuilder.Entity<AppUser>(u =>
        {
            u.ToTable("AppUsers");
            u.HasIndex(x => x.Email).IsUnique();
            u.Property(x => x.Role).HasConversion<int>();
            u.Property(x => x.FullName).HasMaxLength(200);
            u.Property(x => x.Email).HasMaxLength(200);

            u.HasOne(x => x.OwnerUser)
             .WithMany()
             .HasForeignKey(x => x.OwnerUserId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.Restrict);

            u.HasIndex(x => new { x.Role, x.OwnerUserId });
        });

        modelBuilder.Entity<ServiceOrder>()
            .HasOne(so => so.MaintenanceRecord)
            .WithOne(mr => mr.ServiceOrder)
            .HasForeignKey<ServiceOrder>(so => so.MaintenanceRecordId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<ServiceOrder>()
            .HasIndex(so => so.MaintenanceRecordId)
            .IsUnique()
            .HasFilter("[MaintenanceRecordId] IS NOT NULL");

        modelBuilder.Entity<NotificationLog>()
            .HasIndex(n => new { n.DeviceId, n.Type, n.TargetDueDate })
            .IsUnique()
            .HasFilter("[TargetDueDate] IS NOT NULL");
    }

    public async Task ApplyStartupDataFixesAsync()
    {
        await Database.ExecuteSqlRawAsync(
            "UPDATE Devices SET Category = 1 WHERE Category IS NULL OR Category = 0");
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var entries = ChangeTracker.Entries<Domain.Entities.BaseEntity>()
            .Where(e => e.State == EntityState.Modified);

        foreach (var entry in entries)
            entry.Entity.UpdatedAt = DateTime.UtcNow;

        return base.SaveChangesAsync(cancellationToken);
    }
}
