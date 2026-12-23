using System.Security.Claims;

namespace MiniVeloca.Services;

/// <summary>Quyền của các thao tác cấp hệ thống (cấp đơn vị, thuê bao). Mỗi đơn vị một bản ghi, nên người bán hàng hay khóa API của một đơn vị không được tạo cho đơn vị khác.</summary>
public static class VelocaAccess
{
    private static readonly HashSet<string> Floor = new(["Sales", "ServiceAdvisor", "CSKH", "ApiClient", "Viewer", "User", "Guest"], StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> Office = new(["Accountant", "DealerManager"], StringComparer.OrdinalIgnoreCase);

    private static List<string> Roles(ClaimsPrincipal user) => user.FindAll("role").Concat(user.FindAll(ClaimTypes.Role)).Select(c => c.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    public static bool IsApiClient(ClaimsPrincipal user) => user.IsInRole("ApiClient");
    /// <summary>Tài khoản tự đăng ký chưa được quản trị gán đại lý: chỉ xem được hồ sơ và đồng thuận của mình.</summary>
    public static bool IsWaitingForDealer(ClaimsPrincipal user) => user.FindFirstValue("iss") == VelocaTokenService.LocalIssuer && string.IsNullOrWhiteSpace(user.FindFirstValue("dealer_code"));
    /// <summary>Duyệt và sửa thuê bao: quản lý, kế toán, quản trị.</summary>
    public static bool CanManageSubscriptions(ClaimsPrincipal user) => Roles(user).Any(r => !Floor.Contains(r));
    /// <summary>Cấp hoặc xóa đơn vị: chỉ quản trị.</summary>
    public static bool CanManageNetworks(ClaimsPrincipal user) => Roles(user).Any(r => !Floor.Contains(r) && !Office.Contains(r));
}
