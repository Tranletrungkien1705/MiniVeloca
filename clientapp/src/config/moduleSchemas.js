import { fmtNum, fmtPercent, fmtVnd } from '../api.js';

export const SIDEBAR_GROUPS = [
  {
    group: 'Khách hàng & Chăm sóc',
    items: [
      { key: 'dashboard', label: 'Tổng quan', icon: '📊' },
      { key: 'bulletins', label: 'Bản tin kỹ thuật', icon: '🛠️' },
      { key: 'customers', label: 'Khách hàng Portal', icon: '👥' },
      { key: 'campaigns', label: 'Chiến dịch Đa kênh', icon: '📣' },
      { key: 'calls', label: 'Nhật ký Tổng đài', icon: '📞' },
      { key: 'emails', label: 'Email hàng loạt', icon: '✉️' }
    ]
  },
  {
    group: 'Hợp đồng, Giá & Kho xe',
    items: [
      { key: 'contracts', label: 'Hợp đồng Mua bán', icon: '📑' },
      { key: 'prices', label: 'Bảng giá', icon: '💰' },
      { key: 'discounts', label: 'Chiết khấu Đại lý', icon: '🏷️' },
      { key: 'borrows', label: 'Cam kết Mượn Xe', icon: '🔑' },
      { key: 'cancellations', label: 'Biên bản Hủy HĐ', icon: '↩️' },
      { key: 'inventory', label: 'Kho xe & mã QR', icon: '📦' }
    ]
  },
  {
    group: 'Bàn giao, Bảo hành & Bảo hiểm',
    items: [
      { key: 'handovers', label: 'Biên bản Bàn giao Xe', icon: '🚗' },
      { key: 'guarantees', label: 'Bảo hành Xe', icon: '🔧' },
      { key: 'tickets', label: 'Phiếu hỗ trợ', icon: '🎫' },
      { key: 'invoices', label: 'Hóa đơn Bán xe', icon: '🧾' },
      { key: 'insurances', label: 'Bảo hiểm & Tái tục', icon: '🛡️' },
      { key: 'subscriptions', label: 'Thuê bao & hạn mức', icon: '📜' },
      { key: 'packages', label: 'Gói dịch vụ', icon: '💎' },
      { key: 'price-sync', label: 'Cập nhật giá tự động', icon: '⚡' }
    ]
  },
  {
    group: 'Danh mục & Tài khoản',
    items: [
      { key: 'dealers', label: 'Đại lý', icon: '🏢' },
      { key: 'models', label: 'Dòng xe & Thông số', icon: '🚙' },
      { key: 'catalogs', label: 'Ngân hàng / Vùng / KTV', icon: '🗂️' },
      { key: 'columns', label: 'Cấu hình Cột động', icon: '⚙️' },
      { key: 'networks', label: 'Cấp tài khoản đơn vị', icon: '🌐' },
      { key: 'auth-consent', label: 'Tài khoản & Đồng ý dữ liệu', icon: '🔐' }
    ]
  }
];

export const VELOCA_STAGES = [
  {
    id: 'b1',
    stepNo: 1,
    phase: 'input',
    title: 'Cấu hình Bản tin & Danh mục Skycic',
    subtitle: 'Bản tin kỹ thuật VIN, chiết khấu đại lý, model xe & cấp tenant ToolGen',
    role: 'Vận hành',
    defaultKey: 'bulletins',
    passLabel: 'Tiếp nhận Khách hàng CRM',
    passRoute: 'customers',
    failLabel: 'Xử lý Phiếu hỗ trợ / Lỗi VIN',
    failRoute: 'tickets',
    subTabs: [
      { key: 'bulletins', label: 'Bản tin VIN' },
      { key: 'discounts', label: 'Chiết khấu Đại lý' },
      { key: 'dealers', label: 'Đại lý 3S' },
      { key: 'models', label: 'Dòng xe' },
      { key: 'catalogs', label: 'Ngân hàng / KTV' },
      { key: 'networks', label: 'Tenant ToolGen' }
    ]
  },
  {
    id: 'b2',
    stepNo: 2,
    phase: 'input',
    title: 'CRM Lead & Khách hàng Portal',
    subtitle: 'Quản trị khách hàng Mst_Customer, chiến dịch call, tổng đài & email batch',
    role: 'Sales',
    defaultKey: 'customers',
    subTabs: [
      { key: 'customers', label: 'Khách hàng Portal' },
      { key: 'campaigns', label: 'Chiến dịch Đa kênh' },
      { key: 'calls', label: 'Nhật ký Tổng đài' },
      { key: 'emails', label: 'Email hàng loạt' }
    ]
  },
  {
    id: 'b3',
    stepNo: 3,
    phase: 'process',
    title: 'Lập Hợp đồng iDealer & Tính Giá',
    subtitle: 'Khởi tạo HĐMB SSE_Contract, áp bảng giá đại lý & xuất hóa đơn bán xe',
    role: 'Sales',
    defaultKey: 'contracts',
    passLabel: 'Thu Cọc & Duyệt Mượn xe',
    passRoute: 'borrows',
    failLabel: 'Biên bản Hủy HĐ',
    failRoute: 'cancellations',
    subTabs: [
      { key: 'contracts', label: 'Hợp đồng Mua bán' },
      { key: 'prices', label: 'Bảng giá PrdPrice' },
      { key: 'invoices', label: 'Hóa đơn Bán xe' }
    ]
  },
  {
    id: 'b4',
    stepNo: 4,
    phase: 'approve',
    title: 'Thu Cọc & Duyệt Mượn xe',
    subtitle: 'Quản lý cam kết mượn xe chờ giải ngân ngân hàng, cọc & biên bản hủy HĐ',
    role: 'Kế toán',
    defaultKey: 'borrows',
    passLabel: 'Điều phối Kho QR/VIN',
    passRoute: 'inventory',
    failLabel: 'Biên bản Hủy HĐ',
    failRoute: 'cancellations',
    subTabs: [
      { key: 'borrows', label: 'Cam kết Mượn Xe' },
      { key: 'cancellations', label: 'Biên bản Hủy HĐ' },
      { key: 'contracts', label: 'Đối soát Cọc HĐMB' }
    ]
  },
  {
    id: 'b5',
    stepNo: 5,
    phase: 'process',
    title: 'Điều phối Kho QR/Lot/Serial',
    subtitle: 'Nhập kho QR xác thực, số Lô, số Serial/VIN, KCS & cấu hình cột động',
    role: 'Kho vận',
    defaultKey: 'inventory',
    passLabel: 'Bàn giao xe (BBBG)',
    passRoute: 'handovers',
    failLabel: 'Kiểm tra Bản tin Kỹ thuật VIN',
    failRoute: 'bulletins',
    subTabs: [
      { key: 'inventory', label: 'Kho xe & mã QR' },
      { key: 'columns', label: 'Cấu hình Cột động' },
      { key: 'models', label: 'Thông số Dòng xe' }
    ]
  },
  {
    id: 'b6',
    stepNo: 6,
    phase: 'process',
    title: 'Bàn giao xe (BBBG) & Bảo hành',
    subtitle: 'Kiểm tra PDI, in PDF Biên bản Bàn giao, tiếp nhận Bảo hành & eTicket SLA',
    role: 'Dịch vụ',
    defaultKey: 'handovers',
    passLabel: 'Tái tục Bảo hiểm & License',
    passRoute: 'insurances',
    failLabel: 'Bảo hành Xe & eTicket',
    failRoute: 'guarantees',
    subTabs: [
      { key: 'handovers', label: 'Biên bản Bàn giao (PDF)' },
      { key: 'guarantees', label: 'Bảo hành Xe' },
      { key: 'tickets', label: 'Phiếu hỗ trợ' }
    ]
  },
  {
    id: 'b7',
    stepNo: 7,
    phase: 'finance',
    title: 'Tái tục Bảo hiểm & Cấp phép License',
    subtitle: 'Gia hạn bảo hiểm +1 năm, duyệt kích hoạt thuê bao đại lý & gói Inos',
    role: 'Tài chính',
    defaultKey: 'insurances',
    subTabs: [
      { key: 'insurances', label: 'Bảo hiểm & Tái tục' },
      { key: 'subscriptions', label: 'Thuê bao & hạn mức' },
      { key: 'packages', label: 'Gói dịch vụ' }
    ]
  },
  {
    id: 'b8',
    stepNo: 8,
    phase: 'done',
    title: 'Điều hành BI 360° & Job Giá',
    subtitle: 'Chạy JobCapNhatGiaHangHoa đồng bộ toàn hệ thống & điều hành BI 360°',
    role: 'Quản lý',
    defaultKey: 'price-sync',
    subTabs: [
      { key: 'price-sync', label: 'Cập nhật giá tự động' },
      { key: 'prices', label: 'Bảng giá sau Sync' },
      { key: 'discounts', label: 'Chiết khấu áp dụng' }
    ]
  }
];

