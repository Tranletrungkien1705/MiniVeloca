using Microsoft.EntityFrameworkCore;
using MiniVeloca.Models;

namespace MiniVeloca.Data;

public sealed class VelocaDbContext : DbContext
{
    public const string PgSchema = "miniveloca";

    public VelocaDbContext(DbContextOptions<VelocaDbContext> options) : base(options) { }

    public DbSet<BtlBulletin> BtlBulletins => Set<BtlBulletin>();
    public DbSet<CarInsurance> CarInsurances => Set<CarInsurance>();
    public DbSet<CarGuaranteeClaim> CarGuaranteeClaims => Set<CarGuaranteeClaim>();
    public DbSet<DealerDiscountRule> DealerDiscounts => Set<DealerDiscountRule>();
    public DbSet<PriceSyncJobRun> PriceSyncJobRuns => Set<PriceSyncJobRun>();
    public DbSet<NetworkTenant> NetworkTenants => Set<NetworkTenant>();

    public DbSet<DealerContract> DealerContracts => Set<DealerContract>();
    public DbSet<SalesInvoice> SalesInvoices => Set<SalesInvoice>();
    public DbSet<HandoverMinutes> HandoverMinutes => Set<HandoverMinutes>();
    public DbSet<BorrowCommitment> BorrowCommitments => Set<BorrowCommitment>();
    public DbSet<CancellationMinutes> CancellationMinutes => Set<CancellationMinutes>();
    public DbSet<InventoryInbound> InventoryInbounds => Set<InventoryInbound>();

    public DbSet<LicensePackage> LicensePackages => Set<LicensePackage>();
    public DbSet<LicenseSubscription> LicenseSubscriptions => Set<LicenseSubscription>();
    public DbSet<OmniCampaign> OmniCampaigns => Set<OmniCampaign>();
    public DbSet<CallLog> CallLogs => Set<CallLog>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<EmailBatch> EmailBatches => Set<EmailBatch>();

    public DbSet<MstDealer> MstDealers => Set<MstDealer>();
    public DbSet<MstCustomer> MstCustomers => Set<MstCustomer>();
    public DbSet<MstCarModel> MstCarModels => Set<MstCarModel>();
    public DbSet<MstPrdPrice> MstPrdPrices => Set<MstPrdPrice>();
    public DbSet<MstCatalogEntry> MstCatalogEntries => Set<MstCatalogEntry>();
    public DbSet<MstColumnConfig> MstColumnConfigs => Set<MstColumnConfig>();
    public DbSet<VelocaUser> VelocaUsers => Set<VelocaUser>();

    /// <summary>Dữ liệu mẫu nạp theo lô, chưa đối chiếu được với nhau.</summary>
    internal bool SkipRules { get; set; }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        if (!SkipRules) await VelocaRules.CheckAsync(this, cancellationToken);
        return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        if (Database.IsNpgsql())
        {
            modelBuilder.HasDefaultSchema(PgSchema);
        }

        modelBuilder.Entity<BtlBulletin>().ToTable("BtlBulletins");
        modelBuilder.Entity<CarInsurance>().ToTable("CarInsurances");
        modelBuilder.Entity<CarGuaranteeClaim>().ToTable("CarGuaranteeClaims");
        modelBuilder.Entity<DealerDiscountRule>().ToTable("DealerDiscounts");
        modelBuilder.Entity<PriceSyncJobRun>().ToTable("PriceSyncJobRuns");
        modelBuilder.Entity<NetworkTenant>().ToTable("NetworkTenants");

        modelBuilder.Entity<DealerContract>().ToTable("DealerContracts");
        modelBuilder.Entity<SalesInvoice>().ToTable("SalesInvoices");
        modelBuilder.Entity<HandoverMinutes>().ToTable("HandoverMinutes");
        modelBuilder.Entity<BorrowCommitment>().ToTable("BorrowCommitments");
        modelBuilder.Entity<CancellationMinutes>().ToTable("CancellationMinutes");
        modelBuilder.Entity<InventoryInbound>().ToTable("InventoryInbounds");

        modelBuilder.Entity<LicensePackage>().ToTable("LicensePackages");
        modelBuilder.Entity<LicenseSubscription>().ToTable("LicenseSubscriptions");
        modelBuilder.Entity<OmniCampaign>().ToTable("OmniCampaigns");
        modelBuilder.Entity<CallLog>().ToTable("CallLogs");
        modelBuilder.Entity<SupportTicket>().ToTable("SupportTickets");
        modelBuilder.Entity<EmailBatch>().ToTable("EmailBatches");

        modelBuilder.Entity<MstDealer>().ToTable("MstDealers");
        modelBuilder.Entity<MstCustomer>().ToTable("MstCustomers");
        modelBuilder.Entity<MstCarModel>().ToTable("MstCarModels");
        modelBuilder.Entity<MstPrdPrice>().ToTable("MstPrdPrices");
        modelBuilder.Entity<MstCatalogEntry>().ToTable("MstCatalogEntries");
        modelBuilder.Entity<MstColumnConfig>().ToTable("MstColumnConfigs");
        modelBuilder.Entity<VelocaUser>().ToTable("VelocaUsers");

        modelBuilder.Entity<VelocaUser>().HasIndex(x => x.Email).IsUnique();
    }
}
