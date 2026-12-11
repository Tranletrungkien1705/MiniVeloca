# MiniVeloca — Nền tảng Quản trị Đại lý, Bảo hành, Hợp đồng & CRM Ô tô

MiniVeloca hợp nhất ba hệ thống nghiệp vụ ô tô trên kiến trúc hiện đại **.NET 10 + React 19.3.1 (Vite 8.4.1)**:

1. **VinaCore Veloca Core**: Bản tin kỹ thuật & chiến dịch VIN (`Btl_Bulletin`, `Btl_Bulletin_VIN`, `Btl_BulletinPart`), Bảo hiểm & tái tục (`Car_CarInsurance`), Bảo hành (`Car_GuaranteeDtl`), Chiết khấu đại lý (`MapDealerDiscount`), Job đồng bộ giá (`JobCapNhatGiaHangHoa`), và Khởi tạo mạng lưới đại lý (`ToolGenNetWork`).
2. **Veloca.iDealer Operations**: Hợp đồng mua bán (`SSE_Contract`), Hóa đơn bán hàng (`SSE_Invoice`), Biên bản Bàn giao xe (`Frm_MinutesHandoverCar` + PDF), Cam kết Mượn xe (`Frm_CommitmentBorrowCar` + PDF), Biên bản Hủy hợp đồng (`Frm_CancellationContract` + PDF), và Nhập kho QR / Lot / Serial (`InvF_InventoryIn`).
3. **VelocaPortal CRM & Licensing**: Gói bản quyền & Thuê bao (`Inos_Package`, `Inos_LicOrder`, `Inos_LicSubscriptions`), Chiến dịch đa kênh (`Cpn_Campaign`), Nhật ký tổng đài (`Call_Call`), eTicket SLA (`ET_Ticket`), và Email Batch (`Email_BatchSendEmail`).

## Công nghệ & Chuẩn VinaCore
- **Backend**: `.NET 10` (`net10.0`), EF Core PostgreSQL (`miniveloca` schema) + SQLite fallback, ADO.NET `DbCommand` idempotent DDL migration, `PdfSharpCore 1.3.65` (font Unicode `DejaVu Sans` / `Arial`), `ClosedXML 0.104.2`.
- **Frontend**: `React 19.3.1` + `Vite 8.4.1` Pure SPA (`wwwroot/index.html`), tích hợp `@vinacore/ui-kit` Responsive (`1440×900` & `390×844`).
- **Bảo mật & Tuân thủ**: MiniSSO OIDC RS256 + Local JWT, Đồng thuận dữ liệu cá nhân 2 mức theo **Nghị định 13/2023/NĐ-CP** (`VinaCoreUserConsents`), và Trợ lý **VelocaCopilot** (Gemini / OpenAI / Vietnamese fallback) phân quyền RBAC + Thẻ Xác nhận trước khi ghi DB.