const statusColor = (val) => {
  const s = String(val || '').toLowerCase();
  if (['published', 'active', 'signed', 'delivered', 'completed', 'approved', 'paid', 'closed', 'answered', 'sent', 'already', '1'].includes(s)) {
    return 'mv-badge mv-badge-green';
  }
  if (['pending', 'processing', 'inprogress', 'draft', 'notyet', 'running', 'issued', 'returned'].includes(s)) {
    return 'mv-badge mv-badge-amber';
  }
  if (['overdue', 'cancelled', 'missed', 'no', 'urgent', '0', 'expired'].includes(s)) {
    return 'mv-badge mv-badge-red';
  }
  return 'mv-badge mv-badge-blue';
};

const STATUS_VI = { already: 'Đã làm', notyet: 'Chưa làm', no: 'Không', active: 'Đang hoạt động', approved: 'Đã duyệt', cancelled: 'Đã hủy', closed: 'Đã đóng', completed: 'Hoàn tất', delivered: 'Đã giao', draft: 'Nháp', finished: 'Đã xong', inprogress: 'Đang làm', issued: 'Đã cấp', new: 'Mới', overdue: 'Quá hạn', paid: 'Đã thu', pending: 'Chờ duyệt', processing: 'Đang xử lý', published: 'Đã phát hành', returned: 'Đã trả', running: 'Đang chạy', sent: 'Đã gửi', signed: 'Đã ký', expired: 'Hết hạn', answered: 'Đã trả lời' };

export const STATUS_BADGE = (val, label) => ({ className: statusColor(val), text: label ?? STATUS_VI[String(val ?? '').toLowerCase()] ?? val ?? '—' });

