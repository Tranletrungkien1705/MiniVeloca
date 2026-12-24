using System.ComponentModel.DataAnnotations;

namespace MiniVeloca.Models;

// ==========================================
// 1. VINACORE VELOCA CORE
// ==========================================

public sealed class BtlBulletin
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string BulletinNo { get; set; } = string.Empty;
    public string BulletinNoUser { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string BulletinType { get; set; } = "Service"; // Recall | Service | Campaign
    public string DateExpired { get; set; } = string.Empty;
    public string Status { get; set; } = "Published"; // Draft | Published | Closed
    public string Remark { get; set; } = string.Empty;
    public string FileNameAttachment { get; set; } = string.Empty;
    public string VinListJson { get; set; } = "[]";
    public string PartListJson { get; set; } = "[]";
    public int VinCount { get; set; }
    public int PartCount { get; set; }
    public string CreatedBy { get; set; } = "system";
    public string UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow.ToString("O");
}

public sealed class CarInsurance
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string InsContractNo { get; set; } = string.Empty;
    public string PlateNoSys { get; set; } = string.Empty;
    public string PlateNo { get; set; } = string.Empty;
    public string VIN { get; set; } = string.Empty;
    public string BrandCode { get; set; } = "VELOCA";
    public string ProductGrpCode { get; set; } = string.Empty;
    public int ManufactureYear { get; set; } = 2025;
    public int QtySeats { get; set; } = 5;
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string InsCode { get; set; } = string.Empty;
    public string InsName { get; set; } = string.Empty;
    public string InsStartDate { get; set; } = string.Empty;
    public string InsEndDate { get; set; } = string.Empty;
    public decimal PremiumAmount { get; set; }
    public string ContactStatus { get; set; } = "NOTYET"; // ALREADY | NO | NOTYET
    public string RenewalStatus { get; set; } = "0"; // 0 | 1
    public string FlagActive { get; set; } = "1";
    public string Remark { get; set; } = string.Empty;
}

public sealed class CarGuaranteeClaim
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string CarGrtNo { get; set; } = string.Empty;
    public string PlateNo { get; set; } = string.Empty;
    public string VIN { get; set; } = string.Empty;
    public string BrandCode { get; set; } = "VELOCA";
    public string ProductGrpCode { get; set; } = string.Empty;
    public string ProductCode { get; set; } = string.Empty;
    public string ColorCode { get; set; } = string.Empty;
    public string DealerCode { get; set; } = string.Empty;
    public string IssueDesc { get; set; } = string.Empty;
    public decimal ClaimAmount { get; set; }
    public string ClaimStatus { get; set; } = "Pending"; // Pending | Approved | Completed
    public string CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow.ToString("O");
}

public sealed class DealerDiscountRule
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string DiscountCode { get; set; } = string.Empty;
    public string DealerCode { get; set; } = string.Empty;
    public string DealerName { get; set; } = string.Empty;
    public string ModelCode { get; set; } = string.Empty;
    public string DiscountType { get; set; } = "Percent"; // Percent | Fixed
    public decimal DiscountRate { get; set; }
    public decimal DiscountAmount { get; set; }
    public string EffDateStart { get; set; } = string.Empty;
    public string EffDateEnd { get; set; } = string.Empty;
    public string FlagActive { get; set; } = "1";
    public string Remark { get; set; } = string.Empty;
}

public sealed class PriceSyncJobRun
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string JobCode { get; set; } = string.Empty;
    public string TriggeredBy { get; set; } = "Scheduler";
    public int SkusProcessed { get; set; }
    public int PricesUpdated { get; set; }
    public int DurationMs { get; set; }
    public string Status { get; set; } = "Completed";
    public string Summary { get; set; } = string.Empty;
    public string ExecutedAtUtc { get; set; } = DateTimeOffset.UtcNow.ToString("O");
}

public sealed class NetworkTenant
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string NetworkId { get; set; } = string.Empty;
    public string OrgId { get; set; } = string.Empty;
    public string NetworkName { get; set; } = string.Empty;
    public string TaxCode { get; set; } = string.Empty;
    public string ProvinceCode { get; set; } = string.Empty;
    public string PackageCode { get; set; } = string.Empty;
    public string DbShard { get; set; } = "miniveloca-pg-01";
    public string AdminEmail { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public string CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow.ToString("O");
}

