using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniVeloca.Models;

namespace MiniVeloca.Data;

public static class VelocaSeeder
{
    public static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"veloca_salt::{password}"));
        return Convert.ToHexString(bytes);
    }

    public static async Task SeedAsync(VelocaDbContext db, CancellationToken ct = default)
    {
        await VelocaSchemaMigrator.EnsureSchemaAsync(db, ct);
        db.SkipRules = true;

        if (!await db.MstDealers.AnyAsync(ct))
        {
            var dealers = new List<MstDealer>
            {
                new() { Id = "dl-01", DLCode = "DL-HN01", DLName = "Veloca Thăng Long 3S", DLType = "Đại lý 3S", DLLevel = "Cấp 1", ProvinceName = "Hà Nội", DLAddress = "Số 18 Phạm Hùng, Nam Từ Liêm, Hà Nội", DLPresentBy = "Nguyễn Quang Minh", DLGovIDNumber = "0102839401", DLEmail = "thanglong@veloca.vn", DLPhoneNo = "02437891122", FlagActive = "1", Remark = "Trung tâm kiểu mẫu Miền Bắc" },
                new() { Id = "dl-02", DLCode = "DL-HN02", DLName = "Veloca Long Biên 3S", DLType = "Đại lý 3S", DLLevel = "Cấp 1", ProvinceName = "Hà Nội", DLAddress = "Số 5 Nguyễn Văn Linh, Long Biên, Hà Nội", DLPresentBy = "Trần Hoàng Anh", DLGovIDNumber = "0103948571", DLEmail = "longbien@veloca.vn", DLPhoneNo = "02438752233", FlagActive = "1", Remark = "Xưởng đồng sơn công suất lớn" },
                new() { Id = "dl-03", DLCode = "DL-HCM01", DLName = "Veloca Sài Gòn Nam 3S", DLType = "Đại lý 3S", DLLevel = "Cấp 1", ProvinceName = "TP. Hồ Chí Minh", DLAddress = "420 Nguyễn Văn Linh, Quận 7, TP.HCM", DLPresentBy = "Lê Minh Tuấn", DLGovIDNumber = "0309182734", DLEmail = "saigonnam@veloca.vn", DLPhoneNo = "02854129988", FlagActive = "1", Remark = "Flagship Miền Nam" },
                new() { Id = "dl-04", DLCode = "DL-HCM02", DLName = "Veloca Gia Định 3S", DLType = "Đại lý 3S", DLLevel = "Cấp 1", ProvinceName = "TP. Hồ Chí Minh", DLAddress = "94 Phạm Văn Đồng, Thủ Đức, TP.HCM", DLPresentBy = "Phạm Thảo Vy", DLGovIDNumber = "0311293847", DLEmail = "giadinh@veloca.vn", DLPhoneNo = "02837265544", FlagActive = "1", Remark = "Đạt chuẩn dịch vụ nhanh 45 phút" },
                new() { Id = "dl-05", DLCode = "DL-DN01", DLName = "Veloca Sông Hàn 3S", DLType = "Đại lý 3S", DLLevel = "Cấp 1", ProvinceName = "Đà Nẵng", DLAddress = "158 Duy Tân, Hải Châu, Đà Nẵng", DLPresentBy = "Đặng Hữu Phước", DLGovIDNumber = "0401928374", DLEmail = "songhan@veloca.vn", DLPhoneNo = "02363628899", FlagActive = "1", Remark = "Trung tâm Miền Trung" },
                new() { Id = "dl-06", DLCode = "DL-HP01", DLName = "Veloca Hải Phòng 3S", DLType = "Đại lý 3S", DLLevel = "Cấp 1", ProvinceName = "Hải Phòng", DLAddress = "742 Nguyễn Văn Linh, Lê Chân, Hải Phòng", DLPresentBy = "Vũ Đức Thắng", DLGovIDNumber = "0201827364", DLEmail = "haiphong@veloca.vn", DLPhoneNo = "02253746611", FlagActive = "1", Remark = "Khu vực Duyên hải Bắc Bộ" },
                new() { Id = "dl-07", DLCode = "DL-BD01", DLName = "Veloca Bình Dương 3S", DLType = "Đại lý 3S", DLLevel = "Cấp 1", ProvinceName = "Bình Dương", DLAddress = "45 Đại lộ Bình Dương, Thuận An", DLPresentBy = "Huỳnh Quốc Bảo", DLGovIDNumber = "3701928365", DLEmail = "binhduong@veloca.vn", DLPhoneNo = "02743785566", FlagActive = "1", Remark = "Khu công nghiệp VSIP" },
                new() { Id = "dl-08", DLCode = "DL-CT01", DLName = "Veloca Tây Đô 3S", DLType = "Đại lý 3S", DLLevel = "Cấp 1", ProvinceName = "Cần Thơ", DLAddress = "91 Cách Mạng Tháng Tám, Ninh Kiều, Cần Thơ", DLPresentBy = "Nguyễn Thành Đạt", DLGovIDNumber = "1801293845", DLEmail = "taydo@veloca.vn", DLPhoneNo = "02923887744", FlagActive = "1", Remark = "Trung tâm ĐBSCL" },
                new() { Id = "dl-09", DLCode = "DL-QN01", DLName = "Veloca Hạ Long 3S", DLType = "Đại lý 3S", DLLevel = "Cấp 2", ProvinceName = "Quảng Ninh", DLAddress = "KĐT Bãi Cháy, Hạ Long, Quảng Ninh", DLPresentBy = "Bùi Hải Nam", DLGovIDNumber = "5701827391", DLEmail = "halong@veloca.vn", DLPhoneNo = "02033821199", FlagActive = "1", Remark = "Đại lý vùng Đông Bắc" },
                new() { Id = "dl-10", DLCode = "DL-NA01", DLName = "Veloca Thành Vinh 3S", DLType = "Đại lý 3S", DLLevel = "Cấp 1", ProvinceName = "Nghệ An", DLAddress = "Km3 Đại lộ Lê Nin, TP. Vinh, Nghệ An", DLPresentBy = "Phan Văn Hùng", DLGovIDNumber = "2901827361", DLEmail = "thanhvinh@veloca.vn", DLPhoneNo = "02383596677", FlagActive = "1", Remark = "Bắc Trung Bộ" },
                new() { Id = "dl-11", DLCode = "DL-KH01", DLName = "Veloca Nha Trang 3S", DLType = "Đại lý 3S", DLLevel = "Cấp 2", ProvinceName = "Khánh Hòa", DLAddress = "Km5 Đường 23/10, Vĩnh Hiệp, Nha Trang", DLPresentBy = "Trương Minh Hiếu", DLGovIDNumber = "4201928371", DLEmail = "nhatrang@veloca.vn", DLPhoneNo = "02583892233", FlagActive = "1", Remark = "Nam Trung Bộ" },
                new() { Id = "dl-12", DLCode = "DL-DL01", DLName = "Veloca Buôn Ma Thuột", DLType = "Đại lý 2S", DLLevel = "Cấp 2", ProvinceName = "Đắk Lắk", DLAddress = "105 Nguyễn Chí Thanh, BMT, Đắk Lắk", DLPresentBy = "Y Thiên Niê", DLGovIDNumber = "6001827362", DLEmail = "bmt@veloca.vn", DLPhoneNo = "02623954455", FlagActive = "1", Remark = "Tây Nguyên" },
                new() { Id = "dl-13", DLCode = "DL-TH01", DLName = "Veloca Lam Sơn 3S", DLType = "Đại lý 3S", DLLevel = "Cấp 1", ProvinceName = "Thanh Hóa", DLAddress = "Đại lộ Hùng Vương, Quảng Hưng, Thanh Hóa", DLPresentBy = "Lê Sỹ Cường", DLGovIDNumber = "2801928375", DLEmail = "lamson@veloca.vn", DLPhoneNo = "02373912288", FlagActive = "1", Remark = "Cụm dịch vụ Bắc Trung Bộ" },
                new() { Id = "dl-14", DLCode = "DL-BN01", DLName = "Veloca Kinh Bắc 3S", DLType = "Đại lý 3S", DLLevel = "Cấp 1", ProvinceName = "Bắc Ninh", DLAddress = "Lê Thái Tổ, Võ Cường, Bắc Ninh", DLPresentBy = "Nguyễn Tiến Dũng", DLGovIDNumber = "2301827366", DLEmail = "kinhbac@veloca.vn", DLPhoneNo = "02223829977", FlagActive = "1", Remark = "Khu vực Đồng bằng sông Hồng" },
                new() { Id = "dl-15", DLCode = "DL-VT01", DLName = "Veloca Bà Rịa Vũng Tàu", DLType = "Đại lý 3S", DLLevel = "Cấp 2", ProvinceName = "Bà Rịa - Vũng Tàu", DLAddress = "Quốc lộ 51, Phước Trung, Bà Rịa", DLPresentBy = "Đoàn Thanh Tùng", DLGovIDNumber = "3501827369", DLEmail = "brvt@veloca.vn", DLPhoneNo = "02543736688", FlagActive = "1", Remark = "Đông Nam Bộ" },
                new() { Id = "dl-16", DLCode = "DL-LA01", DLName = "Veloca Long An 1S", DLType = "Showroom 1S", DLLevel = "Cấp 2", ProvinceName = "Long An", DLAddress = "88 Hùng Vương, Tân An, Long An", DLPresentBy = "Võ Hoài Nam", DLGovIDNumber = "1101827360", DLEmail = "longan@veloca.vn", DLPhoneNo = "02723823344", FlagActive = "1", Remark = "Cửa ngõ Tây Nam Bộ" }
            };
            db.MstDealers.AddRange(dealers);
        }

        if (!await db.MstCarModels.AnyAsync(ct))
        {
            db.MstCarModels.AddRange(
                new MstCarModel { Id = "mdl-01", ModelCode = "VLC-ACN", ModelName = "Veloca Accent 1.5 AT Đặc Biệt", BrandCode = "VELOCA", Segment = "Sedan B", EngineSpec = "1.5L Smartstream IVT", Seats = 5, WarrantyMonths = 60, BaseRetailPrice = 569_000_000m, FlagActive = "1" },
                new MstCarModel { Id = "mdl-02", ModelCode = "VLC-CRT", ModelName = "Veloca Creta 1.5 Cao Cấp", BrandCode = "VELOCA", Segment = "SUV B", EngineSpec = "1.5L Smartstream 115PS", Seats = 5, WarrantyMonths = 60, BaseRetailPrice = 699_000_000m, FlagActive = "1" },
                new MstCarModel { Id = "mdl-03", ModelCode = "VLC-TCS", ModelName = "Veloca Tucson 2.0 Dầu Đặc Biệt", BrandCode = "VELOCA", Segment = "SUV C", EngineSpec = "2.0L CRDi 8AT", Seats = 5, WarrantyMonths = 60, BaseRetailPrice = 959_000_000m, FlagActive = "1" },
                new MstCarModel { Id = "mdl-04", ModelCode = "VLC-STF", ModelName = "Veloca SantaFe 1.6 Turbo Hybrid", BrandCode = "VELOCA", Segment = "SUV D", EngineSpec = "1.6T HEV HTRAC", Seats = 7, WarrantyMonths = 60, BaseRetailPrice = 1_365_000_000m, FlagActive = "1" },
                new MstCarModel { Id = "mdl-05", ModelCode = "VLC-PLS", ModelName = "Veloca Palisade Prestige 2.2D", BrandCode = "VELOCA", Segment = "SUV E", EngineSpec = "2.2L CRDi AWD", Seats = 7, WarrantyMonths = 60, BaseRetailPrice = 1_589_000_000m, FlagActive = "1" },
                new MstCarModel { Id = "mdl-06", ModelCode = "VLC-CST", ModelName = "Veloca Custin 2.0T Cao Cấp", BrandCode = "VELOCA", Segment = "MPV", EngineSpec = "2.0L Turbo GDi 8AT", Seats = 7, WarrantyMonths = 60, BaseRetailPrice = 999_000_000m, FlagActive = "1" },
                new MstCarModel { Id = "mdl-07", ModelCode = "VLC-IQ5", ModelName = "Veloca IONIQ 5 Prestige EV", BrandCode = "VELOCA", Segment = "EV CUV", EngineSpec = "72.6 kWh RWD 217PS", Seats = 5, WarrantyMonths = 84, BaseRetailPrice = 1_450_000_000m, FlagActive = "1" },
                new MstCarModel { Id = "mdl-08", ModelCode = "VLC-ELN", ModelName = "Veloca Elantra N-Line 1.6T", BrandCode = "VELOCA", Segment = "Sedan C", EngineSpec = "1.6L T-GDi 7DCT", Seats = 5, WarrantyMonths = 60, BaseRetailPrice = 799_000_000m, FlagActive = "1" },
                new MstCarModel { Id = "mdl-09", ModelCode = "VLC-STG", ModelName = "Veloca Stargazer X Cao Cấp", BrandCode = "VELOCA", Segment = "MPV B", EngineSpec = "1.5L IVT 7 chỗ", Seats = 7, WarrantyMonths = 60, BaseRetailPrice = 599_000_000m, FlagActive = "1" },
                new MstCarModel { Id = "mdl-10", ModelCode = "VLC-VNU", ModelName = "Veloca Venue 1.0 Turbo", BrandCode = "VELOCA", Segment = "A-SUV", EngineSpec = "1.0L T-GDi 7DCT", Seats = 5, WarrantyMonths = 60, BaseRetailPrice = 539_000_000m, FlagActive = "1" }
            );
        }

        if (!await db.MstCustomers.AnyAsync(ct))
        {
            var names = new[]
            {
                ("KH-0001", "Nguyễn Văn Hùng", "Cá nhân", "Nam", "0903123456", "hung.nv@gmail.com", "0100123456", "Hà Nội", "28 Cầu Giấy, Hà Nội", "DL-HN01"),
                ("KH-0002", "Trần Thị Lan Anh", "Cá nhân", "Nữ", "0912345678", "lananh.tran@gmail.com", "0100234567", "Hà Nội", "15 Trần Duy Hưng, Hà Nội", "DL-HN01"),
                ("KH-0003", "Công ty TNHH Vận Tải Hoàng Long", "Doanh nghiệp", "Khác", "0988776655", "ketoan@hoanglongtrans.vn", "0312345678", "TP. Hồ Chí Minh", "120 Võ Văn Kiệt, Q.1, TP.HCM", "DL-HCM01"),
                ("KH-0004", "Lê Quốc Bảo", "Cá nhân", "Nam", "0933445566", "bao.lequoc@yahoo.com", "0400456789", "Đà Nẵng", "44 Nguyễn Văn Linh, Đà Nẵng", "DL-DN01"),
                ("KH-0005", "Phạm Minh Đức", "Cá nhân", "Nam", "0977889900", "duc.pham@outlook.com", "0200567890", "Hải Phòng", "19 Lạch Tray, Hải Phòng", "DL-HP01"),
                ("KH-0006", "Bảo hiểm PVI Miền Bắc", "Bảo hiểm", "Khác", "02437335588", "claim@pvi-north.vn", "0100151161", "Hà Nội", "168 Trần Thái Tông, Cầu Giấy", "DL-HN01"),
                ("KH-0007", "Võ Thị Ngọc Hân", "Cá nhân", "Nữ", "0909887766", "han.vo@gmail.com", "0300678901", "TP. Hồ Chí Minh", "88 Phú Mỹ Hưng, Q.7, TP.HCM", "DL-HCM01"),
                ("KH-0008", "Đặng Thanh Tùng", "Cá nhân", "Nam", "0918223344", "tung.dang@gmail.com", "3700789012", "Bình Dương", "22 Thủ Dầu Một, Bình Dương", "DL-BD01"),
                ("KH-0009", "Công ty CP Logistics Tây Đô", "Doanh nghiệp", "Khác", "02923778899", "admin@taydologistics.vn", "1800890123", "Cần Thơ", "105 Hòa Bình, Ninh Kiều", "DL-CT01"),
                ("KH-0010", "Hoàng Gia Huy", "Cá nhân", "Nam", "0966554433", "huy.hoang@gmail.com", "5700901234", "Quảng Ninh", "12 Trần Hưng Đạo, Hạ Long", "DL-QN01"),
                ("KH-0011", "Nguyễn Thu Thủy", "Cá nhân", "Nữ", "0945112233", "thuy.nguyen@gmail.com", "2900112233", "Nghệ An", "50 Quang Trung, TP. Vinh", "DL-NA01"),
                ("KH-0012", "Bảo hiểm Bảo Việt Sài Gòn", "Bảo hiểm", "Khác", "02838221100", "boi-thuong@baovietsg.vn", "0300112299", "TP. Hồ Chí Minh", "233 Đồng Khởi, Q.1, TP.HCM", "DL-HCM02"),
                ("KH-0013", "Bùi Anh Tuấn", "Cá nhân", "Nam", "0911998877", "tuan.buianh@gmail.com", "0100334455", "Hà Nội", "66 Ngô Gia Tự, Long Biên", "DL-HN02"),
                ("KH-0014", "Mai Phương Thảo", "Cá nhân", "Nữ", "0938776655", "thao.mai@gmail.com", "4200445566", "Khánh Hòa", "71 Trần Phú, Nha Trang", "DL-KH01"),
                ("KH-0015", "Công ty Du lịch Biển Xanh", "Doanh nghiệp", "Khác", "02583889900", "fleet@bienxanhtour.vn", "4201223344", "Khánh Hòa", "18 Hùng Vương, Nha Trang", "DL-KH01"),
                ("KH-0016", "Đỗ Mạnh Cường", "Cá nhân", "Nam", "0975664422", "cuong.dm@gmail.com", "2300556677", "Bắc Ninh", "12 Nguyễn Trãi, Bắc Ninh", "DL-BN01"),
                ("KH-0017", "Tô Minh Hiếu", "Cá nhân", "Nam", "0908112244", "hieu.to@gmail.com", "3500667788", "Bà Rịa - Vũng Tàu", "30 Trương Công Định, Vũng Tàu", "DL-VT01")
            };
            db.MstCustomers.AddRange(names.Select((n, idx) => new MstCustomer
            {
                Id = $"kh-{idx + 1:00}",
                CustomerCode = n.Item1, CustomerName = n.Item2, CustomerType = n.Item3,
                Gender = n.Item4, Phone = n.Item5, Email = n.Item6, TaxCode = n.Item7,
                ProvinceName = n.Item8, Address = n.Item9, DealerCode = n.Item10, FlagActive = "1"
            }));
        }

        if (!await db.MstPrdPrices.AnyAsync(ct))
        {
            var prices = new[]
            {
                ("BG-2026-Q2", "Bảng giá Xe & Phụ tùng Q2/2026", "VLC-ACN-DB", "Veloca Accent 1.5 AT Đặc Biệt", 522_000_000m, 569_000_000m),
                ("BG-2026-Q2", "Bảng giá Xe & Phụ tùng Q2/2026", "VLC-CRT-CC", "Veloca Creta 1.5 Cao Cấp", 645_000_000m, 699_000_000m),
                ("BG-2026-Q2", "Bảng giá Xe & Phụ tùng Q2/2026", "VLC-TCS-D", "Veloca Tucson 2.0 Dầu Đặc Biệt", 889_000_000m, 959_000_000m),
                ("BG-2026-Q2", "Bảng giá Xe & Phụ tùng Q2/2026", "VLC-STF-HEV", "Veloca SantaFe 1.6 Turbo Hybrid", 1_268_000_000m, 1_365_000_000m),
                ("BG-2026-Q2", "Bảng giá Xe & Phụ tùng Q2/2026", "VLC-PLS-PRE", "Veloca Palisade Prestige 2.2D", 1_475_000_000m, 1_589_000_000m),
                ("BG-2026-Q2", "Bảng giá Xe & Phụ tùng Q2/2026", "VLC-CST-20T", "Veloca Custin 2.0T Cao Cấp", 928_000_000m, 999_000_000m),
                ("BG-2026-Q2", "Bảng giá Xe & Phụ tùng Q2/2026", "VLC-IQ5-EV", "Veloca IONIQ 5 Prestige EV", 1_345_000_000m, 1_450_000_000m),
                ("BG-2026-Q2", "Bảng giá Xe & Phụ tùng Q2/2026", "VLC-ELN-NL", "Veloca Elantra N-Line 1.6T", 738_000_000m, 799_000_000m),
                ("BG-2026-Q2", "Bảng giá Xe & Phụ tùng Q2/2026", "VLC-STG-X", "Veloca Stargazer X Cao Cấp", 554_000_000m, 599_000_000m),
                ("BG-2026-Q2", "Bảng giá Xe & Phụ tùng Q2/2026", "VLC-VNU-10T", "Veloca Venue 1.0 Turbo", 498_000_000m, 539_000_000m),
                ("BG-PT-2026", "Bảng giá Phụ tùng chính hãng 2026", "PT-ECU-8810", "Hộp điều khiển ECU Smartstream", 14_200_000m, 17_800_000m),
                ("BG-PT-2026", "Bảng giá Phụ tùng chính hãng 2026", "PT-BRK-4520", "Bộ má phanh gốm trước Tucson/SantaFe", 2_450_000m, 3_150_000m),
                ("BG-PT-2026", "Bảng giá Phụ tùng chính hãng 2026", "PT-FIL-1102", "Lọc dầu động cơ 1.5/2.0 chính hãng", 185_000m, 260_000m),
                ("BG-PT-2026", "Bảng giá Phụ tùng chính hãng 2026", "PT-BAT-EV72", "Module pin cao áp IONIQ 5 (Pack B)", 68_000_000m, 79_500_000m),
                ("BG-PT-2026", "Bảng giá Phụ tùng chính hãng 2026", "PT-RAD-3309", "Cụm đèn pha LED Matrix trái Accent/Creta", 9_600_000m, 12_400_000m),
                ("BG-PT-2026", "Bảng giá Phụ tùng chính hãng 2026", "PT-ALT-2204", "Máy phát điện Hybrid 48V", 11_800_000m, 14_900_000m)
            };
            db.MstPrdPrices.AddRange(prices.Select((p, idx) => new MstPrdPrice
            {
                Id = $"prc-{idx + 1:00}",
                PrdPriceCode = p.Item1, PrdPriceName = p.Item2, ProductCode = p.Item3,
                ProductName = p.Item4, DealerPrice = p.Item5, RetailPrice = p.Item6,
                EffDateStart = "2026-01-01", EffDateEnd = "2026-12-31", FlagActive = "1"
            }));
        }

        if (!await db.MstCatalogEntries.AnyAsync(ct))
        {
            db.MstCatalogEntries.AddRange(
                new MstCatalogEntry { Id = "cat-01", CatalogType = "Bank", Code = "VCB", Name = "Vietcombank — Sở Giao dịch Hà Nội", ParentCode = "HQ", Region = "Miền Bắc", Phone = "1900545413", Email = "auto-loan@vietcombank.vn", DetailValue = "Lãi suất ưu đãi 6.8%/năm", FlagActive = "1", Remark = "Liên kết giải ngân trả góp iDealer" },
                new MstCatalogEntry { Id = "cat-02", CatalogType = "Bank", Code = "TCB", Name = "Techcombank — Khối Ô tô Toàn quốc", ParentCode = "HQ", Region = "Toàn quốc", Phone = "1800588822", Email = "dealer@techcombank.vn", DetailValue = "Hạn mức vay 80% giá xe", FlagActive = "1", Remark = "Duyệt hồ sơ 2 giờ" },
                new MstCatalogEntry { Id = "cat-03", CatalogType = "Bank", Code = "BIDV", Name = "BIDV — Chi nhánh Sài Gòn", ParentCode = "MN", Region = "Miền Nam", Phone = "19009247", Email = "autodealer@bidv.vn", DetailValue = "Lãi suất 7.1%/năm", FlagActive = "1", Remark = "Tài trợ vốn lưu động đại lý" },
                new MstCatalogEntry { Id = "cat-04", CatalogType = "Bank", Code = "VPB", Name = "VPBank — Trung tâm Tín dụng Xe", ParentCode = "HQ", Region = "Toàn quốc", Phone = "1900545415", Email = "autoloan@vpbank.vn", DetailValue = "Duyệt tự động API", FlagActive = "1", Remark = "Tích hợp cam kết mượn xe" },
                new MstCatalogEntry { Id = "cat-05", CatalogType = "Bank", Code = "MBB", Name = "MBBank — Chi nhánh Đà Nẵng", ParentCode = "MT", Region = "Miền Trung", Phone = "1900545426", Email = "sme-auto@mbbank.vn", DetailValue = "Miễn phí trả trước hạn năm 3", FlagActive = "1", Remark = "Đối tác chiến lược Miền Trung" },
                new MstCatalogEntry { Id = "cat-06", CatalogType = "Area", Code = "AREA-MB", Name = "Vùng 1 — Miền Bắc & Duyên Hải", ParentCode = "VN", Region = "Hà Nội / Hải Phòng / Quảng Ninh", Phone = "02439990001", Email = "vung1@veloca.vn", DetailValue = "18 Đại lý trực thuộc", FlagActive = "1", Remark = "Giám đốc vùng: Vũ Hải Đăng" },
                new MstCatalogEntry { Id = "cat-07", CatalogType = "Area", Code = "AREA-MT", Name = "Vùng 2 — Miền Trung & Tây Nguyên", ParentCode = "VN", Region = "Đà Nẵng / Nghệ An / Nha Trang", Phone = "02363990002", Email = "vung2@veloca.vn", DetailValue = "11 Đại lý trực thuộc", FlagActive = "1", Remark = "Giám đốc vùng: Đặng Phước" },
                new MstCatalogEntry { Id = "cat-08", CatalogType = "Area", Code = "AREA-MN", Name = "Vùng 3 — Đông Nam Bộ & TP.HCM", ParentCode = "VN", Region = "TP.HCM / Bình Dương / BR-VT", Phone = "02839990003", Email = "vung3@veloca.vn", DetailValue = "22 Đại lý trực thuộc", FlagActive = "1", Remark = "Giám đốc vùng: Lê Quốc Việt" },
                new MstCatalogEntry { Id = "cat-09", CatalogType = "Area", Code = "AREA-MK", Name = "Vùng 4 — Đồng bằng Sông Cửu Long", ParentCode = "VN", Region = "Cần Thơ / Long An / An Giang", Phone = "02923990004", Email = "vung4@veloca.vn", DetailValue = "9 Đại lý trực thuộc", FlagActive = "1", Remark = "Giám đốc vùng: Nguyễn Thành Đạt" },
                new MstCatalogEntry { Id = "cat-10", CatalogType = "Engineer", Code = "KTV-01", Name = "Nguyễn Văn Phong", ParentCode = "DL-HN01", Region = "Hà Nội", Phone = "0912000111", Email = "phong.ktv@veloca.vn", DetailValue = "Chuyên gia Chẩn đoán EV & Hybrid", FlagActive = "1", Remark = "Chứng chỉ Master Level 4" },
                new MstCatalogEntry { Id = "cat-11", CatalogType = "Engineer", Code = "KTV-02", Name = "Trần Quang Khải", ParentCode = "DL-HCM01", Region = "TP. Hồ Chí Minh", Phone = "0912000222", Email = "khai.ktv@veloca.vn", DetailValue = "Kỹ thuật viên Trưởng Động cơ CRDi", FlagActive = "1", Remark = "Phụ trách chiến dịch Bulletin" },
                new MstCatalogEntry { Id = "cat-12", CatalogType = "Engineer", Code = "KTV-03", Name = "Lê Hoàng Phúc", ParentCode = "DL-DN01", Region = "Đà Nẵng", Phone = "0912000333", Email = "phuc.ktv@veloca.vn", DetailValue = "Cố vấn Dịch vụ & Bảo hành", FlagActive = "1", Remark = "Kiểm định sau sửa chữa" },
                new MstCatalogEntry { Id = "cat-13", CatalogType = "Engineer", Code = "KTV-04", Name = "Phạm Tuấn Anh", ParentCode = "DL-HP01", Region = "Hải Phòng", Phone = "0912000444", Email = "anh.ktv@veloca.vn", DetailValue = "Kỹ sư Điện – Điện tử Thân xe", FlagActive = "1", Remark = "Xử lý cập nhật phần mềm ECU" },
                new MstCatalogEntry { Id = "cat-14", CatalogType = "Engineer", Code = "KTV-05", Name = "Huỳnh Văn Tài", ParentCode = "DL-BD01", Region = "Bình Dương", Phone = "0912000555", Email = "tai.ktv@veloca.vn", DetailValue = "KCS Kho xe & QR Nhập xuất", FlagActive = "1", Remark = "Kiểm soát chất lượng PDI" },
                new MstCatalogEntry { Id = "cat-15", CatalogType = "Engineer", Code = "KTV-06", Name = "Vũ Ngọc Sơn", ParentCode = "DL-HN02", Region = "Hà Nội", Phone = "0912000666", Email = "son.ktv@veloca.vn", DetailValue = "Kỹ sư Hộp số 7DCT / 8AT", FlagActive = "1", Remark = "Hỗ trợ kỹ thuật vùng 1" },
                new MstCatalogEntry { Id = "cat-16", CatalogType = "Engineer", Code = "KTV-07", Name = "Đoàn Minh Trí", ParentCode = "DL-CT01", Region = "Cần Thơ", Phone = "0912000777", Email = "tri.ktv@veloca.vn", DetailValue = "Kỹ thuật viên Đồng sơn & Bảo hiểm", FlagActive = "1", Remark = "Giám định bồi thường PVI/Bảo Việt" }
            );
        }

        if (!await db.MstColumnConfigs.AnyAsync(ct))
        {
            db.MstColumnConfigs.AddRange(
                new MstColumnConfig { Id = "col-01", TableName = "Btl_Bulletin", ColumnName = "BulletinNo", ColumnFormat = "Code", ColumnDesc = "Số bản tin kỹ thuật hệ thống", DisplayOrder = 1, IsVisible = true, FlagActive = "1" },
                new MstColumnConfig { Id = "col-02", TableName = "Btl_Bulletin", ColumnName = "DateExpired", ColumnFormat = "Date", ColumnDesc = "Ngày hết hạn chiến dịch triệu hồi", DisplayOrder = 2, IsVisible = true, FlagActive = "1" },
                new MstColumnConfig { Id = "col-03", TableName = "Car_CarInsurance", ColumnName = "InsContractNo", ColumnFormat = "Code", ColumnDesc = "Số hợp đồng bảo hiểm thân vỏ", DisplayOrder = 3, IsVisible = true, FlagActive = "1" },
                new MstColumnConfig { Id = "col-04", TableName = "Car_CarInsurance", ColumnName = "ContactStatus", ColumnFormat = "Badge", ColumnDesc = "Trạng thái liên hệ tái tục (ALREADY/NOTYET/NO)", DisplayOrder = 4, IsVisible = true, FlagActive = "1" },
                new MstColumnConfig { Id = "col-05", TableName = "SSE_Contract", ColumnName = "TotalAfterVat", ColumnFormat = "CurrencyVnd", ColumnDesc = "Tổng giá trị hợp đồng sau VAT", DisplayOrder = 5, IsVisible = true, FlagActive = "1" },
                new MstColumnConfig { Id = "col-06", TableName = "SSE_Contract", ColumnName = "DepositAmount", ColumnFormat = "CurrencyVnd", ColumnDesc = "Số tiền đặt cọc hợp đồng", DisplayOrder = 6, IsVisible = true, FlagActive = "1" },
                new MstColumnConfig { Id = "col-07", TableName = "Frm_MinutesHandoverCar", ColumnName = "VIN", ColumnFormat = "Code", ColumnDesc = "Số khung 17 ký tự xác nhận bàn giao", DisplayOrder = 7, IsVisible = true, FlagActive = "1" },
                new MstColumnConfig { Id = "col-08", TableName = "InvF_InventoryIn", ColumnName = "QRCode", ColumnFormat = "QR", ColumnDesc = "Mã QR xác thực nhập kho xe & phụ tùng", DisplayOrder = 8, IsVisible = true, FlagActive = "1" },
                new MstColumnConfig { Id = "col-09", TableName = "InvF_InventoryIn", ColumnName = "ProductLotNo", ColumnFormat = "Text", ColumnDesc = "Số lô nhập kho theo quy cách nhà máy", DisplayOrder = 9, IsVisible = true, FlagActive = "1" },
                new MstColumnConfig { Id = "col-10", TableName = "ET_Ticket", ColumnName = "SLALevel", ColumnFormat = "Badge", ColumnDesc = "Mức cam kết phản hồi SLA Ticket", DisplayOrder = 10, IsVisible = true, FlagActive = "1" },
                new MstColumnConfig { Id = "col-11", TableName = "Cpn_Campaign", ColumnName = "CallRate", ColumnFormat = "Percent", ColumnDesc = "Tỷ lệ kết nối cuộc gọi chiến dịch", DisplayOrder = 11, IsVisible = true, FlagActive = "1" },
                new MstColumnConfig { Id = "col-12", TableName = "Inos_LicSubscriptions", ColumnName = "QuotaLimit", ColumnFormat = "Integer", ColumnDesc = "Hạn mức người dùng tối đa của gói thuê bao", DisplayOrder = 12, IsVisible = true, FlagActive = "1" },
                new MstColumnConfig { Id = "col-13", TableName = "Mst_Dealer", ColumnName = "DLCode", ColumnFormat = "Code", ColumnDesc = "Mã định danh đại lý chuẩn toàn quốc", DisplayOrder = 13, IsVisible = true, FlagActive = "1" },
                new MstColumnConfig { Id = "col-14", TableName = "Mst_PrdPrice", ColumnName = "DealerPrice", ColumnFormat = "CurrencyVnd", ColumnDesc = "Giá giao đại lý áp dụng sau đồng bộ", DisplayOrder = 14, IsVisible = true, FlagActive = "1" },
                new MstColumnConfig { Id = "col-15", TableName = "Map_DealerDiscount", ColumnName = "DiscountRate", ColumnFormat = "Percent", ColumnDesc = "Tỷ lệ chiết khấu thưởng doanh số đại lý", DisplayOrder = 15, IsVisible = true, FlagActive = "1" }
            );
        }

        if (!await db.BtlBulletins.AnyAsync(ct))
        {
            var bulletins = new List<BtlBulletin>
            {
                new()
                {
                    Id = "btl-01", BulletinNo = "BTL-2026-001", BulletinNoUser = "TBKT-ECU-2601",
                    Title = "Cập nhật phần mềm ECU quản lý phun nhiên liệu Tucson 2.0", BulletinType = "Recall",
                    DateExpired = "2026-12-31", Status = "Published", Remark = "Áp dụng toàn bộ xe sản xuất 2024-2025",
                    FileNameAttachment = "TBKT-ECU-2601-HuongDan.pdf",
                    VinListJson = JsonSerializer.Serialize(new[]
                    {
                        new { vin = "RLUCN81BDPN001842", plateNo = "30K-512.88", modelCode = "VLC-TCS", dealerCode = "DL-HN01", repairStatus = "Completed" },
                        new { vin = "RLUCN81BDPN001849", plateNo = "51K-882.19", modelCode = "VLC-TCS", dealerCode = "DL-HCM01", repairStatus = "Pending" },
                        new { vin = "RLUCN81BDPN001855", plateNo = "43A-771.05", modelCode = "VLC-TCS", dealerCode = "DL-DN01", repairStatus = "InProgress" }
                    }),
                    PartListJson = JsonSerializer.Serialize(new[]
                    {
                        new { productCodePart = "PT-ECU-8810", productCodeUser = "ECU-2601", productNamePart = "Bộ nạp Firmware ECU Smartstream", qty = 1 },
                        new { productCodePart = "PT-FIL-1102", productCodeUser = "FIL-1102", productNamePart = "Gioăng cổ hút kiểm tra kèm", qty = 1 }
                    }),
                    VinCount = 3, PartCount = 2, CreatedBy = "KTV-01"
                },
                new()
                {
                    Id = "btl-02", BulletinNo = "BTL-2026-002", BulletinNoUser = "TBKT-EV-2602",
                    Title = "Kiểm tra van làm mát pin cao áp IONIQ 5", BulletinType = "Service",
                    DateExpired = "2026-11-30", Status = "Published", Remark = "Kiểm tra miễn phí tại các đại lý có chứng nhận EV",
                    FileNameAttachment = "TBKT-EV-2602-Checklist.pdf",
                    VinListJson = JsonSerializer.Serialize(new[]
                    {
                        new { vin = "KMHKN81AFPU009112", plateNo = "30K-990.05", modelCode = "VLC-IQ5", dealerCode = "DL-HN01", repairStatus = "Completed" },
                        new { vin = "KMHKN81AFPU009145", plateNo = "51K-912.68", modelCode = "VLC-IQ5", dealerCode = "DL-HCM01", repairStatus = "Pending" }
                    }),
                    PartListJson = JsonSerializer.Serialize(new[]
                    {
                        new { productCodePart = "PT-BAT-EV72", productCodeUser = "EV-VALVE-02", productNamePart = "Cảm biến nhiệt van làm mát pin EV", qty = 1 }
                    }),
                    VinCount = 2, PartCount = 1, CreatedBy = "KTV-01"
                },
                new()
                {
                    Id = "btl-03", BulletinNo = "BTL-2026-003", BulletinNoUser = "CSVC-HE-2603",
                    Title = "Chiến dịch chăm sóc điều hòa & lọc gió mùa hè 2026", BulletinType = "Campaign",
                    DateExpired = "2026-09-30", Status = "Published", Remark = "Giảm 20% công bảo dưỡng hệ thống lạnh",
                    FileNameAttachment = "CSVC-HE-2603.pdf",
                    VinListJson = JsonSerializer.Serialize(new[]
                    {
                        new { vin = "RLUAC41CAPN002211", plateNo = "30H-441.20", modelCode = "VLC-ACN", dealerCode = "DL-HN02", repairStatus = "Completed" },
                        new { vin = "RLUCR41CDPN004512", plateNo = "15A-662.14", modelCode = "VLC-CRT", dealerCode = "DL-HP01", repairStatus = "Completed" }
                    }),
                    PartListJson = JsonSerializer.Serialize(new[]
                    {
                        new { productCodePart = "PT-FIL-1102", productCodeUser = "AC-FILTER", productNamePart = "Lọc gió điều hòa than hoạt tính", qty = 1 }
                    }),
                    VinCount = 2, PartCount = 1, CreatedBy = "KTV-03"
                },
                new()
                {
                    Id = "btl-04", BulletinNo = "BTL-2026-004", BulletinNoUser = "TBKT-BRK-2604",
                    Title = "Hiệu chỉnh cảm biến ABS bánh sau SantaFe Hybrid", BulletinType = "Recall",
                    DateExpired = "2026-10-15", Status = "Published", Remark = "Bắt buộc kiểm tra khi xe vào xưởng 10.000 km",
                    FileNameAttachment = "TBKT-BRK-2604.pdf",
                    VinListJson = JsonSerializer.Serialize(new[]
                    {
                        new { vin = "RLUSN81HEPN007701", plateNo = "30K-778.12", modelCode = "VLC-STF", dealerCode = "DL-HN01", repairStatus = "Pending" }
                    }),
                    PartListJson = JsonSerializer.Serialize(new[]
                    {
                        new { productCodePart = "PT-BRK-4520", productCodeUser = "ABS-RING", productNamePart = "Cảm biến tốc độ bánh xe ABS", qty = 2 }
                    }),
                    VinCount = 1, PartCount = 1, CreatedBy = "KTV-02"
                },
                new()
                {
                    Id = "btl-05", BulletinNo = "BTL-2026-005", BulletinNoUser = "TBKT-DCT-2605",
                    Title = "Kiểm tra áp suất dầu ly hợp kép 7DCT Elantra/Venue", BulletinType = "Service",
                    DateExpired = "2026-12-20", Status = "Draft", Remark = "Đang trình duyệt phòng Kỹ thuật",
                    FileNameAttachment = "Draft-DCT-2605.pdf",
                    VinListJson = "[]", PartListJson = "[]", VinCount = 0, PartCount = 0, CreatedBy = "KTV-06"
                },
                new()
                {
                    Id = "btl-06", BulletinNo = "BTL-2026-006", BulletinNoUser = "TBKT-LED-2606",
                    Title = "Cập nhật góc chiếu cụm đèn LED Matrix Creta/Accent", BulletinType = "Service",
                    DateExpired = "2026-08-31", Status = "Published", Remark = "Kiểm tra theo tiêu chuẩn đăng kiểm mới",
                    FileNameAttachment = "TBKT-LED-2606.pdf",
                    VinListJson = JsonSerializer.Serialize(new[]
                    {
                        new { vin = "RLUCR41CDPN004599", plateNo = "61A-512.09", modelCode = "VLC-CRT", dealerCode = "DL-BD01", repairStatus = "Completed" }
                    }),
                    PartListJson = JsonSerializer.Serialize(new[]
                    {
                        new { productCodePart = "PT-RAD-3309", productCodeUser = "LED-ADJ", productNamePart = "Mô-tơ cân bằng đèn pha", qty = 1 }
                    }),
                    VinCount = 1, PartCount = 1, CreatedBy = "KTV-04"
                }
            };
            db.BtlBulletins.AddRange(bulletins);
        }

        if (!await db.CarInsurances.AnyAsync(ct))
        {
            var insList = new List<CarInsurance>
            {
                new() { Id = "ins-01", InsContractNo = "PVI-2026-8801", PlateNoSys = "30K51288", PlateNo = "30K-512.88", VIN = "RLUCN81BDPN001842", BrandCode = "VELOCA", ProductGrpCode = "VLC-TCS", ManufactureYear = 2025, QtySeats = 5, CustomerCode = "KH-0001", CustomerName = "Nguyễn Văn Hùng", CustomerPhone = "0903123456", InsCode = "PVI", InsName = "Bảo hiểm PVI Miền Bắc", InsStartDate = "2025-06-15", InsEndDate = "2026-06-15", PremiumAmount = 14_200_000m, ContactStatus = "ALREADY", RenewalStatus = "1", FlagActive = "1", Remark = "Đã tái tục gói mở rộng thủy kích" },
                new() { Id = "ins-02", InsContractNo = "BV-2026-4412", PlateNoSys = "51K88219", PlateNo = "51K-882.19", VIN = "RLUCN81BDPN001849", BrandCode = "VELOCA", ProductGrpCode = "VLC-TCS", ManufactureYear = 2025, QtySeats = 5, CustomerCode = "KH-0003", CustomerName = "Công ty TNHH Vận Tải Hoàng Long", CustomerPhone = "0988776655", InsCode = "BAOVIET", InsName = "Bảo hiểm Bảo Việt Sài Gòn", InsStartDate = "2025-07-01", InsEndDate = "2026-07-01", PremiumAmount = 15_100_000m, ContactStatus = "NOTYET", RenewalStatus = "0", FlagActive = "1", Remark = "Sắp đến hạn tái tục 30 ngày" },
                new() { Id = "ins-03", InsContractNo = "PTI-2026-1190", PlateNoSys = "30K99005", PlateNo = "30K-990.05", VIN = "KMHKN81AFPU009112", BrandCode = "VELOCA", ProductGrpCode = "VLC-IQ5", ManufactureYear = 2025, QtySeats = 5, CustomerCode = "KH-0002", CustomerName = "Trần Thị Lan Anh", CustomerPhone = "0912345678", InsCode = "PTI", InsName = "Bảo hiểm Bưu điện PTI", InsStartDate = "2025-08-10", InsEndDate = "2026-08-10", PremiumAmount = 21_500_000m, ContactStatus = "ALREADY", RenewalStatus = "0", FlagActive = "1", Remark = "Gói bảo hiểm pin xe điện EV" },
                new() { Id = "ins-04", InsContractNo = "BIC-2026-3098", PlateNoSys = "43A77105", PlateNo = "43A-771.05", VIN = "RLUCN81BDPN001855", BrandCode = "VELOCA", ProductGrpCode = "VLC-TCS", ManufactureYear = 2024, QtySeats = 5, CustomerCode = "KH-0004", CustomerName = "Lê Quốc Bảo", CustomerPhone = "0933445566", InsCode = "BIC", InsName = "Bảo hiểm BIDV BIC", InsStartDate = "2025-05-20", InsEndDate = "2026-05-20", PremiumAmount = 13_400_000m, ContactStatus = "NOTYET", RenewalStatus = "0", FlagActive = "1", Remark = "Cần gọi CSKH nhắc gia hạn" },
                new() { Id = "ins-05", InsContractNo = "MIC-2026-7721", PlateNoSys = "15A66214", PlateNo = "15A-662.14", VIN = "RLUCR41CDPN004512", BrandCode = "VELOCA", ProductGrpCode = "VLC-CRT", ManufactureYear = 2025, QtySeats = 5, CustomerCode = "KH-0005", CustomerName = "Phạm Minh Đức", CustomerPhone = "0977889900", InsCode = "MIC", InsName = "Bảo hiểm Quân đội MIC", InsStartDate = "2026-01-12", InsEndDate = "2027-01-12", PremiumAmount = 9_800_000m, ContactStatus = "ALREADY", RenewalStatus = "1", FlagActive = "1", Remark = "Miễn thường 500k/vụ" },
                new() { Id = "ins-06", InsContractNo = "PVI-2026-9045", PlateNoSys = "51K91268", PlateNo = "51K-912.68", VIN = "KMHKN81AFPU009145", BrandCode = "VELOCA", ProductGrpCode = "VLC-IQ5", ManufactureYear = 2025, QtySeats = 5, CustomerCode = "KH-0007", CustomerName = "Võ Thị Ngọc Hân", CustomerPhone = "0909887766", InsCode = "PVI", InsName = "Bảo hiểm PVI Sài Gòn", InsStartDate = "2026-02-05", InsEndDate = "2027-02-05", PremiumAmount = 22_300_000m, ContactStatus = "ALREADY", RenewalStatus = "1", FlagActive = "1", Remark = "Tái tục năm 2" },
                new() { Id = "ins-07", InsContractNo = "BV-2026-5532", PlateNoSys = "61A51209", PlateNo = "61A-512.09", VIN = "RLUCR41CDPN004599", BrandCode = "VELOCA", ProductGrpCode = "VLC-CRT", ManufactureYear = 2024, QtySeats = 5, CustomerCode = "KH-0008", CustomerName = "Đặng Thanh Tùng", CustomerPhone = "0918223344", InsCode = "BAOVIET", InsName = "Bảo hiểm Bảo Việt Bình Dương", InsStartDate = "2025-09-18", InsEndDate = "2026-09-18", PremiumAmount = 9_500_000m, ContactStatus = "NO", RenewalStatus = "0", FlagActive = "1", Remark = "Khách hẹn cuối tháng" },
                new() { Id = "ins-08", InsContractNo = "PJICO-2026-6120", PlateNoSys = "30K77812", PlateNo = "30K-778.12", VIN = "RLUSN81HEPN007701", BrandCode = "VELOCA", ProductGrpCode = "VLC-STF", ManufactureYear = 2026, QtySeats = 7, CustomerCode = "KH-0013", CustomerName = "Bùi Anh Tuấn", CustomerPhone = "0911998877", InsCode = "PJICO", InsName = "Bảo hiểm PJICO Hà Nội", InsStartDate = "2026-03-01", InsEndDate = "2027-03-01", PremiumAmount = 19_800_000m, ContactStatus = "ALREADY", RenewalStatus = "1", FlagActive = "1", Remark = "Xe vay ngân hàng VCB" }
            };
            db.CarInsurances.AddRange(insList);
        }

        if (!await db.CarGuaranteeClaims.AnyAsync(ct))
        {
            db.CarGuaranteeClaims.AddRange(
                new CarGuaranteeClaim { Id = "grt-01", CarGrtNo = "GRT-2026-0101", PlateNo = "30K-512.88", VIN = "RLUCN81BDPN001842", BrandCode = "VELOCA", ProductGrpCode = "VLC-TCS", ProductCode = "VLC-TCS-D", ColorCode = "Trắng Ngọc Trai", DealerCode = "DL-HN01", IssueDesc = "Lỗi cảm biến áp suất lốp TPMS bánh trước trái", ClaimAmount = 3_450_000m, ClaimStatus = "Approved" },
                new CarGuaranteeClaim { Id = "grt-02", CarGrtNo = "GRT-2026-0102", PlateNo = "51K-882.19", VIN = "RLUCN81BDPN001849", BrandCode = "VELOCA", ProductGrpCode = "VLC-TCS", ProductCode = "VLC-TCS-D", ColorCode = "Đen Bóng", DealerCode = "DL-HCM01", IssueDesc = "Rung nhẹ chân máy ở dải tua 1.500 rpm", ClaimAmount = 6_800_000m, ClaimStatus = "Pending" },
                new CarGuaranteeClaim { Id = "grt-03", CarGrtNo = "GRT-2026-0103", PlateNo = "30K-990.05", VIN = "KMHKN81AFPU009112", BrandCode = "VELOCA", ProductGrpCode = "VLC-IQ5", ProductCode = "VLC-IQ5-EV", ColorCode = "Xanh Cyber", DealerCode = "DL-HN01", IssueDesc = "Thay van làm mát module pin theo BTL-2026-002", ClaimAmount = 12_500_000m, ClaimStatus = "Completed" },
                new CarGuaranteeClaim { Id = "grt-04", CarGrtNo = "GRT-2026-0104", PlateNo = "43A-771.05", VIN = "RLUCN81BDPN001855", BrandCode = "VELOCA", ProductGrpCode = "VLC-TCS", ProductCode = "VLC-TCS-D", ColorCode = "Bạc Ánh Kim", DealerCode = "DL-DN01", IssueDesc = "Màn hình AVN mất kết nối CarPlay không dây", ClaimAmount = 4_200_000m, ClaimStatus = "Approved" },
                new CarGuaranteeClaim { Id = "grt-05", CarGrtNo = "GRT-2026-0105", PlateNo = "30H-441.20", VIN = "RLUAC41CAPN002211", BrandCode = "VELOCA", ProductGrpCode = "VLC-ACN", ProductCode = "VLC-ACN-DB", ColorCode = "Đỏ Đô", DealerCode = "DL-HN02", IssueDesc = "Mô-tơ gập gương chiếu hậu bên phụ kẹt", ClaimAmount = 2_900_000m, ClaimStatus = "Completed" }
            );
        }

        if (!await db.DealerDiscounts.AnyAsync(ct))
        {
            db.DealerDiscounts.AddRange(
                new DealerDiscountRule { Id = "dsc-01", DiscountCode = "CK-HN01-26Q2", DealerCode = "DL-HN01", DealerName = "Veloca Thăng Long 3S", ModelCode = "VLC-TCS", DiscountType = "Percent", DiscountRate = 3.5m, DiscountAmount = 0m, EffDateStart = "2026-04-01", EffDateEnd = "2026-06-30", FlagActive = "1", Remark = "Thưởng doanh số quý 2/2026" },
                new DealerDiscountRule { Id = "dsc-02", DiscountCode = "CK-HCM01-26Q2", DealerCode = "DL-HCM01", DealerName = "Veloca Sài Gòn Nam 3S", ModelCode = "VLC-STF", DiscountType = "Fixed", DiscountAmount = 35_000_000m, EffDateStart = "2026-04-01", EffDateEnd = "2026-07-31", FlagActive = "1", Remark = "Hỗ trợ khuyến mãi SantaFe Hybrid" },
                new DealerDiscountRule { Id = "dsc-03", DiscountCode = "CK-DN01-26Q2", DealerCode = "DL-DN01", DealerName = "Veloca Sông Hàn 3S", ModelCode = "VLC-ACN", DiscountType = "Percent", DiscountRate = 2.8m, DiscountAmount = 0m, EffDateStart = "2026-04-01", EffDateEnd = "2026-08-31", FlagActive = "1", Remark = "Kích cầu Sedan B Miền Trung" },
                new DealerDiscountRule { Id = "dsc-04", DiscountCode = "CK-ALL-EV26", DealerCode = "ALL", DealerName = "Toàn hệ thống Đại lý 3S", ModelCode = "VLC-IQ5", DiscountType = "Fixed", DiscountAmount = 45_000_000m, EffDateStart = "2026-01-01", EffDateEnd = "2026-12-31", FlagActive = "1", Remark = "Ưu đãi xe điện IONIQ 5 toàn quốc" },
                new DealerDiscountRule { Id = "dsc-05", DiscountCode = "CK-CT01-MPV", DealerCode = "DL-CT01", DealerName = "Veloca Tây Đô 3S", ModelCode = "VLC-CST", DiscountType = "Percent", DiscountRate = 3.0m, DiscountAmount = 0m, EffDateStart = "2026-05-01", EffDateEnd = "2026-09-30", FlagActive = "1", Remark = "Chương trình xe gia đình ĐBSCL" }
            );
        }

        if (!await db.PriceSyncJobRuns.AnyAsync(ct))
        {
            db.PriceSyncJobRuns.AddRange(
                new PriceSyncJobRun { Id = "job-01", JobCode = "JOB-GIA-20260601-01", TriggeredBy = "Scheduler (02:00 UTC+7)", SkusProcessed = 16, PricesUpdated = 6, DurationMs = 142, Status = "Completed", Summary = "Đồng bộ bảng giá Q2/2026 và chiết khấu đại lý vùng 1-4 thành công." },
                new PriceSyncJobRun { Id = "job-02", JobCode = "JOB-GIA-20260605-01", TriggeredBy = "admin@veloca.vn", SkusProcessed = 16, PricesUpdated = 4, DurationMs = 118, Status = "Completed", Summary = "Áp dụng ưu đãi dòng Hybrid & EV tháng 06/2026 cho 16 đại lý." }
            );
        }

        if (!await db.NetworkTenants.AnyAsync(ct))
        {
            db.NetworkTenants.AddRange(
                new NetworkTenant { Id = "net-01", NetworkId = "NET-701001", OrgId = "ORG-VELOCA-HQ", NetworkName = "Hệ thống Veloca Việt Nam (HQ)", TaxCode = "0108991122", ProvinceCode = "HN", PackageCode = "PKG-ENT-365", DbShard = "miniveloca-pg-01", AdminEmail = "hq@veloca.vn", Status = "Active" },
                new NetworkTenant { Id = "net-02", NetworkId = "NET-701002", OrgId = "ORG-HN01", NetworkName = "Mạng lưới Đại lý Veloca Thăng Long", TaxCode = "0102839401", ProvinceCode = "HN", PackageCode = "PKG-DLR-PRO", DbShard = "miniveloca-pg-01", AdminEmail = "thanglong@veloca.vn", Status = "Active" },
                new NetworkTenant { Id = "net-03", NetworkId = "NET-701003", OrgId = "ORG-HCM01", NetworkName = "Mạng lưới Đại lý Veloca Sài Gòn Nam", TaxCode = "0309182734", ProvinceCode = "SG", PackageCode = "PKG-ENT-365", DbShard = "miniveloca-pg-02", AdminEmail = "saigonnam@veloca.vn", Status = "Active" },
                new NetworkTenant { Id = "net-04", NetworkId = "NET-701004", OrgId = "ORG-DN01", NetworkName = "Mạng lưới Đại lý Veloca Sông Hàn", TaxCode = "0401928374", ProvinceCode = "DN", PackageCode = "PKG-DLR-STD", DbShard = "miniveloca-pg-02", AdminEmail = "songhan@veloca.vn", Status = "Active" }
            );
        }

        if (!await db.DealerContracts.AnyAsync(ct))
        {
            db.DealerContracts.AddRange(
                new DealerContract { Id = "ctr-01", ContractNo = "HDMB-HN01-2026-001", ContractName = "HĐMB Xe Veloca Tucson 2.0 Dầu", ContractType = "Cá nhân", ContractDate = "2026-05-12", DealerCode = "DL-HN01", CustomerCode = "KH-0001", CustomerName = "Nguyễn Văn Hùng", CustomerPhone = "0903123456", ModelName = "Veloca Tucson 2.0 Dầu Đặc Biệt", ColorExtNameVN = "Trắng Ngọc Trai", VIN = "RLUCN81BDPN001842", DepositAmount = 100_000_000m, SubTotalBeforeVat = 871_818_182m, VatAmount = 87_181_818m, TotalAfterVat = 959_000_000m, OtherCost = 12_000_000m, PromoAmount = 25_000_000m, RegFee = 115_000_000m, SalesPerson = "Trần Minh Quân", Status = "Delivered" },
                new DealerContract { Id = "ctr-02", ContractNo = "HDMB-HCM01-2026-002", ContractName = "HĐMB Xe Veloca SantaFe Hybrid", ContractType = "Doanh nghiệp", ContractDate = "2026-05-18", DealerCode = "DL-HCM01", CustomerCode = "KH-0003", CustomerName = "Công ty TNHH Vận Tải Hoàng Long", CustomerPhone = "0988776655", ModelName = "Veloca SantaFe 1.6 Turbo Hybrid", ColorExtNameVN = "Đen Bóng", VIN = "RLUSN81HEPN007701", DepositAmount = 150_000_000m, SubTotalBeforeVat = 1_240_909_091m, VatAmount = 124_090_909m, TotalAfterVat = 1_365_000_000m, OtherCost = 15_000_000m, PromoAmount = 35_000_000m, RegFee = 160_000_000m, SalesPerson = "Lê Hoài Nam", Status = "Signed" },
                new DealerContract { Id = "ctr-03", ContractNo = "HDMB-HN01-2026-003", ContractName = "HĐMB Xe Veloca IONIQ 5 EV", ContractType = "Trả góp", ContractDate = "2026-05-24", DealerCode = "DL-HN01", CustomerCode = "KH-0002", CustomerName = "Trần Thị Lan Anh", CustomerPhone = "0912345678", ModelName = "Veloca IONIQ 5 Prestige EV", ColorExtNameVN = "Xanh Cyber", VIN = "KMHKN81AFPU009112", DepositAmount = 120_000_000m, SubTotalBeforeVat = 1_318_181_818m, VatAmount = 131_818_182m, TotalAfterVat = 1_450_000_000m, OtherCost = 8_000_000m, PromoAmount = 45_000_000m, RegFee = 22_000_000m, SalesPerson = "Trần Minh Quân", Status = "Delivered" },
                new DealerContract { Id = "ctr-04", ContractNo = "HDMB-DN01-2026-004", ContractName = "HĐMB Xe Veloca Accent Đặc Biệt", ContractType = "Trả góp", ContractDate = "2026-05-28", DealerCode = "DL-DN01", CustomerCode = "KH-0004", CustomerName = "Lê Quốc Bảo", CustomerPhone = "0933445566", ModelName = "Veloca Accent 1.5 AT Đặc Biệt", ColorExtNameVN = "Đỏ Đô", VIN = "RLUAC41CAPN002290", DepositAmount = 50_000_000m, SubTotalBeforeVat = 517_272_727m, VatAmount = 51_727_273m, TotalAfterVat = 569_000_000m, OtherCost = 5_000_000m, PromoAmount = 15_000_000m, RegFee = 68_000_000m, SalesPerson = "Nguyễn Văn Hải", Status = "Signed" },
                new DealerContract { Id = "ctr-05", ContractNo = "HDMB-CT01-2026-005", ContractName = "HĐMB Xe Veloca Custin 2.0T", ContractType = "Doanh nghiệp", ContractDate = "2026-06-01", DealerCode = "DL-CT01", CustomerCode = "KH-0009", CustomerName = "Công ty CP Logistics Tây Đô", CustomerPhone = "02923778899", ModelName = "Veloca Custin 2.0T Cao Cấp", ColorExtNameVN = "Xám Titan", VIN = "RLUCS81TPN003318", DepositAmount = 100_000_000m, SubTotalBeforeVat = 908_181_818m, VatAmount = 90_818_182m, TotalAfterVat = 999_000_000m, OtherCost = 10_000_000m, PromoAmount = 20_000_000m, RegFee = 110_000_000m, SalesPerson = "Võ Thanh Phong", Status = "Signed" },
                new DealerContract { Id = "ctr-06", ContractNo = "HDMB-HP01-2026-006", ContractName = "HĐMB Xe Veloca Creta Cao Cấp", ContractType = "Cá nhân", ContractDate = "2026-06-02", DealerCode = "DL-HP01", CustomerCode = "KH-0005", CustomerName = "Phạm Minh Đức", CustomerPhone = "0977889900", ModelName = "Veloca Creta 1.5 Cao Cấp", ColorExtNameVN = "Bạc Ánh Kim", VIN = "RLUCR41CDPN004512", DepositAmount = 60_000_000m, SubTotalBeforeVat = 635_454_545m, VatAmount = 63_545_455m, TotalAfterVat = 699_000_000m, OtherCost = 6_000_000m, PromoAmount = 18_000_000m, RegFee = 82_000_000m, SalesPerson = "Đỗ Hải Yến", Status = "Cancelled" },
                new DealerContract { Id = "ctr-07", ContractNo = "HDMB-HCM02-2026-007", ContractName = "HĐMB Xe Veloca Palisade Prestige", ContractType = "Cá nhân", ContractDate = "2026-06-04", DealerCode = "DL-HCM02", CustomerCode = "KH-0007", CustomerName = "Võ Thị Ngọc Hân", CustomerPhone = "0909887766", ModelName = "Veloca Palisade Prestige 2.2D", ColorExtNameVN = "Xanh Lục Bảo", VIN = "RLUPL81DPN009981", DepositAmount = 200_000_000m, SubTotalBeforeVat = 1_444_545_455m, VatAmount = 144_454_545m, TotalAfterVat = 1_589_000_000m, OtherCost = 18_000_000m, PromoAmount = 30_000_000m, RegFee = 190_000_000m, SalesPerson = "Nguyễn Hoàng Phúc", Status = "Signed" },
                new DealerContract { Id = "ctr-08", ContractNo = "HDMB-BD01-2026-008", ContractName = "HĐMB Xe Veloca Stargazer X", ContractType = "Trả góp", ContractDate = "2026-06-05", DealerCode = "DL-BD01", CustomerCode = "KH-0008", CustomerName = "Đặng Thanh Tùng", CustomerPhone = "0918223344", ModelName = "Veloca Stargazer X Cao Cấp", ColorExtNameVN = "Trắng Ngọc Trai", VIN = "RLUSG41XPN006620", DepositAmount = 50_000_000m, SubTotalBeforeVat = 544_545_455m, VatAmount = 54_454_545m, TotalAfterVat = 599_000_000m, OtherCost = 5_000_000m, PromoAmount = 12_000_000m, RegFee = 65_000_000m, SalesPerson = "Huỳnh Minh Khang", Status = "Draft" }
            );
        }

        if (!await db.SalesInvoices.AnyAsync(ct))
        {
            db.SalesInvoices.AddRange(
                new SalesInvoice { Id = "inv-01", InvoiceNo = "0000184", SerialNo = "1C26TVL", InvoiceDate = "2026-05-15", ContractNo = "HDMB-HN01-2026-001", TaxCode = "0100123456", CustomerCode = "KH-0001", CustomerName = "Nguyễn Văn Hùng", Qty = 1, SubTotal = 871_818_182m, TaxAmount = 87_181_818m, TotalAmount = 959_000_000m, Status = "Paid", Description = "Xuất hóa đơn GTGT xe Veloca Tucson 2.0 Dầu Đặc Biệt" },
                new SalesInvoice { Id = "inv-02", InvoiceNo = "0000185", SerialNo = "1C26TVL", InvoiceDate = "2026-05-26", ContractNo = "HDMB-HN01-2026-003", TaxCode = "0100234567", CustomerCode = "KH-0002", CustomerName = "Trần Thị Lan Anh", Qty = 1, SubTotal = 1_318_181_818m, TaxAmount = 131_818_182m, TotalAmount = 1_450_000_000m, Status = "Paid", Description = "Xuất hóa đơn GTGT xe điện Veloca IONIQ 5 Prestige" },
                new SalesInvoice { Id = "inv-03", InvoiceNo = "0000186", SerialNo = "1C26TSG", InvoiceDate = "2026-06-02", ContractNo = "HDMB-HCM01-2026-002", TaxCode = "0312345678", CustomerCode = "KH-0003", CustomerName = "Công ty TNHH Vận Tải Hoàng Long", Qty = 1, SubTotal = 1_240_909_091m, TaxAmount = 124_090_909m, TotalAmount = 1_365_000_000m, Status = "Issued", Description = "Xuất hóa đơn GTGT xe Veloca SantaFe Hybrid" },
                new SalesInvoice { Id = "inv-04", InvoiceNo = "0000187", SerialNo = "1C26TDN", InvoiceDate = "2026-06-04", ContractNo = "HDMB-DN01-2026-004", TaxCode = "0400456789", CustomerCode = "KH-0004", CustomerName = "Lê Quốc Bảo", Qty = 1, SubTotal = 517_272_727m, TaxAmount = 51_727_273m, TotalAmount = 569_000_000m, Status = "Issued", Description = "Xuất hóa đơn GTGT xe Veloca Accent 1.5 AT" },
                new SalesInvoice { Id = "inv-05", InvoiceNo = "0000188", SerialNo = "1C26TCT", InvoiceDate = "2026-06-05", ContractNo = "HDMB-CT01-2026-005", TaxCode = "1800890123", CustomerCode = "KH-0009", CustomerName = "Công ty CP Logistics Tây Đô", Qty = 1, SubTotal = 908_181_818m, TaxAmount = 90_818_182m, TotalAmount = 999_000_000m, Status = "Issued", Description = "Xuất hóa đơn GTGT xe Veloca Custin 2.0T" }
            );
        }

        if (!await db.HandoverMinutes.AnyAsync(ct))
        {
            var defaultChecklist = JsonSerializer.Serialize(new Dictionary<string, bool>
            {
                ["FlagGoodExternal"] = true,
                ["FlagGoodTire"] = true,
                ["FlagGoodSideMirror"] = true,
                ["FlagEnoughOil"] = true,
                ["FlagEnoughBrakeFluid"] = true,
                ["FlagGoodBrakeSystem"] = true,
                ["FlagGoodLightingSystem"] = true,
                ["FlagGoodAirCondition"] = true,
                ["FlagVehicleEquipmentKit"] = true,
                ["FlagSalesInvoiceOriginal"] = true,
                ["FlagWarrantyBook"] = true
            });

            db.HandoverMinutes.AddRange(
                new HandoverMinutes
                {
                    Id = "ho-01", HandoverNo = "BBBG-HN01-2026-001", DlrContractNo = "HDMB-HN01-2026-001",
                    DealerName = "Veloca Thăng Long 3S", CompanyAddress = "Số 18 Phạm Hùng, Nam Từ Liêm, Hà Nội",
                    AuthorizeSignCtrName = "Nguyễn Quang Minh", DealerPhoneNo = "02437891122",
                    CustomerName = "Nguyễn Văn Hùng", CustomerPhoneNo = "0903123456", CustomerAddress = "28 Cầu Giấy, Hà Nội",
                    ModelName = "Veloca Tucson 2.0 Dầu Đặc Biệt", ColorExtNameVN = "Trắng Ngọc Trai",
                    VIN = "RLUCN81BDPN001842", EngineNo = "D4HA-PN881204",
                    ChecklistJson = defaultChecklist,
                    PromotionalGifts = "Phim cách nhiệt 3M Crystalline, Thảm sàn 6D, Camera hành trình",
                    OtherNotes = "Đã hướng dẫn lịch bảo dưỡng 1.000 km đầu tiên và kích hoạt ứng dụng Veloca Care.",
                    FlagTestDrive = true, UserAuthorization = "Trần Minh Quân", HandoverDate = "2026-05-16", Status = "Signed"
                },
                new HandoverMinutes
                {
                    Id = "ho-02", HandoverNo = "BBBG-HN01-2026-002", DlrContractNo = "HDMB-HN01-2026-003",
                    DealerName = "Veloca Thăng Long 3S", CompanyAddress = "Số 18 Phạm Hùng, Nam Từ Liêm, Hà Nội",
                    AuthorizeSignCtrName = "Nguyễn Quang Minh", DealerPhoneNo = "02437891122",
                    CustomerName = "Trần Thị Lan Anh", CustomerPhoneNo = "0912345678", CustomerAddress = "15 Trần Duy Hưng, Hà Nội",
                    ModelName = "Veloca IONIQ 5 Prestige EV", ColorExtNameVN = "Xanh Cyber",
                    VIN = "KMHKN81AFPU009112", EngineNo = "EM16-PU449012",
                    ChecklistJson = defaultChecklist,
                    PromotionalGifts = "Bộ sạc AC tại nhà 7.4kW, Thẻ sạc nhanh 12 tháng",
                    OtherNotes = "Bàn giao đủ 2 chìa khóa thông minh, bộ chuyển đổi V2L và sổ bảo hành pin 7 năm.",
                    FlagTestDrive = true, UserAuthorization = "Trần Minh Quân", HandoverDate = "2026-05-27", Status = "Signed"
                },
                new HandoverMinutes
                {
                    Id = "ho-03", HandoverNo = "BBBG-HCM01-2026-003", DlrContractNo = "HDMB-HCM01-2026-002",
                    DealerName = "Veloca Sài Gòn Nam 3S", CompanyAddress = "420 Nguyễn Văn Linh, Quận 7, TP.HCM",
                    AuthorizeSignCtrName = "Lê Minh Tuấn", DealerPhoneNo = "02854129988",
                    CustomerName = "Công ty TNHH Vận Tải Hoàng Long", CustomerPhoneNo = "0988776655", CustomerAddress = "120 Võ Văn Kiệt, Q.1, TP.HCM",
                    ModelName = "Veloca SantaFe 1.6 Turbo Hybrid", ColorExtNameVN = "Đen Bóng",
                    VIN = "RLUSN81HEPN007701", EngineNo = "G4FP-PN992108",
                    ChecklistJson = defaultChecklist,
                    PromotionalGifts = "Gói bảo dưỡng 3 năm, Bơm lốp điện tử Veloca",
                    OtherNotes = "Chờ hoàn tất bấm biển số định danh doanh nghiệp.",
                    FlagTestDrive = true, UserAuthorization = "Lê Hoài Nam", HandoverDate = "2026-06-03", Status = "Draft"
                }
            );
        }

        if (!await db.BorrowCommitments.AnyAsync(ct))
        {
            db.BorrowCommitments.AddRange(
                new BorrowCommitment
                {
                    Id = "brw-01", BorrowNo = "CKMX-DN01-2026-001", DealerName = "Veloca Sông Hàn 3S",
                    CompanyAddress = "158 Duy Tân, Hải Châu, Đà Nẵng", DealerPhoneNo = "02363628899",
                    CustomerName = "Lê Quốc Bảo", DlrContractNo = "HDMB-DN01-2026-004",
                    ModelName = "Veloca Accent 1.5 AT Đặc Biệt", ColorExtNameVN = "Đỏ Đô",
                    ContractType = "Trả góp (Vietcombank)", UnitPrice = 569_000_000m, TotalPmtVal = 170_700_000m,
                    VIN = "RLUAC41CAPN002290", BrReason = "Khách hàng mượn xe đi đăng ký biển số & chờ ngân hàng giải ngân phần vay 70%",
                    BrFromDate = "2026-06-01", BrToDate = "2026-06-08",
                    SalesAdvisor = "Nguyễn Văn Hải", UserAuthorization = "Đặng Hữu Phước", Status = "Active"
                },
                new BorrowCommitment
                {
                    Id = "brw-02", BorrowNo = "CKMX-BD01-2026-002", DealerName = "Veloca Bình Dương 3S",
                    CompanyAddress = "45 Đại lộ Bình Dương, Thuận An", DealerPhoneNo = "02743785566",
                    CustomerName = "Đặng Thanh Tùng", DlrContractNo = "HDMB-BD01-2026-008",
                    ModelName = "Veloca Stargazer X Cao Cấp", ColorExtNameVN = "Trắng Ngọc Trai",
                    ContractType = "Trả góp (VPBank)", UnitPrice = 599_000_000m, TotalPmtVal = 120_000_000m,
                    VIN = "RLUSG41XPN006620", BrReason = "Mượn xe kiểm tra lắp phụ kiện và hoàn thiện giải ngân ngân hàng",
                    BrFromDate = "2026-05-20", BrToDate = "2026-05-25",
                    SalesAdvisor = "Huỳnh Minh Khang", UserAuthorization = "Huỳnh Quốc Bảo", Status = "Returned"
                }
            );
        }

        if (!await db.CancellationMinutes.AnyAsync(ct))
        {
            db.CancellationMinutes.AddRange(
                new CancellationMinutes
                {
                    Id = "cnc-01", CancelCtrNo = "BBHH-HP01-2026-001", CancelCtrTypeName = "Khách đổi dòng xe SantaFe Hybrid",
                    DealerName = "Veloca Hải Phòng 3S", CompanyAddress = "742 Nguyễn Văn Linh, Lê Chân, Hải Phòng",
                    TaxCode = "0201827364", AuthorizeSignCtrName = "Vũ Đức Thắng",
                    CustomerName = "Phạm Minh Đức", CustomerPhoneNo = "0977889900", CustomerAddress = "19 Lạch Tray, Hải Phòng",
                    IDCardNo = "031091008821", DlrContractNo = "HDMB-HP01-2026-006", ContractDate = "2026-06-02",
                    ModelName = "Veloca Creta 1.5 Cao Cấp", ColorExtNameVN = "Bạc Ánh Kim", UnitPrice = 699_000_000m,
                    CancelReason = "Khách hàng chuyển đổi nhu cầu sang xe 7 chỗ SantaFe Hybrid nên thanh lý hợp đồng cũ và hoàn cọc theo thỏa thuận.",
                    TotalPmtVal = 60_000_000m, DepositRefundVal = 60_000_000m,
                    BankAccountNo = "0031000889912", BankName = "Vietcombank Hải Phòng",
                    CancelDate = "2026-06-05", Status = "Approved"
                }
            );
        }

        if (!await db.InventoryInbounds.AnyAsync(ct))
        {
            var invRows = new[]
            {
                ("PNK-2026-001", "KHO-HN01", "Kho Tổng Thăng Long", "VLC-TCS-D", "Veloca Tucson 2.0 Dầu Đặc Biệt", 4, 889_000_000m, 0m, "Chiếc", "QR-VLCTCS-2605-001", "BOX-TC-01", "CAN-MB-01", "LOT-202605A", "RLUCN81BDPN001842", "CA-01", "KTV-01"),
                ("PNK-2026-002", "KHO-HN01", "Kho Tổng Thăng Long", "VLC-IQ5-EV", "Veloca IONIQ 5 Prestige EV", 2, 1_345_000_000m, 0m, "Chiếc", "QR-VLCIQ5-2605-002", "BOX-EV-02", "CAN-MB-02", "LOT-202605B", "KMHKN81AFPU009112", "CA-01", "KTV-01"),
                ("PNK-2026-003", "KHO-HCM01", "Kho Sài Gòn Nam", "VLC-STF-HEV", "Veloca SantaFe 1.6 Turbo Hybrid", 5, 1_268_000_000m, 10_000_000m, "Chiếc", "QR-VLCSTF-2605-003", "BOX-SF-05", "CAN-MN-01", "LOT-202605C", "RLUSN81HEPN007701", "CA-02", "KTV-05"),
                ("PNK-2026-004", "KHO-DN01", "Kho Sông Hàn Đà Nẵng", "VLC-ACN-DB", "Veloca Accent 1.5 AT Đặc Biệt", 8, 522_000_000m, 0m, "Chiếc", "QR-VLCACN-2606-004", "BOX-AC-08", "CAN-MT-01", "LOT-202606A", "RLUAC41CAPN002290", "CA-01", "KTV-03"),
                ("PNK-2026-005", "KHO-CT01", "Kho Tây Đô Cần Thơ", "VLC-CST-20T", "Veloca Custin 2.0T Cao Cấp", 3, 928_000_000m, 0m, "Chiếc", "QR-VLCCST-2606-005", "BOX-CS-03", "CAN-MK-01", "LOT-202606B", "RLUCS81TPN003318", "CA-01", "KTV-07"),
                ("PNK-2026-006", "KHO-HN02", "Kho Phụ tùng Long Biên", "PT-ECU-8810", "Hộp điều khiển ECU Smartstream", 25, 14_200_000m, 5_000_000m, "Cái", "QR-PTECU-2606-006", "BOX-PT-25", "CAN-PT-01", "LOT-PT-2606", "SR-ECU-881001..25", "CA-02", "KTV-06"),
                ("PNK-2026-007", "KHO-HCM02", "Kho Phụ tùng Thủ Đức", "PT-BRK-4520", "Bộ má phanh gốm trước Tucson/SantaFe", 60, 2_450_000m, 0m, "Bộ", "QR-PTBRK-2606-007", "BOX-PT-60", "CAN-PT-02", "LOT-PT-2606", "SR-BRK-452001..60", "CA-01", "KTV-02"),
                ("PNK-2026-008", "KHO-BD01", "Kho Bình Dương VSIP", "VLC-PLS-PRE", "Veloca Palisade Prestige 2.2D", 2, 1_475_000_000m, 0m, "Chiếc", "QR-VLCPLS-2606-008", "BOX-PL-02", "CAN-MN-04", "LOT-202606C", "RLUPL81DPN009981", "CA-01", "KTV-05")
            };
            db.InventoryInbounds.AddRange(invRows.Select((r, idx) => new InventoryInbound
            {
                Id = $"invn-{idx + 1:00}",
                InvInNo = r.Item1, InvCodeInActual = r.Item2, InvName = r.Item3,
                ProductCode = r.Item4, ProductName = r.Item5, Qty = r.Item6,
                UnitPriceIn = r.Item7, DiscountVal = r.Item8,
                ValInAfterDesc = (r.Item6 * r.Item7) - r.Item8,
                UnitCode = r.Item9, QRCode = r.Item10, BoxNo = r.Item11, CanNo = r.Item12,
                ProductLotNo = r.Item13, SerialNo = r.Item14, ShiftInCode = r.Item15,
                UserKCS = r.Item16, Status = "Completed", InboundDate = "2026-06-01"
            }));
        }

        if (!await db.LicensePackages.AnyAsync(ct))
        {
            db.LicensePackages.AddRange(
                new LicensePackage { Id = "pkg-01", PackageCode = "PKG-DLR-STD", PackageName = "Veloca iDealer Standard", LicenseType = "Dealer", SubscriptionType = "Yearly", MonthlyPrice = 3_900_000m, MaxUsers = 25, MaxMonthlyCalls = 4000, Description = "Quản lý hợp đồng, bàn giao xe, hóa đơn GTGT và kho QR cho Đại lý 1S/2S", FlagActive = "1" },
                new LicensePackage { Id = "pkg-02", PackageCode = "PKG-DLR-PRO", PackageName = "Veloca iDealer Pro 3S", LicenseType = "Dealer", SubscriptionType = "Yearly", MonthlyPrice = 6_800_000m, MaxUsers = 60, MaxMonthlyCalls = 12000, Description = "Đầy đủ nghiệp vụ 3S: Hợp đồng, Bảo hành, Bảo hiểm tái tục, Kho QR/Serial & Copilot AI", FlagActive = "1" },
                new LicensePackage { Id = "pkg-03", PackageCode = "PKG-CRM-OMNI", PackageName = "VelocaPortal Omnichannel CSKH", LicenseType = "CRM", SubscriptionType = "Monthly", MonthlyPrice = 4_500_000m, MaxUsers = 40, MaxMonthlyCalls = 20000, Description = "Tổng đài Call_Call, Chiến dịch Cpn_Campaign, eTicket SLA & Email Batch", FlagActive = "1" },
                new LicensePackage { Id = "pkg-04", PackageCode = "PKG-ENT-365", PackageName = "Veloca Enterprise Suite 365", LicenseType = "Enterprise", SubscriptionType = "Yearly", MonthlyPrice = 14_900_000m, MaxUsers = 250, MaxMonthlyCalls = 80000, Description = "Toàn bộ hệ sinh thái VinaCore Veloca + iDealer + VelocaPortal đa chi nhánh", FlagActive = "1" }
            );
        }

        if (!await db.LicenseSubscriptions.AnyAsync(ct))
        {
            db.LicenseSubscriptions.AddRange(
                new LicenseSubscription { Id = "sub-01", OrderNo = "ORD-LIC-2026-001", OrgId = "ORG-VELOCA-HQ", DealerName = "Hệ thống Veloca Việt Nam (HQ)", PackageCode = "PKG-ENT-365", PackageName = "Veloca Enterprise Suite 365", SubscriptionType = "Yearly", DiscountCode = "HQ-PARTNER-10", TotalCost = 160_920_000m, PaymentStatus = "Paid", OrderStatus = "Active", StartDate = "2026-01-01", EndDate = "2026-12-31", UsedSeats = 148, QuotaLimit = 250 },
                new LicenseSubscription { Id = "sub-02", OrderNo = "ORD-LIC-2026-002", OrgId = "ORG-HN01", DealerName = "Veloca Thăng Long 3S", PackageCode = "PKG-DLR-PRO", PackageName = "Veloca iDealer Pro 3S", SubscriptionType = "Yearly", DiscountCode = "DLR-3S-2026", TotalCost = 73_440_000m, PaymentStatus = "Paid", OrderStatus = "Active", StartDate = "2026-02-01", EndDate = "2027-01-31", UsedSeats = 46, QuotaLimit = 60 },
                new LicenseSubscription { Id = "sub-03", OrderNo = "ORD-LIC-2026-003", OrgId = "ORG-HCM01", DealerName = "Veloca Sài Gòn Nam 3S", PackageCode = "PKG-ENT-365", PackageName = "Veloca Enterprise Suite 365", SubscriptionType = "Yearly", DiscountCode = "", TotalCost = 178_800_000m, PaymentStatus = "Paid", OrderStatus = "Active", StartDate = "2026-03-01", EndDate = "2027-02-28", UsedSeats = 112, QuotaLimit = 250 },
                new LicenseSubscription { Id = "sub-04", OrderNo = "ORD-LIC-2026-004", OrgId = "ORG-DN01", DealerName = "Veloca Sông Hàn 3S", PackageCode = "PKG-DLR-STD", PackageName = "Veloca iDealer Standard", SubscriptionType = "Yearly", DiscountCode = "", TotalCost = 46_800_000m, PaymentStatus = "Paid", OrderStatus = "Active", StartDate = "2026-01-15", EndDate = "2027-01-14", UsedSeats = 23, QuotaLimit = 25 },
                new LicenseSubscription { Id = "sub-05", OrderNo = "ORD-LIC-2026-005", OrgId = "ORG-CT01", DealerName = "Veloca Tây Đô 3S", PackageCode = "PKG-CRM-OMNI", PackageName = "VelocaPortal Omnichannel CSKH", SubscriptionType = "Monthly", DiscountCode = "TRY-MK", TotalCost = 4_500_000m, PaymentStatus = "Pending", OrderStatus = "Pending", StartDate = "2026-06-01", EndDate = "2026-07-01", UsedSeats = 12, QuotaLimit = 40 }
            );
        }

        if (!await db.OmniCampaigns.AnyAsync(ct))
        {
            db.OmniCampaigns.AddRange(
                new OmniCampaign { Id = "cpn-01", CampaignCode = "CPN-2026-INS", CampaignName = "Chiến dịch Tái tục Bảo hiểm Thân vỏ Q2", CampaignTypeName = "Tái tục bảo hiểm", DTimeStart = "2026-05-01", DTimeEnd = "2026-06-30", MaxCall = 1500, CallRate = 84.5m, CustomerRate = 62.3m, QtyCustomer = 420, CampaignStatus = "Running", ListAgentName = "Lan Hương, Minh Thư, Quốc Khánh", CampaignDesc = "Nhắc tái tục hợp đồng PVI/Bảo Việt hết hạn trong 45 ngày" },
                new OmniCampaign { Id = "cpn-02", CampaignCode = "CPN-2026-BTL", CampaignName = "Triệu hồi kỹ thuật BTL-2026-001 (Tucson ECU)", CampaignTypeName = "Thu hồi kỹ thuật", DTimeStart = "2026-05-15", DTimeEnd = "2026-09-30", MaxCall = 2000, CallRate = 91.2m, CustomerRate = 78.0m, QtyCustomer = 310, CampaignStatus = "Running", ListAgentName = "Ngọc Ánh, KTV-01, KTV-02", CampaignDesc = "Đặt lịch hẹn xưởng cập nhật Firmware ECU miễn phí" },
                new OmniCampaign { Id = "cpn-03", CampaignCode = "CPN-2026-CSI", CampaignName = "Khảo sát hài lòng khách nhận xe mới (CSI)", CampaignTypeName = "Chăm sóc sau bán", DTimeStart = "2026-04-01", DTimeEnd = "2026-06-30", MaxCall = 1000, CallRate = 88.0m, CustomerRate = 81.4m, QtyCustomer = 265, CampaignStatus = "Running", ListAgentName = "Thu Hà, Thảo Vy", CampaignDesc = "Đo lường NPS 7 ngày sau khi ký Biên bản bàn giao xe" },
                new OmniCampaign { Id = "cpn-04", CampaignCode = "CPN-2026-HEV", CampaignName = "Mời lái thử SantaFe Hybrid & IONIQ 5", CampaignTypeName = "Sự kiện Showroom", DTimeStart = "2026-03-01", DTimeEnd = "2026-05-15", MaxCall = 1200, CallRate = 79.4m, CustomerRate = 48.2m, QtyCustomer = 510, CampaignStatus = "Finished", ListAgentName = "Trần Minh Quân, Lê Hoài Nam", CampaignDesc = "Chăm sóc lead đăng ký sự kiện EV Weekend" }
            );
        }

        if (!await db.CallLogs.AnyAsync(ct))
        {
            db.CallLogs.AddRange(
                new CallLog { Id = "cal-01", CallId = "CALL-260605-001", CampaignCode = "CPN-2026-INS", CustomerName = "Lê Quốc Bảo", RemoteNumber = "0933445566", CallType = "Outbound", State = "Answered", TalkTimeSeconds = 194, AgentUserName = "Lan Hương", StartDTime = "2026-06-05 09:15", EndReason = "NormalClearing" },
                new CallLog { Id = "cal-02", CallId = "CALL-260605-002", CampaignCode = "CPN-2026-BTL", CustomerName = "Nguyễn Văn Hùng", RemoteNumber = "0903123456", CallType = "Outbound", State = "Answered", TalkTimeSeconds = 248, AgentUserName = "Ngọc Ánh", StartDTime = "2026-06-05 09:42", EndReason = "AppointmentBooked" },
                new CallLog { Id = "cal-03", CallId = "CALL-260605-003", CampaignCode = "CPN-2026-CSI", CustomerName = "Trần Thị Lan Anh", RemoteNumber = "0912345678", CallType = "Outbound", State = "Answered", TalkTimeSeconds = 165, AgentUserName = "Thu Hà", StartDTime = "2026-06-05 10:18", EndReason = "NpsScore10" },
                new CallLog { Id = "cal-04", CallId = "CALL-260605-004", CampaignCode = "CPN-2026-INS", CustomerName = "Đặng Thanh Tùng", RemoteNumber = "0918223344", CallType = "Outbound", State = "Missed", TalkTimeSeconds = 0, AgentUserName = "Minh Thư", StartDTime = "2026-06-05 11:05", EndReason = "NoAnswer" },
                new CallLog { Id = "cal-05", CallId = "CALL-260605-005", CampaignCode = "CPN-2026-BTL", CustomerName = "Phạm Minh Đức", RemoteNumber = "0977889900", CallType = "Inbound", State = "Answered", TalkTimeSeconds = 312, AgentUserName = "Quốc Khánh", StartDTime = "2026-06-05 14:20", EndReason = "TicketLinked" }
            );
        }

        if (!await db.SupportTickets.AnyAsync(ct))
        {
            db.SupportTickets.AddRange(
                new SupportTicket { Id = "tk-01", TicketCode = "ET-2026-0412", TicketName = "Đặt lịch cập nhật ECU theo BTL-2026-001", TicketDetail = "Khách hàng yêu cầu đặt lịch 09:00 thứ 7 tại Veloca Thăng Long 3S.", CustomerName = "Nguyễn Văn Hùng", CustomerPhoneNo = "0903123456", CustomerEmail = "hung.nv@gmail.com", TicketType = "Chiến dịch Kỹ thuật", TicketPriority = "High", TicketStatus = "Closed", AgentName = "Ngọc Ánh", DepartmentName = "Dịch vụ Kỹ thuật", SLALevel = "SLA-2H", TicketDeadline = "2026-06-05 12:00", TicketWarning = "Hoàn thành đúng hạn" },
                new SupportTicket { Id = "tk-02", TicketCode = "ET-2026-0413", TicketName = "Yêu cầu báo giá tái tục bảo hiểm PVI xe 51K-882.19", TicketDetail = "Khách cần báo giá 2 gói: có thủy kích và tiêu chuẩn cho xe doanh nghiệp.", CustomerName = "Công ty TNHH Vận Tải Hoàng Long", CustomerPhoneNo = "0988776655", CustomerEmail = "ketoan@hoanglongtrans.vn", TicketType = "Bảo hiểm Tái tục", TicketPriority = "Normal", TicketStatus = "Processing", AgentName = "Lan Hương", DepartmentName = "CSKH Bảo hiểm", SLALevel = "SLA-4H", TicketDeadline = "2026-06-06 16:00", TicketWarning = "Còn 6 giờ SLA" },
                new SupportTicket { Id = "tk-03", TicketCode = "ET-2026-0414", TicketName = "Hỗ trợ xuất lại hóa đơn GTGT bản thể hiện", TicketDetail = "Cập nhật mã số thuế doanh nghiệp trên đơn hàng HDMB-CT01-2026-005.", CustomerName = "Công ty CP Logistics Tây Đô", CustomerPhoneNo = "02923778899", CustomerEmail = "admin@taydologistics.vn", TicketType = "Kế toán / Hóa đơn", TicketPriority = "High", TicketStatus = "New", AgentName = "Thu Hà", DepartmentName = "Kế toán Đại lý", SLALevel = "SLA-2H", TicketDeadline = "2026-06-06 11:30", TicketWarning = "Sắp tới hạn SLA" },
                new SupportTicket { Id = "tk-04", TicketCode = "ET-2026-0415", TicketName = "Hỏi tiến độ hoàn cọc hợp đồng HDMB-HP01-2026-006", TicketDetail = "Đã ký biên bản hủy BBHH-HP01-2026-001 ngày 05/06/2026.", CustomerName = "Phạm Minh Đức", CustomerPhoneNo = "0977889900", CustomerEmail = "duc.pham@outlook.com", TicketType = "Hợp đồng iDealer", TicketPriority = "Urgent", TicketStatus = "Overdue", AgentName = "Minh Thư", DepartmentName = "Kinh doanh & Hợp đồng", SLALevel = "SLA-1H", TicketDeadline = "2026-06-05 17:00", TicketWarning = "Quá hạn SLA 3h" },
                new SupportTicket { Id = "tk-05", TicketCode = "ET-2026-0416", TicketName = "Kích hoạt gói thuê bao VelocaPortal cho Long An", TicketDetail = "Yêu cầu mở 15 tài khoản nhân viên kinh doanh và tổng đài.", CustomerName = "Võ Hoài Nam", CustomerPhoneNo = "02723823344", CustomerEmail = "longan@veloca.vn", TicketType = "License Portal", TicketPriority = "Normal", TicketStatus = "Processing", AgentName = "Quốc Khánh", DepartmentName = "Vận hành Hệ thống", SLALevel = "SLA-4H", TicketDeadline = "2026-06-07 10:00", TicketWarning = "Trong hạn" }
            );
        }

        if (!await db.EmailBatches.AnyAsync(ct))
        {
            db.EmailBatches.AddRange(
                new EmailBatch { Id = "eml-01", BatchCode = "EML-2026-050", Subject = "[Veloca Care] Thông báo chiến dịch kiểm tra phần mềm ECU miễn phí", RecipientCount = 310, SentCount = 308, OpenRate = 68.4m, SenderName = "VelocaPortal AutoMailer", Status = "Sent", SentAtUtc = "2026-05-16 08:30", BodySummary = "Gửi kèm danh sách đại lý 3S tiếp nhận đặt lịch trực tuyến." },
                new EmailBatch { Id = "eml-02", BatchCode = "EML-2026-051", Subject = "Ưu đãi tái tục Bảo hiểm Vật chất xe Tháng 06/2026 (-15%)", RecipientCount = 420, SentCount = 415, OpenRate = 54.2m, SenderName = "Trung tâm CSKH Toàn quốc", Status = "Sent", SentAtUtc = "2026-06-01 09:00", BodySummary = "Tích hợp liên kết gia hạn nhanh với PVI & Bảo Việt." },
                new EmailBatch { Id = "eml-03", BatchCode = "EML-2026-052", Subject = "Thông báo cập nhật Bảng giá xe & phụ tùng Q2/2026 cho Đại lý", RecipientCount = 60, SentCount = 60, OpenRate = 95.0m, SenderName = "Kế toán Tổng công ty", Status = "Sent", SentAtUtc = "2026-06-05 07:45", BodySummary = "Kèm file phụ lục chiết khấu MapDealerDiscount mới nhất." }
            );
        }

        if (!await db.VelocaUsers.AnyAsync(ct))
        {
            db.VelocaUsers.AddRange(
                new VelocaUser { Id = "usr-admin", Email = "admin@veloca.vn", FullName = "Quản trị Hệ thống Veloca", Phone = "0901000001", Role = "Admin", PasswordHash = HashPassword("Veloca@2026"), DealerCode = "DL-HN01", ConsentProfileAndLogin = true, ConsentPreferencesAndAiHistory = true, PolicyVersion = "2026.1" },
                new VelocaUser { Id = "usr-sales", Email = "sales@veloca.vn", FullName = "Trần Minh Quân (TVBH)", Phone = "0901000002", Role = "Sales", PasswordHash = HashPassword("Veloca@2026"), DealerCode = "DL-HN01", ConsentProfileAndLogin = true, ConsentPreferencesAndAiHistory = true, PolicyVersion = "2026.1" },
                new VelocaUser { Id = "usr-acct", Email = "ketoan@veloca.vn", FullName = "Phạm Thu Hà (Kế toán)", Phone = "0901000003", Role = "Accountant", PasswordHash = HashPassword("Veloca@2026"), DealerCode = "DL-HCM01", ConsentProfileAndLogin = true, ConsentPreferencesAndAiHistory = false, PolicyVersion = "2026.1" }
            );
        }

        const string GlobalAdminVelocaHash = "65716898274F4A6FB463A893DCC1FDB3130B69248A1F592B484385513435F586";
        var globalAdmins = new (string Id, string Email, string FullName, string Phone)[]
        {
            ("usr-admin-kientlt59", "kientlt59@mmail.com", "Kien Admin", "0901000011"),
            ("usr-admin-kientlt59-gmail", "kientlt59@gmail.com", "Kien Admin", "0901000014"),
            ("usr-admin-tltkien1705", "tltkien1705@gmail.com", "Kien TLT Admin", "0901000012"),
            ("usr-admin-vun75584", "vun75584@gmail.com", "Vu Admin", "0901000013")
        };
        foreach (var (id, email, fullName, phone) in globalAdmins)
        {
            var existingUser = await db.VelocaUsers.FirstOrDefaultAsync(u => u.Email.ToLower() == email, ct);
            if (existingUser is null)
            {
                db.VelocaUsers.Add(new VelocaUser
                {
                    Id = id,
                    Email = email,
                    FullName = fullName,
                    Phone = phone,
                    Role = "Admin",
                    PasswordHash = GlobalAdminVelocaHash,
                    DealerCode = "DL-HN01",
                    ConsentProfileAndLogin = true,
                    ConsentPreferencesAndAiHistory = true,
                    PolicyVersion = "2026.1"
                });
            }
            else
            {
                existingUser.FullName = string.IsNullOrWhiteSpace(existingUser.FullName) ? fullName : existingUser.FullName;
                existingUser.Role = "Admin";
                existingUser.PasswordHash = GlobalAdminVelocaHash;
                existingUser.ConsentProfileAndLogin = true;
            }
        }

        await db.SaveChangesAsync(ct);
    }
}