export const MODULE_SCHEMAS = {
  bulletins: {
    stageId: 'b1',
    title: 'Quản lý Bản tin Kỹ thuật & Chiến dịch VIN',
    subtitle: 'VinaCore Veloca Core • Btl_Bulletin, Btl_Bulletin_VIN, Btl_BulletinPart',
    endpoint: '/api/skycic/bulletins',
    exportModule: 'bulletins',
    filterField: 'status',
    filterLabel: 'Trạng thái',
    filterOptions: [
      { value: 'Published', label: 'Published (Đang phát hành)' },
      { value: 'Draft', label: 'Draft (Nháp)' },
      { value: 'Closed', label: 'Closed (Đã đóng)' }
    ],
    canCreate: true,
    canEdit: true,
    canDelete: true,
    columns: [
      { key: 'bulletinNo', header: 'Số bản tin', nowrap: true },
      { key: 'bulletinNoUser', header: 'Mã TBKT', nowrap: true },
      { key: 'title', header: 'Tiêu đề chiến dịch' },
      { key: 'bulletinType', header: 'Phân loại', badge: true },
      { key: 'dateExpired', header: 'Hết hạn', nowrap: true },
      { key: 'vinCount', header: 'Số VIN', numeric: true },
      { key: 'partCount', header: 'Phụ tùng', numeric: true },
      { key: 'status', header: 'Trạng thái', badge: true },
      { key: 'fileNameAttachment', header: 'Tài liệu đính kèm' }
    ],
    fields: [
      { name: 'bulletinNoUser', label: 'Mã bản tin hiển thị', placeholder: 'TBKT-ECU-2607', required: true },
      { name: 'bulletinType', label: 'Loại bản tin', type: 'select', options: ['Service', 'Recall', 'Campaign'], defaultValue: 'Service' },
      { name: 'title', label: 'Tiêu đề bản tin kỹ thuật', full: true, required: true },
      { name: 'dateExpired', label: 'Ngày hết hạn', type: 'date', defaultValue: '2026-12-31' },
      { name: 'status', label: 'Trạng thái', type: 'select', options: ['Draft', 'Published', 'Closed'], defaultValue: 'Published' },
      { name: 'fileNameAttachment', label: 'Tên tệp đính kèm', placeholder: 'HuongDan-KyThuat.pdf' },
      { name: 'remark', label: 'Ghi chú áp dụng', full: true }
    ]
  },

  insurances: {
    stageId: 'b7',
    title: 'Theo dõi Bảo hiểm Xe & Tái tục',
    subtitle: 'VinaCore Veloca Core • Đồng bộ hợp đồng PVI, Bảo Việt, PTI, BIC, MIC',
    endpoint: '/api/skycic/insurances',
    exportModule: 'insurances',
    filterField: 'renewalStatus',
    filterLabel: 'Tình trạng tái tục',
    filterOptions: [
      { value: '0', label: 'Chờ tái tục' },
      { value: '1', label: 'Đã tái tục' }
    ],
    amountField: 'premiumAmount',
    amountLabel: 'Tổng phí bảo hiểm',
    canCreate: true,
    canEdit: true,
    canDelete: true,
    rowActions: [
      { label: 'Tái tục +1 năm', actionUrl: (r) => `/api/skycic/insurances/${r.id}/renew`, method: 'POST', variant: 'primary' }
    ],
    columns: [
      { key: 'insContractNo', header: 'Số HĐ BH', nowrap: true },
      { key: 'plateNo', header: 'Biển số', nowrap: true },
      { key: 'vin', header: 'Số khung VIN', nowrap: true },
      { key: 'customerName', header: 'Khách hàng' },
      { key: 'insName', header: 'Hãng bảo hiểm' },
      { key: 'insEndDate', header: 'Ngày hết hạn', nowrap: true },
      { key: 'premiumAmount', header: 'Phí bảo hiểm', numeric: true, format: fmtVnd },
      { key: 'contactStatus', header: 'Liên hệ', badge: true },
      { key: 'renewalStatus', header: 'Tái tục', badge: (v) => (v === '1' ? 'Đã tái tục' : 'Chờ tái tục') }
    ],
    fields: [
      { name: 'plateNo', label: 'Biển số xe', placeholder: '30K-512.88', required: true },
      { name: 'vin', label: 'Số khung VIN', placeholder: 'RLUCN81BDPN001842', required: true },
      { name: 'customerName', label: 'Tên khách hàng', required: true },
      { name: 'customerPhone', label: 'Số điện thoại' },
      { name: 'insName', label: 'Hãng bảo hiểm', defaultValue: 'Bảo hiểm PVI Miền Bắc' },
      { name: 'insCode', label: 'Mã hãng BH', defaultValue: 'PVI' },
      { name: 'insStartDate', label: 'Ngày bắt đầu', type: 'date', defaultValue: '2026-06-01' },
      { name: 'insEndDate', label: 'Ngày kết thúc', type: 'date', defaultValue: '2027-06-01' },
      { name: 'premiumAmount', label: 'Phí bảo hiểm (VNĐ)', type: 'number', defaultValue: 12500000 },
      { name: 'contactStatus', label: 'Trạng thái liên hệ', type: 'select', options: ['NOTYET', 'ALREADY', 'NO'], defaultValue: 'NOTYET' },
      { name: 'renewalStatus', label: 'Tái tục (0/1)', type: 'select', options: ['0', '1'], defaultValue: '0' },
      { name: 'remark', label: 'Ghi chú', full: true }
    ]
  },

  guarantees: {
    stageId: 'b6',
    title: 'Hồ sơ Bảo hành Xe',
    subtitle: 'VinaCore Veloca Core • Tiếp nhận, thẩm định và quyết toán bảo hành đại lý',
    endpoint: '/api/skycic/guarantees',
    exportModule: 'guarantees',
    filterField: 'claimStatus',
    filterLabel: 'Trạng thái duyệt',
    filterOptions: [
      { value: 'Pending', label: 'Pending (Chờ duyệt)' },
      { value: 'Approved', label: 'Approved (Đã duyệt)' },
      { value: 'Completed', label: 'Completed (Hoàn tất)' }
    ],
    amountField: 'claimAmount',
    amountLabel: 'Tổng chi phí bảo hành',
    canCreate: true,
    canEdit: true,
    canDelete: true,
    columns: [
      { key: 'carGrtNo', header: 'Số phiếu BH', nowrap: true },
      { key: 'plateNo', header: 'Biển số', nowrap: true },
      { key: 'vin', header: 'Số VIN', nowrap: true },
      { key: 'productGrpCode', header: 'Dòng xe', nowrap: true },
      { key: 'dealerCode', header: 'Đại lý', nowrap: true },
      { key: 'issueDesc', header: 'Mô tả hư hỏng' },
      { key: 'claimAmount', header: 'Chi phí đề xuất', numeric: true, format: fmtVnd },
      { key: 'claimStatus', header: 'Trạng thái', badge: true }
    ],
    fields: [
      { name: 'plateNo', label: 'Biển số xe', required: true },
      { name: 'vin', label: 'Số khung VIN', required: true },
      { name: 'productGrpCode', label: 'Mã Model', defaultValue: 'VLC-TCS' },
      { name: 'dealerCode', label: 'Mã Đại lý', defaultValue: 'DL-HN01' },
      { name: 'claimAmount', label: 'Chi phí dự kiến (VNĐ)', type: 'number', defaultValue: 3500000 },
      { name: 'claimStatus', label: 'Trạng thái duyệt', type: 'select', options: ['Pending', 'Approved', 'Completed'], defaultValue: 'Pending' },
      { name: 'issueDesc', label: 'Mô tả triệu chứng kỹ thuật', full: true, required: true }
    ]
  },

  discounts: {
    stageId: 'b1',
    title: 'Chính sách Chiết khấu Đại lý',
    subtitle: 'VinaCore Veloca Core • Cấu hình tỷ lệ & mức thưởng theo đại lý và model xe',
    endpoint: '/api/skycic/discounts',
    exportModule: 'discounts',
    filterField: 'discountType',
    filterLabel: 'Kiểu chiết khấu',
    filterOptions: [
      { value: 'Percent', label: 'Theo tỷ lệ (%)' },
      { value: 'Fixed', label: 'Cố định (VNĐ)' }
    ],
    canCreate: true,
    canEdit: true,
    canDelete: true,
    columns: [
      { key: 'discountCode', header: 'Mã chính sách', nowrap: true },
      { key: 'dealerCode', header: 'Mã ĐL', nowrap: true },
      { key: 'dealerName', header: 'Tên đại lý' },
      { key: 'modelCode', header: 'Model áp dụng', nowrap: true },
      { key: 'discountType', header: 'Kiểu CK', badge: true },
      { key: 'discountRate', header: 'Tỷ lệ (%)', numeric: true, format: fmtPercent },
      { key: 'discountAmount', header: 'Mức tiền (đ)', numeric: true, format: fmtVnd },
      { key: 'effDateStart', header: 'Hiệu lực từ', nowrap: true },
      { key: 'effDateEnd', header: 'Đến ngày', nowrap: true },
      { key: 'flagActive', header: 'Hiệu lực', badge: (v) => (v === '1' ? 'Đang chạy' : 'Tạm dừng') }
    ],
    fields: [
      { name: 'dealerCode', label: 'Mã đại lý', defaultValue: 'DL-HN01', required: true },
      { name: 'dealerName', label: 'Tên đại lý', defaultValue: 'Veloca Thăng Long 3S', required: true },
      { name: 'modelCode', label: 'Mã dòng xe', defaultValue: 'VLC-TCS' },
      { name: 'discountType', label: 'Hình thức', type: 'select', options: ['Percent', 'Fixed'], defaultValue: 'Percent' },
      { name: 'discountRate', label: 'Tỷ lệ (%)', type: 'number', defaultValue: 3.0 },
      { name: 'discountAmount', label: 'Số tiền cố định (VNĐ)', type: 'number', defaultValue: 0 },
      { name: 'effDateStart', label: 'Từ ngày', type: 'date', defaultValue: '2026-06-01' },
      { name: 'effDateEnd', label: 'Đến ngày', type: 'date', defaultValue: '2026-09-30' },
      { name: 'remark', label: 'Diễn giải', full: true }
    ]
  },

  'price-sync': {
    stageId: 'b8',
    title: 'Job Cập nhật Giá Hàng hóa',
    subtitle: 'VinaCore Veloca Core • Tính toán lại giá giao đại lý từ Mst_PrdPrice & MapDealerDiscount',
    endpoint: '/api/skycic/price-sync/logs',
    exportModule: 'price-sync',
    filterField: 'status',
    filterLabel: 'Trạng thái Job',
    filterOptions: [
      { value: 'Completed', label: 'Completed' },
      { value: 'Failed', label: 'Failed' }
    ],
    canCreate: false,
    canEdit: false,
    canDelete: false,
    toolbarButtons: [
      { label: '⚡ Chạy Job Cập nhật Giá Ngay', actionUrl: '/api/skycic/price-sync/run', method: 'POST', variant: 'primary' }
    ],
    columns: [
      { key: 'jobCode', header: 'Mã Job', nowrap: true },
      { key: 'triggeredBy', header: 'Người kích hoạt' },
      { key: 'skusProcessed', header: 'SKU xử lý', numeric: true, format: fmtNum },
      { key: 'pricesUpdated', header: 'Giá cập nhật', numeric: true, format: fmtNum },
      { key: 'durationMs', header: 'Thời gian (ms)', numeric: true },
      { key: 'status', header: 'Trạng thái', badge: true },
      { key: 'summary', header: 'Chi tiết kết quả' },
      { key: 'executedAtUtc', header: 'Thời điểm UTC', nowrap: true }
    ]
  },

  networks: {
    stageId: 'b1',
    title: 'Khởi tạo Mạng lưới Tenant',
    subtitle: 'VinaCore Veloca Core • Provisioning OrgID, DbShard và thuê bao mặc định cho đại lý mới',
    endpoint: '/api/skycic/networks',
    exportModule: 'networks',
    filterField: 'status',
    filterLabel: 'Trạng thái Tenant',
    filterOptions: [
      { value: 'Active', label: 'Active' },
      { value: 'Provisioned', label: 'Provisioned' },
      { value: 'Suspended', label: 'Suspended' }
    ],
    canCreate: true,
    canEdit: true,
    canDelete: true,
    createLabel: '+ Cấp Tenant mới',
    columns: [
      { key: 'networkId', header: 'Network ID', nowrap: true },
      { key: 'orgId', header: 'Org ID', nowrap: true },
      { key: 'networkName', header: 'Tên mạng lưới / Đại lý' },
      { key: 'taxCode', header: 'MST', nowrap: true },
      { key: 'provinceCode', header: 'Tỉnh/TP', nowrap: true },
      { key: 'packageCode', header: 'Gói dịch vụ', nowrap: true },
      { key: 'dbShard', header: 'Cluster DB', nowrap: true },
      { key: 'adminEmail', header: 'Email Quản trị' },
      { key: 'status', header: 'Trạng thái', badge: true }
    ],
    fields: [
      { name: 'networkName', label: 'Tên Hệ thống / Đại lý', required: true, full: true },
      { name: 'taxCode', label: 'Mã số thuế', required: true },
      { name: 'provinceCode', label: 'Mã tỉnh/TP', defaultValue: 'HN' },
      { name: 'packageCode', label: 'Gói License mặc định', type: 'select', options: ['PKG-DLR-STD', 'PKG-DLR-PRO', 'PKG-CRM-OMNI', 'PKG-ENT-365'], defaultValue: 'PKG-DLR-PRO' },
      { name: 'adminEmail', label: 'Email Admin', type: 'email', required: true },
      { name: 'status', label: 'Trạng thái', type: 'select', options: ['Active', 'Provisioned', 'Suspended'], defaultValue: 'Active' }
    ]
  },

  contracts: {
    stageId: 'b3',
    title: 'Hợp đồng Mua bán Xe Đại lý',
    subtitle: 'Veloca.iDealer • Theo dõi cọc, giá trị sau VAT, khuyến mại và trạng thái giao xe',
    endpoint: '/api/idealer/contracts',
    exportModule: 'contracts',
    filterField: 'status',
    filterLabel: 'Trạng thái HĐ',
    filterOptions: [
      { value: 'Draft', label: 'Draft (Nháp)' },
      { value: 'Signed', label: 'Signed (Đã ký)' },
      { value: 'Delivered', label: 'Delivered (Đã giao xe)' },
      { value: 'Cancelled', label: 'Cancelled (Đã hủy)' }
    ],
    amountField: 'totalAfterVat',
    amountLabel: 'Tổng giá trị HĐ',
    canCreate: true,
    canEdit: true,
    canDelete: true,
    columns: [
      { key: 'contractNo', header: 'Số HĐ', nowrap: true },
      { key: 'contractDate', header: 'Ngày ký', nowrap: true },
      { key: 'dealerCode', header: 'Đại lý', nowrap: true },
      { key: 'customerName', header: 'Khách hàng' },
      { key: 'modelName', header: 'Dòng xe' },
      { key: 'colorExtNameVN', header: 'Màu ngoại thất' },
      { key: 'vin', header: 'Số VIN', nowrap: true },
      { key: 'depositAmount', header: 'Tiền cọc', numeric: true, format: fmtVnd },
      { key: 'totalAfterVat', header: 'Tổng sau VAT', numeric: true, format: fmtVnd },
      { key: 'salesPerson', header: 'NVBH' },
      { key: 'status', header: 'Trạng thái', badge: true }
    ],
    fields: [
      { name: 'customerName', label: 'Tên khách hàng', required: true },
      { name: 'customerPhone', label: 'Số điện thoại', required: true },
      { name: 'dealerCode', label: 'Mã Đại lý', defaultValue: 'DL-HN01' },
      { name: 'contractType', label: 'Hình thức mua', type: 'select', options: ['Cá nhân', 'Doanh nghiệp', 'Trả góp'], defaultValue: 'Cá nhân' },
      { name: 'modelName', label: 'Dòng xe', defaultValue: 'Veloca Tucson 2.0 Dầu Đặc Biệt', required: true },
      { name: 'colorExtNameVN', label: 'Màu xe', defaultValue: 'Trắng Ngọc Trai' },
      { name: 'vin', label: 'Số khung VIN' },
      { name: 'depositAmount', label: 'Tiền đặt cọc (VNĐ)', type: 'number', defaultValue: 100000000 },
      { name: 'totalAfterVat', label: 'Tổng giá trị sau VAT (VNĐ)', type: 'number', defaultValue: 959000000 },
      { name: 'salesPerson', label: 'Nhân viên bán hàng', defaultValue: 'Trần Minh Quân' },
      { name: 'status', label: 'Trạng thái', type: 'select', options: ['Draft', 'Signed', 'Delivered', 'Cancelled'], defaultValue: 'Signed' }
    ]
  },

  invoices: {
    stageId: 'b3',
    title: 'Hóa đơn Bán hàng iDealer',
    subtitle: 'Veloca.iDealer • Đối soát tiền hàng, thuế GTGT và trạng thái thanh toán hóa đơn',
    endpoint: '/api/idealer/invoices',
    exportModule: 'invoices',
    filterField: 'status',
    filterLabel: 'Trạng thái HĐ',
    filterOptions: [
      { value: 'Issued', label: 'Issued (Đã xuất)' },
      { value: 'Paid', label: 'Paid (Đã thu tiền)' },
      { value: 'Cancelled', label: 'Cancelled (Hủy)' }
    ],
    amountField: 'totalAmount',
    amountLabel: 'Tổng doanh thu HĐ',
    canCreate: true,
    canEdit: true,
    canDelete: true,
    columns: [
      { key: 'invoiceNo', header: 'Số chứng từ', nowrap: true },
      { key: 'serialNo', header: 'Ký hiệu', nowrap: true },
      { key: 'invoiceDate', header: 'Ngày HĐ', nowrap: true },
      { key: 'contractNo', header: 'Số HĐMB', nowrap: true },
      { key: 'taxCode', header: 'MST', nowrap: true },
      { key: 'customerName', header: 'Khách hàng' },
      { key: 'subTotal', header: 'Tiền trước thuế', numeric: true, format: fmtVnd },
      { key: 'taxAmount', header: 'Thuế GTGT', numeric: true, format: fmtVnd },
      { key: 'totalAmount', header: 'Tổng thanh toán', numeric: true, format: fmtVnd },
      { key: 'status', header: 'Trạng thái', badge: true }
    ],
    fields: [
      { name: 'customerName', label: 'Tên khách hàng', required: true },
      { name: 'contractNo', label: 'Số hợp đồng liên kết', defaultValue: 'HDMB-HN01-2026-001' },
      { name: 'taxCode', label: 'Mã số thuế', defaultValue: '0100123456' },
      { name: 'serialNo', label: 'Ký hiệu mẫu', defaultValue: '1C26TVL' },
      { name: 'totalAmount', label: 'Tổng thanh toán (VNĐ)', type: 'number', defaultValue: 959000000 },
      { name: 'status', label: 'Trạng thái', type: 'select', options: ['Issued', 'Paid', 'Cancelled'], defaultValue: 'Issued' },
      { name: 'description', label: 'Diễn giải hóa đơn', full: true }
    ]
  },

  handovers: {
    stageId: 'b6',
    title: 'Biên bản Bàn giao Xe',
    subtitle: 'Veloca.iDealer • Kiểm tra PDI 11 hạng mục & In PDF Biên bản bàn giao xe Unicode',
    endpoint: '/api/idealer/handovers',
    exportModule: 'handovers',
    filterField: 'status',
    filterLabel: 'Trạng thái BBBG',
    filterOptions: [
      { value: 'Signed', label: 'Signed (Đã bàn giao)' },
      { value: 'Draft', label: 'Draft (Chờ ký)' }
    ],
    canCreate: true,
    canEdit: true,
    canDelete: true,
    rowActions: [
      { label: 'In PDF Biên bản', pdfUrl: (r) => `/api/idealer/handovers/${r.id}/pdf`, variant: 'pdf' }
    ],
    columns: [
      { key: 'handoverNo', header: 'Số BBBG', nowrap: true },
      { key: 'dlrContractNo', header: 'Số HĐMB', nowrap: true },
      { key: 'dealerName', header: 'Đại lý giao' },
      { key: 'customerName', header: 'Khách hàng nhận' },
      { key: 'modelName', header: 'Dòng xe' },
      { key: 'vin', header: 'Số khung VIN', nowrap: true },
      { key: 'engineNo', header: 'Số máy', nowrap: true },
      { key: 'handoverDate', header: 'Ngày bàn giao', nowrap: true },
      { key: 'status', header: 'Trạng thái', badge: true }
    ],
    fields: [
      { name: 'dlrContractNo', label: 'Số HĐMB', defaultValue: 'HDMB-HN01-2026-001', required: true },
      { name: 'dealerName', label: 'Đại lý bàn giao', defaultValue: 'Veloca Thăng Long 3S' },
      { name: 'customerName', label: 'Khách hàng nhận xe', required: true },
      { name: 'customerPhoneNo', label: 'SĐT khách hàng', required: true },
      { name: 'customerAddress', label: 'Địa chỉ khách hàng', full: true },
      { name: 'modelName', label: 'Loại xe', defaultValue: 'Veloca Tucson 2.0 Dầu Đặc Biệt', required: true },
      { name: 'colorExtNameVN', label: 'Màu xe', defaultValue: 'Trắng Ngọc Trai' },
      { name: 'vin', label: 'Số khung VIN', required: true },
      { name: 'engineNo', label: 'Số máy' },
      { name: 'promotionalGifts', label: 'Quà tặng khuyến mại', full: true, defaultValue: 'Phim cách nhiệt, Thảm sàn 6D' },
      { name: 'otherNotes', label: 'Ghi chú bàn giao', full: true },
      { name: 'status', label: 'Trạng thái', type: 'select', options: ['Draft', 'Signed'], defaultValue: 'Signed' }
    ]
  },

  borrows: {
    stageId: 'b4',
    title: 'Cam kết Mượn Xe',
    subtitle: 'Veloca.iDealer • Quản lý xe mượn đi đăng ký / chờ giải ngân ngân hàng & In PDF',
    endpoint: '/api/idealer/borrows',
    exportModule: 'borrows',
    filterField: 'status',
    filterLabel: 'Trạng thái Mượn xe',
    filterOptions: [
      { value: 'Active', label: 'Active (Đang mượn)' },
      { value: 'Returned', label: 'Returned (Đã trả)' },
      { value: 'Overdue', label: 'Overdue (Quá hạn)' }
    ],
    amountField: 'totalPmtVal',
    amountLabel: 'Tổng đã thanh toán',
    canCreate: true,
    canEdit: true,
    canDelete: true,
    rowActions: [
      { label: 'In PDF Cam kết', pdfUrl: (r) => `/api/idealer/borrows/${r.id}/pdf`, variant: 'pdf' }
    ],
    columns: [
      { key: 'borrowNo', header: 'Số cam kết', nowrap: true },
      { key: 'dlrContractNo', header: 'Số HĐMB', nowrap: true },
      { key: 'customerName', header: 'Khách hàng' },
      { key: 'modelName', header: 'Model xe' },
      { key: 'vin', header: 'VIN', nowrap: true },
      { key: 'brFromDate', header: 'Từ ngày', nowrap: true },
      { key: 'brToDate', header: 'Hạn trả', nowrap: true },
      { key: 'totalPmtVal', header: 'Đã thanh toán', numeric: true, format: fmtVnd },
      { key: 'status', header: 'Trạng thái', badge: true }
    ],
    fields: [
      { name: 'customerName', label: 'Tên khách hàng', required: true },
      { name: 'dlrContractNo', label: 'Số hợp đồng', defaultValue: 'HDMB-DN01-2026-004' },
      { name: 'dealerName', label: 'Đại lý cho mượn', defaultValue: 'Veloca Sông Hàn 3S' },
      { name: 'modelName', label: 'Dòng xe', defaultValue: 'Veloca Accent 1.5 AT Đặc Biệt' },
      { name: 'vin', label: 'Số khung VIN', required: true },
      { name: 'unitPrice', label: 'Giá bán (VNĐ)', type: 'number', defaultValue: 569000000 },
      { name: 'totalPmtVal', label: 'Đã thanh toán (VNĐ)', type: 'number', defaultValue: 170700000 },
      { name: 'brFromDate', label: 'Ngày mượn từ', type: 'date', defaultValue: '2026-06-06' },
      { name: 'brToDate', label: 'Ngày trả dự kiến', type: 'date', defaultValue: '2026-06-13' },
      { name: 'salesAdvisor', label: 'Tư vấn bán hàng', defaultValue: 'Nguyễn Văn Hải' },
      { name: 'brReason', label: 'Lý do mượn xe', full: true, required: true },
      { name: 'status', label: 'Trạng thái', type: 'select', options: ['Active', 'Returned', 'Overdue'], defaultValue: 'Active' }
    ]
  },

  cancellations: {
    stageId: 'b4',
    title: 'Biên bản Hủy Hợp đồng',
    subtitle: 'Veloca.iDealer • Thanh lý hợp đồng, đối soát hoàn tiền cọc ngân hàng & In PDF',
    endpoint: '/api/idealer/cancellations',
    exportModule: 'cancellations',
    filterField: 'status',
    filterLabel: 'Trạng thái BB Hủy',
    filterOptions: [
      { value: 'Approved', label: 'Approved (Đã duyệt)' },
      { value: 'Pending', label: 'Pending (Chờ duyệt)' }
    ],
    amountField: 'depositRefundVal',
    amountLabel: 'Tổng hoàn trả cọc',
    canCreate: true,
    canEdit: true,
    canDelete: true,
    rowActions: [
      { label: 'In PDF BB Hủy', pdfUrl: (r) => `/api/idealer/cancellations/${r.id}/pdf`, variant: 'pdf' }
    ],
    columns: [
      { key: 'cancelCtrNo', header: 'Số BB hủy', nowrap: true },
      { key: 'dlrContractNo', header: 'Số HĐMB', nowrap: true },
      { key: 'customerName', header: 'Khách hàng' },
      { key: 'modelName', header: 'Dòng xe' },
      { key: 'totalPmtVal', header: 'Đã thanh toán', numeric: true, format: fmtVnd },
      { key: 'depositRefundVal', header: 'Hoàn trả cọc', numeric: true, format: fmtVnd },
      { key: 'bankName', header: 'Ngân hàng hoàn' },
      { key: 'cancelDate', header: 'Ngày hủy', nowrap: true },
      { key: 'status', header: 'Trạng thái', badge: true }
    ],
    fields: [
      { name: 'dlrContractNo', label: 'Số hợp đồng hủy', required: true },
      { name: 'customerName', label: 'Chủ thể hợp đồng', required: true },
      { name: 'customerPhoneNo', label: 'SĐT khách hàng' },
      { name: 'dealerName', label: 'Đại lý bên bán', defaultValue: 'Veloca Hải Phòng 3S' },
      { name: 'modelName', label: 'Dòng xe đặt mua', defaultValue: 'Veloca Creta 1.5 Cao Cấp' },
      { name: 'totalPmtVal', label: 'Đã thanh toán (VNĐ)', type: 'number', defaultValue: 60000000 },
      { name: 'depositRefundVal', label: 'Số tiền hoàn lại (VNĐ)', type: 'number', defaultValue: 60000000 },
      { name: 'bankAccountNo', label: 'Số tài khoản nhận hoàn' },
      { name: 'bankName', label: 'Ngân hàng nhận hoàn' },
      { name: 'cancelReason', label: 'Lý do hủy hợp đồng', full: true, required: true },
      { name: 'status', label: 'Trạng thái', type: 'select', options: ['Pending', 'Approved'], defaultValue: 'Approved' }
    ]
  },

  inventory: {
    stageId: 'b5',
    title: 'Nhập kho QR / Lot / Serial',
    subtitle: 'Veloca.iDealer • Truy xuất mã QR xác thực, Box/Thùng, Lô & Serial/VIN nhập kho',
    endpoint: '/api/idealer/inventory',
    exportModule: 'inventory',
    filterField: 'invCodeInActual',
    filterLabel: 'Kho nhập',
    filterOptions: [
      { value: 'KHO-HN01', label: 'KHO-HN01 (Thăng Long)' },
      { value: 'KHO-HCM01', label: 'KHO-HCM01 (Sài Gòn)' },
      { value: 'KHO-DN01', label: 'KHO-DN01 (Đà Nẵng)' }
    ],
    amountField: 'valInAfterDesc',
    amountLabel: 'Tổng giá trị nhập kho',
    canCreate: true,
    canEdit: true,
    canDelete: true,
    columns: [
      { key: 'invInNo', header: 'Số phiếu nhập', nowrap: true },
      { key: 'invName', header: 'Kho nhập' },
      { key: 'productCode', header: 'Mã SP', nowrap: true },
      { key: 'productName', header: 'Tên xe / Phụ tùng' },
      { key: 'qty', header: 'SL', numeric: true, format: fmtNum },
      { key: 'valInAfterDesc', header: 'Giá trị nhập', numeric: true, format: fmtVnd },
      { key: 'qrCode', header: 'Mã QR xác thực', nowrap: true },
      { key: 'productLotNo', header: 'Số Lô', nowrap: true },
      { key: 'serialNo', header: 'Serial / VIN', nowrap: true },
      { key: 'userKCS', header: 'KCS', nowrap: true }
    ],
    fields: [
      { name: 'invCodeInActual', label: 'Mã kho', defaultValue: 'KHO-HN01', required: true },
      { name: 'invName', label: 'Tên kho nhập', defaultValue: 'Kho Tổng Thăng Long', required: true },
      { name: 'productCode', label: 'Mã sản phẩm', defaultValue: 'VLC-TCS-D', required: true },
      { name: 'productName', label: 'Tên sản phẩm', defaultValue: 'Veloca Tucson 2.0 Dầu Đặc Biệt', required: true },
      { name: 'qty', label: 'Số lượng', type: 'number', defaultValue: 1 },
      { name: 'unitPriceIn', label: 'Đơn giá nhập (VNĐ)', type: 'number', defaultValue: 889000000 },
      { name: 'qrCode', label: 'Mã QR' },
      { name: 'productLotNo', label: 'Số lô (Lot)', defaultValue: 'LOT-202606' },
      { name: 'serialNo', label: 'Số Serial / VIN', required: true },
      { name: 'userKCS', label: 'Nhân viên KCS', defaultValue: 'KTV-01' }
    ]
  },

  packages: {
    stageId: 'b7',
    title: 'Danh mục Gói License Portal',
    subtitle: 'VelocaPortal • Cấu hình gói bản quyền Dealer / CRM / Enterprise Suite',
    endpoint: '/api/portal/packages',
    exportModule: 'packages',
    filterField: 'licenseType',
    filterLabel: 'Loại License',
    filterOptions: [
      { value: 'Dealer', label: 'Dealer' },
      { value: 'CRM', label: 'CRM' },
      { value: 'Enterprise', label: 'Enterprise' }
    ],
    canCreate: true,
    canEdit: false,
    canDelete: false,
    columns: [
      { key: 'packageCode', header: 'Mã gói', nowrap: true },
      { key: 'packageName', header: 'Tên gói dịch vụ' },
      { key: 'licenseType', header: 'Phân loại', badge: true },
      { key: 'subscriptionType', header: 'Chu kỳ', badge: true },
      { key: 'monthlyPrice', header: 'Đơn giá / tháng', numeric: true, format: fmtVnd },
      { key: 'maxUsers', header: 'Quota Users', numeric: true, format: fmtNum },
      { key: 'maxMonthlyCalls', header: 'Quota Call/tháng', numeric: true, format: fmtNum },
      { key: 'description', header: 'Mô tả tính năng' }
    ],
    fields: [
      { name: 'packageCode', label: 'Mã gói', required: true },
      { name: 'packageName', label: 'Tên gói', required: true },
      { name: 'licenseType', label: 'Loại License', type: 'select', options: ['Dealer', 'CRM', 'Enterprise'], defaultValue: 'Dealer' },
      { name: 'subscriptionType', label: 'Chu kỳ', type: 'select', options: ['Free', 'Monthly', 'Yearly', 'OneTime'], defaultValue: 'Yearly' },
      { name: 'monthlyPrice', label: 'Giá tháng (VNĐ)', type: 'number', defaultValue: 4900000 },
      { name: 'maxUsers', label: 'Số tài khoản tối đa', type: 'number', defaultValue: 40 },
      { name: 'description', label: 'Mô tả gói', full: true }
    ]
  },

  subscriptions: {
    stageId: 'b7',
    title: 'Đơn hàng & Thuê bao License (Inos_LicOrder / Subscriptions)',
    subtitle: 'VelocaPortal • Theo dõi kích hoạt bản quyền, công nợ và mức tiêu thụ ghế đại lý',
    endpoint: '/api/portal/subscriptions',
    exportModule: 'subscriptions',
    filterField: 'orderStatus',
    filterLabel: 'Trạng thái Thuê bao',
    filterOptions: [
      { value: 'Active', label: 'Active (Đang chạy)' },
      { value: 'Pending', label: 'Pending (Chờ duyệt)' },
      { value: 'Expired', label: 'Expired (Hết hạn)' }
    ],
    amountField: 'totalCost',
    amountLabel: 'Tổng doanh thu License',
    canCreate: true,
    canEdit: true,
    canDelete: true,
    rowActions: [
      { label: 'Duyệt kích hoạt', actionUrl: (r) => `/api/portal/subscriptions/${r.id}/approve`, method: 'POST', variant: 'primary' }
    ],
    columns: [
      { key: 'orderNo', header: 'Số đơn hàng', nowrap: true },
      { key: 'dealerName', header: 'Đơn vị / Đại lý' },
      { key: 'packageCode', header: 'Mã gói', nowrap: true },
      { key: 'packageName', header: 'Tên gói thuê bao' },
      { key: 'totalCost', header: 'Tổng giá trị', numeric: true, format: fmtVnd },
      { key: 'usedSeats', header: 'Đã dùng', numeric: true, format: fmtNum },
      { key: 'quotaLimit', header: 'Hạn mức', numeric: true, format: fmtNum },
      { key: 'endDate', header: 'Ngày hết hạn', nowrap: true },
      { key: 'orderStatus', header: 'Trạng thái', badge: true }
    ],
    fields: [
      { name: 'dealerName', label: 'Tên Đại lý / Tổ chức', required: true },
      { name: 'orgId', label: 'Org ID', defaultValue: 'ORG-NEW-01' },
      { name: 'packageCode', label: 'Chọn gói dịch vụ', type: 'select', options: ['PKG-DLR-STD', 'PKG-DLR-PRO', 'PKG-CRM-OMNI', 'PKG-ENT-365'], defaultValue: 'PKG-DLR-PRO' },
      { name: 'subscriptionType', label: 'Chu kỳ', type: 'select', options: ['Monthly', 'Yearly'], defaultValue: 'Yearly' },
      { name: 'usedSeats', label: 'Số ghế ban đầu', type: 'number', defaultValue: 5 },
      { name: 'orderStatus', label: 'Trạng thái', type: 'select', options: ['Pending', 'Active', 'Expired'], defaultValue: 'Pending' }
    ]
  },

  campaigns: {
    stageId: 'b2',
    title: 'Chiến dịch Chăm sóc Đa kênh',
    subtitle: 'VelocaPortal CRM • Điều phối Agent gọi nhắc bảo dưỡng, tái tục bảo hiểm & triệu hồi',
    endpoint: '/api/portal/campaigns',
    exportModule: 'campaigns',
    filterField: 'campaignStatus',
    filterLabel: 'Trạng thái CD',
    filterOptions: [
      { value: 'Running', label: 'Running (Đang chạy)' },
      { value: 'Draft', label: 'Draft (Nháp)' },
      { value: 'Paused', label: 'Paused (Tạm dừng)' },
      { value: 'Finished', label: 'Finished (Hoàn tất)' }
    ],
    canCreate: true,
    canEdit: true,
    canDelete: true,
    columns: [
      { key: 'campaignCode', header: 'Mã CD', nowrap: true },
      { key: 'campaignName', header: 'Tên chiến dịch' },
      { key: 'campaignTypeName', header: 'Loại chiến dịch' },
      { key: 'dTimeStart', header: 'Bắt đầu', nowrap: true },
      { key: 'dTimeEnd', header: 'Kết thúc', nowrap: true },
      { key: 'qtyCustomer', header: 'Số KH', numeric: true, format: fmtNum },
      { key: 'callRate', header: 'Tỷ lệ gọi', numeric: true, format: fmtPercent },
      { key: 'customerRate', header: 'Tỷ lệ thành công', numeric: true, format: fmtPercent },
      { key: 'campaignStatus', header: 'Trạng thái', badge: true }
    ],
    fields: [
      { name: 'campaignName', label: 'Tên chiến dịch', required: true, full: true },
      { name: 'campaignTypeName', label: 'Loại chiến dịch', defaultValue: 'Chăm sóc sau bán' },
      { name: 'dTimeStart', label: 'Ngày bắt đầu', type: 'date', defaultValue: '2026-06-06' },
      { name: 'dTimeEnd', label: 'Ngày kết thúc', type: 'date', defaultValue: '2026-07-31' },
      { name: 'qtyCustomer', label: 'Số lượng khách hàng', type: 'number', defaultValue: 200 },
      { name: 'listAgentName', label: 'Nhân sự Agent phụ trách', full: true },
      { name: 'campaignStatus', label: 'Trạng thái', type: 'select', options: ['Draft', 'Running', 'Paused', 'Finished'], defaultValue: 'Running' }
    ]
  },

  calls: {
    stageId: 'b2',
    title: 'Nhật ký Tổng đài Omnichannel',
    subtitle: 'VelocaPortal CRM • Ghi nhận cuộc gọi Inbound/Outbound theo chiến dịch',
    endpoint: '/api/portal/calls',
    exportModule: 'calls',
    filterField: 'state',
    filterLabel: 'Kết quả cuộc gọi',
    filterOptions: [
      { value: 'Answered', label: 'Answered (Nghe máy)' },
      { value: 'Missed', label: 'Missed (Nhỡ)' },
      { value: 'Busy', label: 'Busy (Máy bận)' }
    ],
    canCreate: true,
    canEdit: false,
    canDelete: false,
    columns: [
      { key: 'callId', header: 'Mã cuộc gọi', nowrap: true },
      { key: 'campaignCode', header: 'Chiến dịch', nowrap: true },
      { key: 'customerName', header: 'Khách hàng' },
      { key: 'remoteNumber', header: 'Số điện thoại', nowrap: true },
      { key: 'callType', header: 'Hướng', badge: true },
      { key: 'state', header: 'Kết quả', badge: true },
      { key: 'talkTimeSeconds', header: 'Thời lượng (s)', numeric: true },
      { key: 'agentUserName', header: 'Agent' },
      { key: 'startDTime', header: 'Thời điểm', nowrap: true }
    ],
    fields: [
      { name: 'campaignCode', label: 'Mã chiến dịch', defaultValue: 'CPN-2026-INS' },
      { name: 'customerName', label: 'Tên khách hàng', required: true },
      { name: 'remoteNumber', label: 'SĐT khách hàng', required: true },
      { name: 'callType', label: 'Loại cuộc gọi', type: 'select', options: ['Outbound', 'Inbound'], defaultValue: 'Outbound' },
      { name: 'state', label: 'Trạng thái', type: 'select', options: ['Answered', 'Missed', 'Busy'], defaultValue: 'Answered' },
      { name: 'talkTimeSeconds', label: 'Thời lượng (giây)', type: 'number', defaultValue: 180 },
      { name: 'agentUserName', label: 'Agent thực hiện', defaultValue: 'Lan Hương' }
    ]
  },

  tickets: {
    stageId: 'b6',
    title: 'Trung tâm Hỗ trợ eTicket & SLA',
    subtitle: 'VelocaPortal CRM • Tiếp nhận yêu cầu đa kênh, theo dõi SLA và cảnh báo quá hạn',
    endpoint: '/api/portal/tickets',
    exportModule: 'tickets',
    filterField: 'ticketStatus',
    filterLabel: 'Trạng thái Ticket',
    filterOptions: [
      { value: 'New', label: 'New (Mới)' },
      { value: 'Processing', label: 'Processing (Đang xử lý)' },
      { value: 'Overdue', label: 'Overdue (Quá hạn SLA)' },
      { value: 'Closed', label: 'Closed (Đã đóng)' }
    ],
    canCreate: true,
    canEdit: true,
    canDelete: true,
    columns: [
      { key: 'ticketCode', header: 'Mã Ticket', nowrap: true },
      { key: 'ticketName', header: 'Tiêu đề yêu cầu' },
      { key: 'customerName', header: 'Khách hàng' },
      { key: 'customerPhoneNo', header: 'SĐT', nowrap: true },
      { key: 'ticketType', header: 'Phân loại' },
      { key: 'ticketPriority', header: 'Ưu tiên', badge: true },
      { key: 'slaLevel', header: 'Mức SLA', nowrap: true },
      { key: 'ticketWarning', header: 'Cảnh báo' },
      { key: 'agentName', header: 'Phụ trách' },
      { key: 'ticketStatus', header: 'Trạng thái', badge: true }
    ],
    fields: [
      { name: 'ticketName', label: 'Tiêu đề eTicket', required: true, full: true },
      { name: 'customerName', label: 'Tên khách hàng', required: true },
      { name: 'customerPhoneNo', label: 'SĐT liên hệ', required: true },
      { name: 'ticketType', label: 'Loại yêu cầu', defaultValue: 'Bảo hành / Kỹ thuật' },
      { name: 'ticketPriority', label: 'Mức ưu tiên', type: 'select', options: ['Low', 'Normal', 'High', 'Urgent'], defaultValue: 'Normal' },
      { name: 'slaLevel', label: 'Cam kết SLA', type: 'select', options: ['SLA-1H', 'SLA-2H', 'SLA-4H', 'SLA-24H'], defaultValue: 'SLA-4H' },
      { name: 'agentName', label: 'Agent xử lý', defaultValue: 'Ngọc Ánh' },
      { name: 'ticketStatus', label: 'Trạng thái', type: 'select', options: ['New', 'Processing', 'Overdue', 'Closed'], defaultValue: 'New' },
      { name: 'ticketDetail', label: 'Nội dung chi tiết', full: true }
    ]
  },

  emails: {
    stageId: 'b2',
    title: 'Chiến dịch Email Hàng loạt',
    subtitle: 'VelocaPortal CRM • Gửi thông báo bảo dưỡng, tái tục và bảng giá đại lý',
    endpoint: '/api/portal/emails',
    exportModule: 'emails',
    filterField: 'status',
    filterLabel: 'Trạng thái Gửi',
    filterOptions: [
      { value: 'Sent', label: 'Sent (Đã gửi)' },
      { value: 'Pending', label: 'Pending (Chờ gửi, chưa nối cổng mail)' }
    ],
    canCreate: true,
    canEdit: false,
    canDelete: true,
    columns: [
      { key: 'batchCode', header: 'Mã đợt gửi', nowrap: true },
      { key: 'subject', header: 'Tiêu đề Email' },
      { key: 'recipientCount', header: 'Người nhận', numeric: true, format: fmtNum },
      { key: 'sentCount', header: 'Đã gửi', numeric: true, format: fmtNum },
      { key: 'openRate', header: 'Tỷ lệ mở', numeric: true, format: fmtPercent },
      { key: 'senderName', header: 'Người gửi' },
      { key: 'status', header: 'Trạng thái', badge: true },
      { key: 'sentAtUtc', header: 'Thời điểm lập / gửi', nowrap: true }
    ],
    fields: [
      { name: 'subject', label: 'Tiêu đề chiến dịch Email', required: true, full: true },
      { name: 'recipientCount', label: 'Số lượng người nhận', type: 'number', defaultValue: 150 },
      { name: 'senderName', label: 'Tên người gửi', defaultValue: 'VelocaPortal AutoMailer' },
      { name: 'bodySummary', label: 'Tóm tắt nội dung', full: true }
    ]
  },

  dealers: {
    stageId: 'b1',
    title: 'Danh mục Đại lý Toàn quốc',
    subtitle: 'Master Data Hub • Quản lý đại lý 3S/2S/1S, mã số thuế và đại diện pháp luật',
    endpoint: '/api/master/dealers',
    exportModule: 'dealers',
    filterField: 'dlType',
    filterLabel: 'Mô hình ĐL',
    filterOptions: [
      { value: 'Đại lý 3S', label: 'Đại lý 3S' },
      { value: 'Đại lý 2S', label: 'Đại lý 2S' },
      { value: 'Showroom 1S', label: 'Showroom 1S' }
    ],
    canCreate: true,
    canEdit: true,
    canDelete: true,
    columns: [
      { key: 'dlCode', header: 'Mã ĐL', nowrap: true },
      { key: 'dlName', header: 'Tên Đại lý' },
      { key: 'dlType', header: 'Mô hình', badge: true },
      { key: 'dlLevel', header: 'Cấp', nowrap: true },
      { key: 'provinceName', header: 'Tỉnh/TP', nowrap: true },
      { key: 'dlPresentBy', header: 'Người đại diện' },
      { key: 'dlGovIDNumber', header: 'MST / GPKD', nowrap: true },
      { key: 'dlPhoneNo', header: 'Điện thoại', nowrap: true },
      { key: 'dlEmail', header: 'Email' },
      { key: 'flagActive', header: 'Trạng thái', badge: (v) => (v === '1' ? 'Hoạt động' : 'Ngừng') }
    ],
    fields: [
      { name: 'dlCode', label: 'Mã Đại lý', required: true },
      { name: 'dlName', label: 'Tên Đại lý', required: true },
      { name: 'dlType', label: 'Loại hình', type: 'select', options: ['Đại lý 3S', 'Đại lý 2S', 'Showroom 1S'], defaultValue: 'Đại lý 3S' },
      { name: 'dlLevel', label: 'Cấp đại lý', type: 'select', options: ['Cấp 1', 'Cấp 2'], defaultValue: 'Cấp 1' },
      { name: 'provinceName', label: 'Tỉnh / Thành phố', required: true },
      { name: 'dlPresentBy', label: 'Người đại diện' },
      { name: 'dlGovIDNumber', label: 'Mã số thuế' },
      { name: 'dlPhoneNo', label: 'Điện thoại' },
      { name: 'dlEmail', label: 'Email', type: 'email' },
      { name: 'dlAddress', label: 'Địa chỉ trụ sở', full: true }
    ]
  },

  customers: {
    stageId: 'b2',
    title: 'Danh mục Khách hàng',
    subtitle: 'Master Data Hub • Cá nhân, Doanh nghiệp vận tải và Đối tác Bảo hiểm',
    endpoint: '/api/master/customers',
    exportModule: 'customers',
    filterField: 'customerType',
    filterLabel: 'Nhóm KH',
    filterOptions: [
      { value: 'Cá nhân', label: 'Cá nhân' },
      { value: 'Doanh nghiệp', label: 'Doanh nghiệp' },
      { value: 'Bảo hiểm', label: 'Bảo hiểm' }
    ],
    canCreate: true,
    canEdit: true,
    canDelete: true,
    columns: [
      { key: 'customerCode', header: 'Mã KH', nowrap: true },
      { key: 'customerName', header: 'Tên Khách hàng' },
      { key: 'customerType', header: 'Nhóm KH', badge: true },
      { key: 'phone', header: 'SĐT', nowrap: true },
      { key: 'email', header: 'Email' },
      { key: 'taxCode', header: 'MST', nowrap: true },
      { key: 'provinceName', header: 'Tỉnh/TP', nowrap: true },
      { key: 'dealerCode', header: 'ĐL quản lý', nowrap: true },
      { key: 'flagActive', header: 'Trạng thái', badge: (v) => (v === '1' ? 'Hoạt động' : 'Khóa') }
    ],
    fields: [
      { name: 'customerName', label: 'Tên khách hàng', required: true },
      { name: 'customerType', label: 'Phân nhóm', type: 'select', options: ['Cá nhân', 'Doanh nghiệp', 'Bảo hiểm'], defaultValue: 'Cá nhân' },
      { name: 'phone', label: 'Số điện thoại', required: true },
      { name: 'email', label: 'Email', type: 'email' },
      { name: 'taxCode', label: 'Mã số thuế / CCCD' },
      { name: 'provinceName', label: 'Tỉnh/TP', defaultValue: 'Hà Nội' },
      { name: 'dealerCode', label: 'Đại lý quản lý', defaultValue: 'DL-HN01' },
      { name: 'address', label: 'Địa chỉ', full: true }
    ]
  },

  models: {
    stageId: 'b1',
    title: 'Danh mục Dòng xe & Thông số Kỹ thuật',
    subtitle: 'Master Data Hub • Thông số động cơ, thời hạn bảo hành và giá bán lẻ khuyến nghị',
    endpoint: '/api/master/models',
    exportModule: 'models',
    filterField: 'segment',
    filterLabel: 'Phân khúc',
    filterOptions: [
      { value: 'SUV C', label: 'SUV C' },
      { value: 'SUV D', label: 'SUV D' },
      { value: 'EV', label: 'EV' },
      { value: 'Sedan B', label: 'Sedan B' }
    ],
    canCreate: true,
    canEdit: true,
    canDelete: true,
    columns: [
      { key: 'modelCode', header: 'Mã Model', nowrap: true },
      { key: 'modelName', header: 'Tên Dòng xe & Phiên bản' },
      { key: 'segment', header: 'Phân khúc', badge: true },
      { key: 'engineSpec', header: 'Động cơ & Hộp số' },
      { key: 'seats', header: 'Chỗ ngồi', numeric: true },
      { key: 'warrantyMonths', header: 'Bảo hành (tháng)', numeric: true },
      { key: 'baseRetailPrice', header: 'Giá niêm yết', numeric: true, format: fmtVnd },
      { key: 'flagActive', header: 'Trạng thái', badge: (v) => (v === '1' ? 'Kinh doanh' : 'Ngừng') }
    ],
    fields: [
      { name: 'modelCode', label: 'Mã Model', required: true },
      { name: 'modelName', label: 'Tên Dòng xe', required: true },
      { name: 'segment', label: 'Phân khúc', defaultValue: 'SUV C' },
      { name: 'engineSpec', label: 'Thông số động cơ', defaultValue: '2.0L Smartstream' },
      { name: 'seats', label: 'Số chỗ ngồi', type: 'number', defaultValue: 5 },
      { name: 'warrantyMonths', label: 'Bảo hành (tháng)', type: 'number', defaultValue: 60 },
      { name: 'baseRetailPrice', label: 'Giá niêm yết (VNĐ)', type: 'number', defaultValue: 850000000 }
    ]
  },

  prices: {
    stageId: 'b3',
    title: 'Bảng giá Xe & Phụ tùng',
    subtitle: 'Master Data Hub • Quản trị giá bán buôn đại lý và giá bán lẻ toàn quốc',
    endpoint: '/api/master/prices',
    exportModule: 'prices',
    filterField: 'flagActive',
    filterLabel: 'Trạng thái',
    filterOptions: [
      { value: '1', label: 'Hiệu lực' },
      { value: '0', label: 'Tạm dừng' }
    ],
    canCreate: true,
    canEdit: true,
    canDelete: true,
    toolbarButtons: [
      { label: '⚡ Đồng bộ giá từ MapDealerDiscount', actionUrl: '/api/skycic/price-sync/run', method: 'POST', variant: 'primary' }
    ],
    columns: [
      { key: 'prdPriceCode', header: 'Mã bảng giá', nowrap: true },
      { key: 'productCode', header: 'Mã SKU', nowrap: true },
      { key: 'productName', header: 'Tên xe / Phụ tùng' },
      { key: 'dealerPrice', header: 'Giá đại lý', numeric: true, format: fmtVnd },
      { key: 'retailPrice', header: 'Giá bán lẻ', numeric: true, format: fmtVnd },
      { key: 'effDateStart', header: 'Hiệu lực từ', nowrap: true },
      { key: 'effDateEnd', header: 'Đến ngày', nowrap: true },
      { key: 'flagActive', header: 'Áp dụng', badge: (v) => (v === '1' ? 'Hiệu lực' : 'Dừng') }
    ],
    fields: [
      { name: 'prdPriceCode', label: 'Mã bảng giá', defaultValue: 'BG-2026-Q2' },
      { name: 'prdPriceName', label: 'Tên bảng giá', defaultValue: 'Bảng giá Xe & Phụ tùng Q2/2026' },
      { name: 'productCode', label: 'Mã sản phẩm', required: true },
      { name: 'productName', label: 'Tên sản phẩm', required: true },
      { name: 'dealerPrice', label: 'Giá đại lý (VNĐ)', type: 'number', defaultValue: 500000000 },
      { name: 'retailPrice', label: 'Giá bán lẻ (VNĐ)', type: 'number', defaultValue: 550000000 },
      { name: 'effDateStart', label: 'Từ ngày', type: 'date', defaultValue: '2026-01-01' },
      { name: 'effDateEnd', label: 'Đến ngày', type: 'date', defaultValue: '2026-12-31' }
    ]
  },

  catalogs: {
    stageId: 'b1',
    title: 'Ngân hàng, Khu vực & Kỹ thuật viên',
    subtitle: 'Master Data Hub • Đối tác giải ngân trả góp, Phân vùng kinh doanh & Đội ngũ KTV 3S',
    endpoint: '/api/master/catalogs',
    exportModule: 'catalogs',
    filterField: 'catalogType',
    filterLabel: 'Phân nhóm',
    filterOptions: [
      { value: 'Bank', label: 'Ngân hàng (Bank)' },
      { value: 'Area', label: 'Khu vực (Area)' },
      { value: 'Engineer', label: 'Kỹ thuật viên (Engineer)' }
    ],
    canCreate: true,
    canEdit: true,
    canDelete: true,
    columns: [
      { key: 'catalogType', header: 'Nhóm', badge: true },
      { key: 'code', header: 'Mã', nowrap: true },
      { key: 'name', header: 'Tên danh mục' },
      { key: 'parentCode', header: 'Trực thuộc', nowrap: true },
      { key: 'region', header: 'Vùng / Địa bàn' },
      { key: 'phone', header: 'Hotline / SĐT', nowrap: true },
      { key: 'email', header: 'Email' },
      { key: 'detailValue', header: 'Thông tin chuyên môn / Hạn mức' }
    ],
    fields: [
      { name: 'catalogType', label: 'Phân nhóm', type: 'select', options: ['Bank', 'Area', 'Engineer'], defaultValue: 'Bank' },
      { name: 'code', label: 'Mã danh mục', required: true },
      { name: 'name', label: 'Tên đầy đủ', required: true },
      { name: 'parentCode', label: 'Mã đơn vị cha', defaultValue: 'HQ' },
      { name: 'region', label: 'Khu vực', defaultValue: 'Toàn quốc' },
      { name: 'phone', label: 'Điện thoại' },
      { name: 'email', label: 'Email', type: 'email' },
      { name: 'detailValue', label: 'Mô tả chuyên môn / Lãi suất', full: true }
    ]
  },

  columns: {
    stageId: 'b5',
    title: 'Cấu hình Cột động Hệ thống',
    subtitle: 'Master Data Hub • Tùy biến hiển thị cột nghiệp vụ cho toàn bộ bảng dữ liệu Veloca',
    endpoint: '/api/master/columns',
    exportModule: 'columns',
    filterField: 'columnFormat',
    filterLabel: 'Định dạng',
    filterOptions: [
      { value: 'Text', label: 'Text' },
      { value: 'Code', label: 'Code' },
      { value: 'CurrencyVnd', label: 'CurrencyVnd' },
      { value: 'Date', label: 'Date' },
      { value: 'Badge', label: 'Badge' },
      { value: 'QR', label: 'QR' }
    ],
    canCreate: true,
    canEdit: true,
    canDelete: true,
    columns: [
      { key: 'tableName', header: 'Tên bảng gốc', nowrap: true },
      { key: 'columnName', header: 'Tên cột', nowrap: true },
      { key: 'columnFormat', header: 'Kiểu định dạng', badge: true },
      { key: 'columnDesc', header: 'Mô tả hiển thị' },
      { key: 'displayOrder', header: 'Thứ tự', numeric: true },
      { key: 'isVisible', header: 'Hiển thị', badge: (v) => (v ? 'Hiển thị' : 'Đang ẩn') },
      { key: 'flagActive', header: 'Trạng thái', badge: (v) => (v === '1' ? 'Kích hoạt' : 'Tắt') }
    ],
    fields: [
      { name: 'tableName', label: 'Tên bảng nghiệp vụ', required: true },
      { name: 'columnName', label: 'Tên cột dữ liệu', required: true },
      { name: 'columnFormat', label: 'Kiểu định dạng', type: 'select', options: ['Text', 'Code', 'CurrencyVnd', 'Percent', 'Integer', 'Date', 'Badge', 'QR'], defaultValue: 'Text' },
      { name: 'displayOrder', label: 'Thứ tự hiển thị', type: 'number', defaultValue: 1 },
      { name: 'columnDesc', label: 'Mô tả cột nghiệp vụ', full: true, required: true }
    ]
  }
};