// ==========================================
// 2. VELOCA.IDEALER OPERATIONS
// ==========================================

public sealed class DealerContract
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string ContractNo { get; set; } = string.Empty; // ma_hd
    public string ContractName { get; set; } = string.Empty; // ten_hd
    public string ContractType { get; set; } = "Cá nhân"; // loai_hd
    public string ContractDate { get; set; } = string.Empty; // ngay_hd
    public string DealerCode { get; set; } = string.Empty;
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public string ColorExtNameVN { get; set; } = string.Empty;
    public string VIN { get; set; } = string.Empty;
    public decimal DepositAmount { get; set; } // tien_dc
    public decimal SubTotalBeforeVat { get; set; } // sum_hh_tr_vat
    public decimal VatAmount { get; set; } // sum_vat
    public decimal TotalAfterVat { get; set; } // sum_sau_vat
    public decimal OtherCost { get; set; } // sum_cp_khac
    public decimal PromoAmount { get; set; } // sum_kmai
    public decimal RegFee { get; set; } // sum_phi_dkxe
    public string SalesPerson { get; set; } = string.Empty; // nvbh
    public string Status { get; set; } = "Signed"; // Draft | Signed | Delivered | Cancelled
}

public sealed class SalesInvoice
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string InvoiceNo { get; set; } = string.Empty; // so_ct
    public string SerialNo { get; set; } = string.Empty; // so_seri
    public string InvoiceDate { get; set; } = string.Empty; // ngay_ct
    public string ContractNo { get; set; } = string.Empty;
    public string TaxCode { get; set; } = string.Empty; // ma_so_thue
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public int Qty { get; set; } = 1; // t_so_luong
    public decimal SubTotal { get; set; } // t_tien_nt0
    public decimal TaxAmount { get; set; } // t_thue_nt
    public decimal TotalAmount { get; set; } // t_tt
    public string Status { get; set; } = "Issued"; // Issued | Paid | Cancelled
    public string Description { get; set; } = string.Empty; // dien_giai
}

