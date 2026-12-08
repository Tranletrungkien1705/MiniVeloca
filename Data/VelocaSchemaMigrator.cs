using System.Data;
using Microsoft.EntityFrameworkCore;
using VinaCore.Core.Data;

namespace MiniVeloca.Data;

/// <summary>
/// Idempotent ADO.NET DbCommand DDL migrator for both PostgreSQL (schema miniveloca) and SQLite.
/// Uses VinaSafeMigrator.ExecuteDdlAsync directly (zero ExecuteSqlRawAsync).
/// </summary>
public static class VelocaSchemaMigrator
{
    public static async Task EnsureSchemaAsync(VelocaDbContext db, CancellationToken ct = default)
    {
        var isPostgres = db.Database.IsNpgsql();
        var conn = db.Database.GetDbConnection();
        var shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
        {
            await conn.OpenAsync(ct);
        }

        try
        {
            if (isPostgres)
            {
                await VinaSafeMigrator.ExecuteDdlAsync(conn, $"CREATE SCHEMA IF NOT EXISTS \"{VelocaDbContext.PgSchema}\";", ct);
            }

            string T(string table) => isPostgres ? $"\"{VelocaDbContext.PgSchema}\".\"{table}\"" : $"\"{table}\"";
            var pkType = isPostgres ? "VARCHAR(64) PRIMARY KEY" : "TEXT PRIMARY KEY";
            var decType = isPostgres ? "NUMERIC(18,2) NOT NULL DEFAULT 0" : "NUMERIC NOT NULL DEFAULT 0";
            var boolTrue = isPostgres ? "BOOLEAN NOT NULL DEFAULT TRUE" : "INTEGER NOT NULL DEFAULT 1";
            var boolFalse = isPostgres ? "BOOLEAN NOT NULL DEFAULT FALSE" : "INTEGER NOT NULL DEFAULT 0";

            var emptyJson = "'{}'";
            var emptyArr = "'[]'";

            var statements = new[]
            {
                $"""
                CREATE TABLE IF NOT EXISTS {T("BtlBulletins")} (
                    "Id" {pkType},
                    "BulletinNo" TEXT NOT NULL,
                    "BulletinNoUser" TEXT NOT NULL,
                    "Title" TEXT NOT NULL,
                    "BulletinType" TEXT NOT NULL,
                    "DateExpired" TEXT NOT NULL,
                    "Status" TEXT NOT NULL,
                    "Remark" TEXT NOT NULL,
                    "FileNameAttachment" TEXT NOT NULL,
                    "VinListJson" TEXT NOT NULL DEFAULT {emptyArr},
                    "PartListJson" TEXT NOT NULL DEFAULT {emptyArr},
                    "VinCount" INTEGER NOT NULL DEFAULT 0,
                    "PartCount" INTEGER NOT NULL DEFAULT 0,
                    "CreatedBy" TEXT NOT NULL,
                    "UpdatedAtUtc" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("CarInsurances")} (
                    "Id" {pkType},
                    "InsContractNo" TEXT NOT NULL,
                    "PlateNoSys" TEXT NOT NULL,
                    "PlateNo" TEXT NOT NULL,
                    "VIN" TEXT NOT NULL,
                    "BrandCode" TEXT NOT NULL,
                    "ProductGrpCode" TEXT NOT NULL,
                    "ManufactureYear" INTEGER NOT NULL DEFAULT 2025,
                    "QtySeats" INTEGER NOT NULL DEFAULT 5,
                    "CustomerCode" TEXT NOT NULL,
                    "CustomerName" TEXT NOT NULL,
                    "CustomerPhone" TEXT NOT NULL,
                    "InsCode" TEXT NOT NULL,
                    "InsName" TEXT NOT NULL,
                    "InsStartDate" TEXT NOT NULL,
                    "InsEndDate" TEXT NOT NULL,
                    "PremiumAmount" {decType},
                    "ContactStatus" TEXT NOT NULL,
                    "RenewalStatus" TEXT NOT NULL,
                    "FlagActive" TEXT NOT NULL,
                    "Remark" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("CarGuaranteeClaims")} (
                    "Id" {pkType},
                    "CarGrtNo" TEXT NOT NULL,
                    "PlateNo" TEXT NOT NULL,
                    "VIN" TEXT NOT NULL,
                    "BrandCode" TEXT NOT NULL,
                    "ProductGrpCode" TEXT NOT NULL,
                    "ProductCode" TEXT NOT NULL,
                    "ColorCode" TEXT NOT NULL,
                    "DealerCode" TEXT NOT NULL,
                    "IssueDesc" TEXT NOT NULL,
                    "ClaimAmount" {decType},
                    "ClaimStatus" TEXT NOT NULL,
                    "CreatedAtUtc" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("DealerDiscounts")} (
                    "Id" {pkType},
                    "DiscountCode" TEXT NOT NULL,
                    "DealerCode" TEXT NOT NULL,
                    "DealerName" TEXT NOT NULL,
                    "ModelCode" TEXT NOT NULL,
                    "DiscountType" TEXT NOT NULL,
                    "DiscountRate" {decType},
                    "DiscountAmount" {decType},
                    "EffDateStart" TEXT NOT NULL,
                    "EffDateEnd" TEXT NOT NULL,
                    "FlagActive" TEXT NOT NULL,
                    "Remark" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("PriceSyncJobRuns")} (
                    "Id" {pkType},
                    "JobCode" TEXT NOT NULL,
                    "TriggeredBy" TEXT NOT NULL,
                    "SkusProcessed" INTEGER NOT NULL DEFAULT 0,
                    "PricesUpdated" INTEGER NOT NULL DEFAULT 0,
                    "DurationMs" INTEGER NOT NULL DEFAULT 0,
                    "Status" TEXT NOT NULL,
                    "Summary" TEXT NOT NULL,
                    "ExecutedAtUtc" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("NetworkTenants")} (
                    "Id" {pkType},
                    "NetworkId" TEXT NOT NULL,
                    "OrgId" TEXT NOT NULL,
                    "NetworkName" TEXT NOT NULL,
                    "TaxCode" TEXT NOT NULL,
                    "ProvinceCode" TEXT NOT NULL,
                    "PackageCode" TEXT NOT NULL,
                    "DbShard" TEXT NOT NULL,
                    "AdminEmail" TEXT NOT NULL,
                    "Status" TEXT NOT NULL,
                    "CreatedAtUtc" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("DealerContracts")} (
                    "Id" {pkType},
                    "ContractNo" TEXT NOT NULL,
                    "ContractName" TEXT NOT NULL,
                    "ContractType" TEXT NOT NULL,
                    "ContractDate" TEXT NOT NULL,
                    "DealerCode" TEXT NOT NULL,
                    "CustomerCode" TEXT NOT NULL,
                    "CustomerName" TEXT NOT NULL,
                    "CustomerPhone" TEXT NOT NULL,
                    "ModelName" TEXT NOT NULL,
                    "ColorExtNameVN" TEXT NOT NULL,
                    "VIN" TEXT NOT NULL,
                    "DepositAmount" {decType},
                    "SubTotalBeforeVat" {decType},
                    "VatAmount" {decType},
                    "TotalAfterVat" {decType},
                    "OtherCost" {decType},
                    "PromoAmount" {decType},
                    "RegFee" {decType},
                    "SalesPerson" TEXT NOT NULL,
                    "Status" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("SalesInvoices")} (
                    "Id" {pkType},
                    "InvoiceNo" TEXT NOT NULL,
                    "SerialNo" TEXT NOT NULL,
                    "InvoiceDate" TEXT NOT NULL,
                    "ContractNo" TEXT NOT NULL,
                    "TaxCode" TEXT NOT NULL,
                    "CustomerCode" TEXT NOT NULL,
                    "CustomerName" TEXT NOT NULL,
                    "Qty" INTEGER NOT NULL DEFAULT 1,
                    "SubTotal" {decType},
                    "TaxAmount" {decType},
                    "TotalAmount" {decType},
                    "Status" TEXT NOT NULL,
                    "Description" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("HandoverMinutes")} (
                    "Id" {pkType},
                    "HandoverNo" TEXT NOT NULL,
                    "DlrContractNo" TEXT NOT NULL,
                    "DealerName" TEXT NOT NULL,
                    "CompanyAddress" TEXT NOT NULL,
                    "AuthorizeSignCtrName" TEXT NOT NULL,
                    "DealerPhoneNo" TEXT NOT NULL,
                    "CustomerName" TEXT NOT NULL,
                    "CustomerPhoneNo" TEXT NOT NULL,
                    "CustomerAddress" TEXT NOT NULL,
                    "ModelName" TEXT NOT NULL,
                    "ColorExtNameVN" TEXT NOT NULL,
                    "VIN" TEXT NOT NULL,
                    "EngineNo" TEXT NOT NULL,
                    "ChecklistJson" TEXT NOT NULL DEFAULT {emptyJson},
                    "PromotionalGifts" TEXT NOT NULL,
                    "OtherNotes" TEXT NOT NULL,
                    "FlagTestDrive" {boolTrue},
                    "UserAuthorization" TEXT NOT NULL,
                    "HandoverDate" TEXT NOT NULL,
                    "Status" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("BorrowCommitments")} (
                    "Id" {pkType},
                    "BorrowNo" TEXT NOT NULL,
                    "DealerName" TEXT NOT NULL,
                    "CompanyAddress" TEXT NOT NULL,
                    "DealerPhoneNo" TEXT NOT NULL,
                    "CustomerName" TEXT NOT NULL,
                    "DlrContractNo" TEXT NOT NULL,
                    "ModelName" TEXT NOT NULL,
                    "ColorExtNameVN" TEXT NOT NULL,
                    "ContractType" TEXT NOT NULL,
                    "UnitPrice" {decType},
                    "TotalPmtVal" {decType},
                    "VIN" TEXT NOT NULL,
                    "BrReason" TEXT NOT NULL,
                    "BrFromDate" TEXT NOT NULL,
                    "BrToDate" TEXT NOT NULL,
                    "SalesAdvisor" TEXT NOT NULL,
                    "UserAuthorization" TEXT NOT NULL,
                    "Status" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("CancellationMinutes")} (
                    "Id" {pkType},
                    "CancelCtrNo" TEXT NOT NULL,
                    "CancelCtrTypeName" TEXT NOT NULL,
                    "DealerName" TEXT NOT NULL,
                    "CompanyAddress" TEXT NOT NULL,
                    "TaxCode" TEXT NOT NULL,
                    "AuthorizeSignCtrName" TEXT NOT NULL,
                    "CustomerName" TEXT NOT NULL,
                    "CustomerPhoneNo" TEXT NOT NULL,
                    "CustomerAddress" TEXT NOT NULL,
                    "IDCardNo" TEXT NOT NULL,
                    "DlrContractNo" TEXT NOT NULL,
                    "ContractDate" TEXT NOT NULL,
                    "ModelName" TEXT NOT NULL,
                    "ColorExtNameVN" TEXT NOT NULL,
                    "UnitPrice" {decType},
                    "CancelReason" TEXT NOT NULL,
                    "TotalPmtVal" {decType},
                    "DepositRefundVal" {decType},
                    "BankAccountNo" TEXT NOT NULL,
                    "BankName" TEXT NOT NULL,
                    "CancelDate" TEXT NOT NULL,
                    "Status" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("InventoryInbounds")} (
                    "Id" {pkType},
                    "InvInNo" TEXT NOT NULL,
                    "InvCodeInActual" TEXT NOT NULL,
                    "InvName" TEXT NOT NULL,
                    "ProductCode" TEXT NOT NULL,
                    "ProductName" TEXT NOT NULL,
                    "Qty" INTEGER NOT NULL DEFAULT 1,
                    "UnitPriceIn" {decType},
                    "DiscountVal" {decType},
                    "ValInAfterDesc" {decType},
                    "UnitCode" TEXT NOT NULL,
                    "QRCode" TEXT NOT NULL,
                    "BoxNo" TEXT NOT NULL,
                    "CanNo" TEXT NOT NULL,
                    "ProductLotNo" TEXT NOT NULL,
                    "SerialNo" TEXT NOT NULL,
                    "ShiftInCode" TEXT NOT NULL,
                    "UserKCS" TEXT NOT NULL,
                    "Status" TEXT NOT NULL,
                    "InboundDate" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("LicensePackages")} (
                    "Id" {pkType},
                    "PackageCode" TEXT NOT NULL,
                    "PackageName" TEXT NOT NULL,
                    "LicenseType" TEXT NOT NULL,
                    "SubscriptionType" TEXT NOT NULL,
                    "MonthlyPrice" {decType},
                    "MaxUsers" INTEGER NOT NULL DEFAULT 25,
                    "MaxMonthlyCalls" INTEGER NOT NULL DEFAULT 5000,
                    "Description" TEXT NOT NULL,
                    "FlagActive" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("LicenseSubscriptions")} (
                    "Id" {pkType},
                    "OrderNo" TEXT NOT NULL,
                    "OrgId" TEXT NOT NULL,
                    "DealerName" TEXT NOT NULL,
                    "PackageCode" TEXT NOT NULL,
                    "PackageName" TEXT NOT NULL,
                    "SubscriptionType" TEXT NOT NULL,
                    "DiscountCode" TEXT NOT NULL,
                    "TotalCost" {decType},
                    "PaymentStatus" TEXT NOT NULL,
                    "OrderStatus" TEXT NOT NULL,
                    "StartDate" TEXT NOT NULL,
                    "EndDate" TEXT NOT NULL,
                    "UsedSeats" INTEGER NOT NULL DEFAULT 0,
                    "QuotaLimit" INTEGER NOT NULL DEFAULT 25
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("OmniCampaigns")} (
                    "Id" {pkType},
                    "CampaignCode" TEXT NOT NULL,
                    "CampaignName" TEXT NOT NULL,
                    "CampaignTypeName" TEXT NOT NULL,
                    "DTimeStart" TEXT NOT NULL,
                    "DTimeEnd" TEXT NOT NULL,
                    "MaxCall" INTEGER NOT NULL DEFAULT 500,
                    "CallRate" {decType},
                    "CustomerRate" {decType},
                    "QtyCustomer" INTEGER NOT NULL DEFAULT 0,
                    "CampaignStatus" TEXT NOT NULL,
                    "ListAgentName" TEXT NOT NULL,
                    "CampaignDesc" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("CallLogs")} (
                    "Id" {pkType},
                    "CallId" TEXT NOT NULL,
                    "CampaignCode" TEXT NOT NULL,
                    "CustomerName" TEXT NOT NULL,
                    "RemoteNumber" TEXT NOT NULL,
                    "CallType" TEXT NOT NULL,
                    "State" TEXT NOT NULL,
                    "TalkTimeSeconds" INTEGER NOT NULL DEFAULT 0,
                    "AgentUserName" TEXT NOT NULL,
                    "StartDTime" TEXT NOT NULL,
                    "EndReason" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("SupportTickets")} (
                    "Id" {pkType},
                    "TicketCode" TEXT NOT NULL,
                    "TicketName" TEXT NOT NULL,
                    "TicketDetail" TEXT NOT NULL,
                    "CustomerName" TEXT NOT NULL,
                    "CustomerPhoneNo" TEXT NOT NULL,
                    "CustomerEmail" TEXT NOT NULL,
                    "TicketType" TEXT NOT NULL,
                    "TicketPriority" TEXT NOT NULL,
                    "TicketStatus" TEXT NOT NULL,
                    "AgentName" TEXT NOT NULL,
                    "DepartmentName" TEXT NOT NULL,
                    "SLALevel" TEXT NOT NULL,
                    "TicketDeadline" TEXT NOT NULL,
                    "TicketWarning" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("EmailBatches")} (
                    "Id" {pkType},
                    "BatchCode" TEXT NOT NULL,
                    "Subject" TEXT NOT NULL,
                    "RecipientCount" INTEGER NOT NULL DEFAULT 0,
                    "SentCount" INTEGER NOT NULL DEFAULT 0,
                    "OpenRate" {decType},
                    "SenderName" TEXT NOT NULL,
                    "Status" TEXT NOT NULL,
                    "SentAtUtc" TEXT NOT NULL,
                    "BodySummary" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("MstDealers")} (
                    "Id" {pkType},
                    "DLCode" TEXT NOT NULL,
                    "DLName" TEXT NOT NULL,
                    "DLType" TEXT NOT NULL,
                    "DLLevel" TEXT NOT NULL,
                    "ProvinceName" TEXT NOT NULL,
                    "DLAddress" TEXT NOT NULL,
                    "DLPresentBy" TEXT NOT NULL,
                    "DLGovIDNumber" TEXT NOT NULL,
                    "DLEmail" TEXT NOT NULL,
                    "DLPhoneNo" TEXT NOT NULL,
                    "FlagActive" TEXT NOT NULL,
                    "Remark" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("MstCustomers")} (
                    "Id" {pkType},
                    "CustomerCode" TEXT NOT NULL,
                    "CustomerName" TEXT NOT NULL,
                    "CustomerType" TEXT NOT NULL,
                    "Gender" TEXT NOT NULL,
                    "Phone" TEXT NOT NULL,
                    "Email" TEXT NOT NULL,
                    "TaxCode" TEXT NOT NULL,
                    "ProvinceName" TEXT NOT NULL,
                    "Address" TEXT NOT NULL,
                    "DealerCode" TEXT NOT NULL,
                    "FlagActive" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("MstCarModels")} (
                    "Id" {pkType},
                    "ModelCode" TEXT NOT NULL,
                    "ModelName" TEXT NOT NULL,
                    "BrandCode" TEXT NOT NULL,
                    "Segment" TEXT NOT NULL,
                    "EngineSpec" TEXT NOT NULL,
                    "Seats" INTEGER NOT NULL DEFAULT 5,
                    "WarrantyMonths" INTEGER NOT NULL DEFAULT 60,
                    "BaseRetailPrice" {decType},
                    "FlagActive" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("MstPrdPrices")} (
                    "Id" {pkType},
                    "PrdPriceCode" TEXT NOT NULL,
                    "PrdPriceName" TEXT NOT NULL,
                    "ProductCode" TEXT NOT NULL,
                    "ProductName" TEXT NOT NULL,
                    "DealerPrice" {decType},
                    "RetailPrice" {decType},
                    "EffDateStart" TEXT NOT NULL,
                    "EffDateEnd" TEXT NOT NULL,
                    "FlagActive" TEXT NOT NULL,
                    "LastSyncAtUtc" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("MstCatalogEntries")} (
                    "Id" {pkType},
                    "CatalogType" TEXT NOT NULL,
                    "Code" TEXT NOT NULL,
                    "Name" TEXT NOT NULL,
                    "ParentCode" TEXT NOT NULL,
                    "Region" TEXT NOT NULL,
                    "Phone" TEXT NOT NULL,
                    "Email" TEXT NOT NULL,
                    "DetailValue" TEXT NOT NULL,
                    "FlagActive" TEXT NOT NULL,
                    "Remark" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("MstColumnConfigs")} (
                    "Id" {pkType},
                    "TableName" TEXT NOT NULL,
                    "ColumnName" TEXT NOT NULL,
                    "ColumnFormat" TEXT NOT NULL,
                    "ColumnDesc" TEXT NOT NULL,
                    "DisplayOrder" INTEGER NOT NULL DEFAULT 1,
                    "IsVisible" {boolTrue},
                    "FlagActive" TEXT NOT NULL
                );
                """,
                $"""
                CREATE TABLE IF NOT EXISTS {T("VelocaUsers")} (
                    "Id" {pkType},
                    "Email" TEXT NOT NULL,
                    "FullName" TEXT NOT NULL,
                    "Phone" TEXT NOT NULL,
                    "Role" TEXT NOT NULL,
                    "PasswordHash" TEXT NOT NULL,
                    "DealerCode" TEXT NOT NULL,
                    "ConsentProfileAndLogin" {boolFalse},
                    "ConsentPreferencesAndAiHistory" {boolFalse},
                    "PolicyVersion" TEXT NOT NULL,
                    "CreatedAtUtc" TEXT NOT NULL
                );
                CREATE UNIQUE INDEX IF NOT EXISTS "UX_VelocaUsers_Email" ON {T("VelocaUsers")} ("Email");
                """
            };

            await VinaSafeMigrator.ExecuteDdlBatchAsync(conn, statements, ct);
        }
        finally
        {
            if (shouldClose)
            {
                await conn.CloseAsync();
            }
        }
    }
}