public sealed class HandoverMinutes
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string HandoverNo { get; set; } = string.Empty;
    public string DlrContractNo { get; set; } = string.Empty;
    public string DealerName { get; set; } = string.Empty;
    public string CompanyAddress { get; set; } = string.Empty;
    public string AuthorizeSignCtrName { get; set; } = string.Empty;
    public string DealerPhoneNo { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhoneNo { get; set; } = string.Empty;
    public string CustomerAddress { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public string ColorExtNameVN { get; set; } = string.Empty;
    public string VIN { get; set; } = string.Empty;
    public string EngineNo { get; set; } = string.Empty;
    public string ChecklistJson { get; set; } = "{}";
    public string PromotionalGifts { get; set; } = string.Empty;
    public string OtherNotes { get; set; } = string.Empty;
    public bool FlagTestDrive { get; set; } = true;
    public string UserAuthorization { get; set; } = string.Empty;
    public string HandoverDate { get; set; } = string.Empty;
    public string Status { get; set; } = "Signed";
}

public sealed class BorrowCommitment
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string BorrowNo { get; set; } = string.Empty;
    public string DealerName { get; set; } = string.Empty;
    public string CompanyAddress { get; set; } = string.Empty;
    public string DealerPhoneNo { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string DlrContractNo { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public string ColorExtNameVN { get; set; } = string.Empty;
    public string ContractType { get; set; } = "Trả thẳng";
    public decimal UnitPrice { get; set; }
    public decimal TotalPmtVal { get; set; }
    public string VIN { get; set; } = string.Empty;
    public string BrReason { get; set; } = string.Empty;
    public string BrFromDate { get; set; } = string.Empty;
    public string BrToDate { get; set; } = string.Empty;
    public string SalesAdvisor { get; set; } = string.Empty;
    public string UserAuthorization { get; set; } = string.Empty;
    public string Status { get; set; } = "Active"; // Active | Returned | Overdue
}

public sealed class CancellationMinutes
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string CancelCtrNo { get; set; } = string.Empty;
    public string CancelCtrTypeName { get; set; } = "Thanh lý theo thỏa thuận";
    public string DealerName { get; set; } = string.Empty;
    public string CompanyAddress { get; set; } = string.Empty;
    public string TaxCode { get; set; } = string.Empty;
    public string AuthorizeSignCtrName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhoneNo { get; set; } = string.Empty;
    public string CustomerAddress { get; set; } = string.Empty;
    public string IDCardNo { get; set; } = string.Empty;
    public string DlrContractNo { get; set; } = string.Empty;
    public string ContractDate { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public string ColorExtNameVN { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public string CancelReason { get; set; } = string.Empty;
    public decimal TotalPmtVal { get; set; }
    public decimal DepositRefundVal { get; set; }
    public string BankAccountNo { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
    public string CancelDate { get; set; } = string.Empty;
    public string Status { get; set; } = "Approved";
}

public sealed class InventoryInbound
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string InvInNo { get; set; } = string.Empty;
    public string InvCodeInActual { get; set; } = string.Empty;
    public string InvName { get; set; } = string.Empty;
    public string ProductCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Qty { get; set; } = 1;
    public decimal UnitPriceIn { get; set; }
    public decimal DiscountVal { get; set; }
    public decimal ValInAfterDesc { get; set; }
    public string UnitCode { get; set; } = "Chiếc";
    public string QRCode { get; set; } = string.Empty;
    public string BoxNo { get; set; } = string.Empty;
    public string CanNo { get; set; } = string.Empty;
    public string ProductLotNo { get; set; } = string.Empty;
    public string SerialNo { get; set; } = string.Empty;
    public string ShiftInCode { get; set; } = "CA-01";
    public string UserKCS { get; set; } = string.Empty;
    public string Status { get; set; } = "Completed";
    public string InboundDate { get; set; } = string.Empty;
}

// ==========================================
// 3. VELOCAPORTAL CRM & LICENSING
// ==========================================

public sealed class LicensePackage
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string PackageCode { get; set; } = string.Empty;
    public string PackageName { get; set; } = string.Empty;
    public string LicenseType { get; set; } = "Dealer"; // Dealer | Enterprise | CRM
    public string SubscriptionType { get; set; } = "Yearly"; // Free | Monthly | Yearly | OneTime
    public decimal MonthlyPrice { get; set; }
    public int MaxUsers { get; set; } = 25;
    public int MaxMonthlyCalls { get; set; } = 5000;
    public string Description { get; set; } = string.Empty;
    public string FlagActive { get; set; } = "1";
}

public sealed class LicenseSubscription
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string OrderNo { get; set; } = string.Empty;
    public string OrgId { get; set; } = string.Empty;
    public string DealerName { get; set; } = string.Empty;
    public string PackageCode { get; set; } = string.Empty;
    public string PackageName { get; set; } = string.Empty;
    public string SubscriptionType { get; set; } = "Yearly";
    public string DiscountCode { get; set; } = string.Empty;
    public decimal TotalCost { get; set; }
    public string PaymentStatus { get; set; } = "Paid";
    public string OrderStatus { get; set; } = "Active"; // Pending | Approved | Active | Expired
    public string StartDate { get; set; } = string.Empty;
    public string EndDate { get; set; } = string.Empty;
    public int UsedSeats { get; set; }
    public int QuotaLimit { get; set; }
}

public sealed class OmniCampaign
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string CampaignCode { get; set; } = string.Empty;
    public string CampaignName { get; set; } = string.Empty;
    public string CampaignTypeName { get; set; } = string.Empty;
    public string DTimeStart { get; set; } = string.Empty;
    public string DTimeEnd { get; set; } = string.Empty;
    public int MaxCall { get; set; } = 500;
    public decimal CallRate { get; set; }
    public decimal CustomerRate { get; set; }
    public int QtyCustomer { get; set; }
    public string CampaignStatus { get; set; } = "Running"; // Draft | Running | Paused | Finished
    public string ListAgentName { get; set; } = string.Empty;
    public string CampaignDesc { get; set; } = string.Empty;
}

public sealed class CallLog
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string CallId { get; set; } = string.Empty;
    public string CampaignCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string RemoteNumber { get; set; } = string.Empty;
    public string CallType { get; set; } = "Outbound";
    public string State { get; set; } = "Answered"; // Answered | Missed | Busy
    public int TalkTimeSeconds { get; set; }
    public string AgentUserName { get; set; } = string.Empty;
    public string StartDTime { get; set; } = string.Empty;
    public string EndReason { get; set; } = "NormalClearing";
}

public sealed class SupportTicket
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string TicketCode { get; set; } = string.Empty;
    public string TicketName { get; set; } = string.Empty;
    public string TicketDetail { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhoneNo { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string TicketType { get; set; } = "Bảo hành / Kỹ thuật";
    public string TicketPriority { get; set; } = "Normal"; // Low | Normal | High | Urgent
    public string TicketStatus { get; set; } = "Processing"; // New | Processing | Overdue | Closed
    public string AgentName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = "CSKH Toàn quốc";
    public string SLALevel { get; set; } = "SLA-4H";
    public string TicketDeadline { get; set; } = string.Empty;
    public string TicketWarning { get; set; } = "Trong hạn";
}

public sealed class EmailBatch
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string BatchCode { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public int RecipientCount { get; set; }
    public int SentCount { get; set; }
    public decimal OpenRate { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public string SentAtUtc { get; set; } = string.Empty;
    public string BodySummary { get; set; } = string.Empty;
}

// ==========================================
// 4. MASTER DATA HUB & AUTH USERS
// ==========================================

public sealed class MstDealer
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string DLCode { get; set; } = string.Empty;
    public string DLName { get; set; } = string.Empty;
    public string DLType { get; set; } = "Đại lý 3S";
    public string DLLevel { get; set; } = "Cấp 1";
    public string ProvinceName { get; set; } = string.Empty;
    public string DLAddress { get; set; } = string.Empty;
    public string DLPresentBy { get; set; } = string.Empty;
    public string DLGovIDNumber { get; set; } = string.Empty;
    public string DLEmail { get; set; } = string.Empty;
    public string DLPhoneNo { get; set; } = string.Empty;
    public string FlagActive { get; set; } = "1";
    public string Remark { get; set; } = string.Empty;
}

public sealed class MstCustomer
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerType { get; set; } = "Cá nhân"; // Cá nhân | Doanh nghiệp | Bảo hiểm
    public string Gender { get; set; } = "Nam";
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string TaxCode { get; set; } = string.Empty;
    public string ProvinceName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string DealerCode { get; set; } = string.Empty;
    public string FlagActive { get; set; } = "1";
}

public sealed class MstCarModel
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string ModelCode { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public string BrandCode { get; set; } = "VELOCA";
    public string Segment { get; set; } = "SUV";
    public string EngineSpec { get; set; } = string.Empty;
    public int Seats { get; set; } = 5;
    public int WarrantyMonths { get; set; } = 60;
    public decimal BaseRetailPrice { get; set; }
    public string FlagActive { get; set; } = "1";
}

public sealed class MstPrdPrice
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string PrdPriceCode { get; set; } = string.Empty;
    public string PrdPriceName { get; set; } = string.Empty;
    public string ProductCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public decimal DealerPrice { get; set; }
    public decimal RetailPrice { get; set; }
    public string EffDateStart { get; set; } = string.Empty;
    public string EffDateEnd { get; set; } = string.Empty;
    public string FlagActive { get; set; } = "1";
    public string LastSyncAtUtc { get; set; } = DateTimeOffset.UtcNow.ToString("O");
}

public sealed class MstCatalogEntry
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string CatalogType { get; set; } = "Bank"; // Bank | Area | Engineer
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ParentCode { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DetailValue { get; set; } = string.Empty;
    public string FlagActive { get; set; } = "1";
    public string Remark { get; set; } = string.Empty;
}

public sealed class MstColumnConfig
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string TableName { get; set; } = string.Empty;
    public string ColumnName { get; set; } = string.Empty;
    public string ColumnFormat { get; set; } = "Text";
    public string ColumnDesc { get; set; } = string.Empty;
    public int DisplayOrder { get; set; } = 1;
    public bool IsVisible { get; set; } = true;
    public string FlagActive { get; set; } = "1";
}

public sealed class VelocaUser
{
    [Key] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Role { get; set; } = "Sales";
    public string PasswordHash { get; set; } = string.Empty;
    public string DealerCode { get; set; } = "DL-HN01";
    public bool ConsentProfileAndLogin { get; set; }
    public bool ConsentPreferencesAndAiHistory { get; set; }
    public string PolicyVersion { get; set; } = "2026.1";
    public string CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow.ToString("O");
}
