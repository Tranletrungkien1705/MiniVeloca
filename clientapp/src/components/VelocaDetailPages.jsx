import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { apiDelete, apiGet, apiPut, exportCurrentTable, fmtNum, fmtVnd } from '../api.js';
import { STATUS_BADGE } from '../config/moduleSchemas.js';
import { useVinaPageExport } from '../vinacore-ui/index.js';

const PDI_CHECKLIST_ITEMS = [
  { key: 'FlagGoodExternal', group: 'I. Ngoại thất & Thân vỏ', label: 'I.1 Ngoại thất xe không trầy xước, móp méo, rỉ sét' },
  { key: 'FlagGoodTire', group: 'I. Ngoại thất & Thân vỏ', label: 'I.2 Lốp xe đạt tiêu chuẩn và đủ áp suất quy định' },
  { key: 'FlagGoodSideMirror', group: 'I. Ngoại thất & Thân vỏ', label: 'I.3 Kính chiếu hậu & cụm đèn mới, nguyên vẹn' },
  { key: 'FlagEnoughOil', group: 'II. Động cơ & Dung dịch', label: 'II.1 Đủ dầu động cơ, máy nổ êm ổn định' },
  { key: 'FlagEnoughBrakeFluid', group: 'II. Động cơ & Dung dịch', label: 'II.2 Đủ dầu phanh, dầu trợ lực lái & nước làm mát' },
  { key: 'FlagGoodBrakeSystem', group: 'III. An toàn & Điện', label: 'III.1 Hệ thống phanh chính & phanh tay hoạt động tốt' },
  { key: 'FlagGoodLightingSystem', group: 'III. An toàn & Điện', label: 'III.2 Hệ thống đèn pha, xi-nhan, còi & đồng hồ báo tốt' },
  { key: 'FlagGoodAirCondition', group: 'IV. Tiện nghi Nội thất', label: 'IV.1 Hệ thống điều hòa & âm thanh hoạt động ổn định' },
  { key: 'FlagVehicleEquipmentKit', group: 'V. Trang bị theo xe', label: 'V.1 Bộ dụng cụ theo xe (kích, tuýp, bánh dự phòng, 2 chìa khóa)' },
  { key: 'FlagSalesInvoiceOriginal', group: 'VI. Hồ sơ Pháp lý', label: 'VI.1 Bản chính Hóa đơn GTGT & Phiếu xuất xưởng / Tờ khai' },
  { key: 'FlagWarrantyBook', group: 'VI. Hồ sơ Pháp lý', label: 'VI.2 Sổ bảo hành, Sách hướng dẫn & Hotline dịch vụ 24/7' }
];

function safeParseJson(str, fallback) {
  if (!str) return fallback;
  if (typeof str === 'object') return str;
  try {
    const parsed = JSON.parse(str);
    return parsed ?? fallback;
  } catch {
    return fallback;
  }
}

/* ============================================================================
 * 1. CONTRACT DETAIL PAGE: /contracts/:contractNo
 * ============================================================================ */
export function ContractDetailPage({ contractNo, onBack, onNavigatePath, onToast, onAfterMutate }) {
  const code = decodeURIComponent(contractNo || '');
  const [tab, setTab] = useState('overview');
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [contract, setContract] = useState(null);
  const [invoices, setInvoices] = useState([]);
  const [handovers, setHandovers] = useState([]);
  const [editForm, setEditForm] = useState({});

  const loadAll = useCallback(async () => {
    setLoading(true);
    try {
      const [cList, iList, hList] = await Promise.all([
        apiGet('/api/idealer/contracts'),
        apiGet('/api/idealer/invoices').catch(() => []),
        apiGet('/api/idealer/handovers').catch(() => [])
      ]);
      const found = (cList || []).find(
        x => String(x.contractNo || '').toLowerCase() === code.toLowerCase() || String(x.id) === code
      ) || (cList || [])[0] || null;
      setContract(found);
      if (found) {
        setEditForm({ ...found });
        const cNo = String(found.contractNo || '').toLowerCase();
        setInvoices((iList || []).filter(i => String(i.contractNo || '').toLowerCase() === cNo));
        setHandovers((hList || []).filter(h => String(h.dlrContractNo || '').toLowerCase() === cNo || (found.vin && h.vin === found.vin)));
      }
    } catch (e) {
      onToast?.(e.message || 'Không tải được hồ sơ Hợp đồng.', true);
    } finally {
      setLoading(false);
    }
  }, [code, onToast]);

  useEffect(() => { loadAll(); }, [loadAll]);

  useVinaPageExport(
    contract ? {
      title: `Hợp đồng Mua bán ${contract.contractNo}`,
      onExportExcel: () => exportCurrentTable(
        'xlsx',
        `Hợp đồng Mua bán Xe ${contract.contractNo}`,
        ['Trường thông tin', 'Giá trị'],
        [
          ['Số hợp đồng', contract.contractNo],
          ['Khách hàng', contract.customerName],
          ['Số điện thoại', contract.customerPhone],
          ['Dòng xe / Màu', `${contract.modelName} · ${contract.colorExtNameVN}`],
          ['Số VIN', contract.vin || '—'],
          ['Tiền đặt cọc', fmtVnd(contract.depositAmount)],
          ['Tổng trước VAT', fmtVnd(contract.subTotalBeforeVat)],
          ['Thuế VAT', fmtVnd(contract.vatAmount)],
          ['Tổng sau VAT', fmtVnd(contract.totalAfterVat)],
          ['Trạng thái', contract.status]
        ],
        `Đại lý ${contract.dealerCode} · NVBH ${contract.salesPerson}`,
        `hop-dong-${contract.contractNo}`
      ),
      onExportPdf: () => exportCurrentTable(
        'pdf',
        `HỢP ĐỒNG MUA BÁN XE — ${contract.contractNo}`,
        ['Hạng mục', 'Chi tiết'],
        [
          ['Số hợp đồng / Ngày ký', `${contract.contractNo} (${contract.contractDate})`],
          ['Khách hàng / SĐT', `${contract.customerName} · ${contract.customerPhone}`],
          ['Xe / Màu / VIN', `${contract.modelName} · ${contract.colorExtNameVN} · ${contract.vin || '—'}`],
          ['Tiền cọc / Tổng sau VAT', `${fmtVnd(contract.depositAmount)} / ${fmtVnd(contract.totalAfterVat)}`],
          ['Trạng thái', contract.status]
        ],
        `Đại lý ${contract.dealerCode}`,
        `hop-dong-${contract.contractNo}`
      )
    } : null,
    [contract]
  );

  const saveContract = async (patch) => {
    if (!contract) return;
    setSaving(true);
    try {
      const payload = {
        ...contract,
        ...patch,
        depositAmount: Number((patch.depositAmount ?? contract.depositAmount) || 0),
        totalAfterVat: Number((patch.totalAfterVat ?? contract.totalAfterVat) || 0),
        promoAmount: Number((patch.promoAmount ?? contract.promoAmount) || 0),
        regFee: Number((patch.regFee ?? contract.regFee) || 0),
        otherCost: Number((patch.otherCost ?? contract.otherCost) || 0)
      };
      await apiPut(`/api/idealer/contracts/${contract.id}`, payload);
      onToast?.(`Đã cập nhật hợp đồng ${contract.contractNo}.`);
      await loadAll();
      onAfterMutate?.();
    } catch (e) {
      onToast?.(e.message || 'Cập nhật hợp đồng thất bại.', true);
    } finally {
      setSaving(false);
    }
  };

  if (loading && !contract) return <div className="vc-card">Đang tải Hợp đồng {code}...</div>;
  if (!contract) {
    return (
      <div className="vc-card">
        <h3>Không tìm thấy Hợp đồng {code}</h3>
        <button type="button" className="vc-btn" onClick={onBack}>← Quay lại Danh sách Hợp đồng</button>
      </div>
    );
  }

  const badge = STATUS_BADGE(contract.status);
  const remainVal = Math.max(0, Number(contract.totalAfterVat || 0) - Number(contract.depositAmount || 0));
  const depositPct = contract.totalAfterVat > 0 ? Math.min(100, Math.round((Number(contract.depositAmount || 0) / Number(contract.totalAfterVat)) * 100)) : 0;

  return (
    <div className="mv-fp-page">
      <div className="vc-card mv-fp-head">
        <div className="mv-fp-head-top">
          <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
            <button type="button" className="vc-btn mv-btn-sm" onClick={onBack}>← Hợp đồng Mua bán</button>
            <span className="mv-code-pill">{contract.contractNo}</span>
            <span className={badge.className}>{badge.text}</span>
            <span className="mv-badge mv-badge-blue">{contract.contractType || 'Cá nhân'}</span>
          </div>
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
            {contract.status === 'Draft' && (
              <button type="button" className="vc-btn vc-btn-primary mv-btn-sm" disabled={saving} onClick={() => saveContract({ status: 'Signed' })}>
                ✓ Ký Hợp đồng (Signed)
              </button>
            )}
            {contract.status === 'Signed' && (
              <button type="button" className="vc-btn vc-btn-primary mv-btn-sm" disabled={saving} onClick={() => saveContract({ status: 'Delivered' })}>
                ✓ Xác nhận Đã giao xe (Delivered)
              </button>
            )}
            <button
              type="button"
              className="vc-btn mv-btn-sm"
              style={{ color: '#b91c1c', borderColor: '#fecaca' }}
              disabled={saving}
              onClick={async () => {
                await apiDelete(`/api/idealer/contracts/${contract.id}`);
                onToast?.(`Đã xóa hợp đồng ${contract.contractNo}`);
                onAfterMutate?.();
                onBack?.();
              }}
            >
              Xóa HĐ
            </button>
          </div>
        </div>
        <h1 className="mv-section-title" style={{ marginTop: 8 }}>{contract.customerName} — {contract.modelName}</h1>
        <p className="mv-section-sub">
          Ngày ký: <b>{contract.contractDate}</b> · Đại lý: <b>{contract.dealerCode}</b> · VIN: <code>{contract.vin || 'Chưa gán VIN'}</code> · NVBH: <b>{contract.salesPerson}</b>
        </p>
      </div>

      <div className="mv-mini-kpis">
        <div className="mv-mini-kpi"><span className="mv-mini-kpi-label">Tổng giá trị sau VAT</span><strong className="mv-mini-kpi-val" style={{ color: '#1d4ed8' }}>{fmtVnd(contract.totalAfterVat)}</strong></div>
        <div className="mv-mini-kpi"><span className="mv-mini-kpi-label">Đã đặt cọc ({depositPct}%)</span><strong className="mv-mini-kpi-val" style={{ color: '#059669' }}>{fmtVnd(contract.depositAmount)}</strong></div>
        <div className="mv-mini-kpi"><span className="mv-mini-kpi-label">Còn phải thanh toán</span><strong className="mv-mini-kpi-val" style={{ color: '#d97706' }}>{fmtVnd(remainVal)}</strong></div>
        <div className="mv-mini-kpi"><span className="mv-mini-kpi-label">Hóa đơn / Bàn giao</span><strong className="mv-mini-kpi-val">{invoices.length} HĐơn · {handovers.length} BBBG</strong></div>
      </div>

      <div className="mv-fp-tabs">
        {[
          { k: 'overview', l: '1. Thông tin Hợp đồng & Xe' },
          { k: 'finance', l: '2. Thanh toán, Cọc & Giá trị VAT' },
          { k: 'linked', l: `3. Hóa đơn & Bàn giao (${invoices.length + handovers.length})` },
          { k: 'edit', l: '4. Cập nhật Hợp đồng' }
        ].map(t => (
          <button key={t.k} type="button" className={`mv-fp-tab ${tab === t.k ? 'active' : ''}`} onClick={() => setTab(t.k)}>{t.l}</button>
        ))}
      </div>

      {tab === 'overview' && (
        <div className="mv-fp-grid-2">
          <div className="vc-card">
            <h3 className="mv-fp-card-title">Thông tin Khách hàng &amp; Pháp lý</h3>
            <div className="mv-detail-grid">
              <div className="mv-detail-item"><span className="mv-detail-k">Số hợp đồng</span><div className="mv-detail-v">{contract.contractNo}</div></div>
              <div className="mv-detail-item"><span className="mv-detail-k">Ngày ký</span><div className="mv-detail-v">{contract.contractDate}</div></div>
              <div className="mv-detail-item"><span className="mv-detail-k">Tên khách hàng</span><div className="mv-detail-v">{contract.customerName}</div></div>
              <div className="mv-detail-item"><span className="mv-detail-k">Số điện thoại</span><div className="mv-detail-v">{contract.customerPhone || '—'}</div></div>
              <div className="mv-detail-item"><span className="mv-detail-k">Mã khách hàng</span><div className="mv-detail-v">{contract.customerCode || '—'}</div></div>
              <div className="mv-detail-item"><span className="mv-detail-k">Hình thức mua</span><div className="mv-detail-v">{contract.contractType}</div></div>
              <div className="mv-detail-item"><span className="mv-detail-k">Đại lý bán</span><div className="mv-detail-v">{contract.dealerCode}</div></div>
              <div className="mv-detail-item"><span className="mv-detail-k">Nhân viên bán hàng</span><div className="mv-detail-v">{contract.salesPerson}</div></div>
            </div>
          </div>
          <div className="vc-card">
            <h3 className="mv-fp-card-title">Cấu hình Phương tiện Đặt mua</h3>
            <div className="mv-detail-grid">
              <div className="mv-detail-item full"><span className="mv-detail-k">Dòng xe / Phiên bản</span><div className="mv-detail-v">{contract.modelName}</div></div>
              <div className="mv-detail-item"><span className="mv-detail-k">Màu ngoại thất</span><div className="mv-detail-v">{contract.colorExtNameVN || '—'}</div></div>
              <div className="mv-detail-item"><span className="mv-detail-k">Số khung (VIN)</span><div className="mv-detail-v"><code>{contract.vin || 'Chưa phân bổ'}</code></div></div>
              <div className="mv-detail-item full"><span className="mv-detail-k">Tên hợp đồng</span><div className="mv-detail-v">{contract.contractName || `HĐMB ${contract.modelName}`}</div></div>
            </div>
          </div>
        </div>
      )}

      {tab === 'finance' && (
        <div className="vc-card">
          <h3 className="mv-fp-card-title">Cơ cấu Giá trị Hợp đồng, Khuyến mại &amp; Tiến độ Thu cọc</h3>
          <div className="mv-detail-grid" style={{ marginBottom: 16 }}>
            <div className="mv-detail-item"><span className="mv-detail-k">Giá trị trước thuế VAT</span><div className="mv-detail-v">{fmtVnd(contract.subTotalBeforeVat)}</div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Thuế GTGT (VAT)</span><div className="mv-detail-v">{fmtVnd(contract.vatAmount)}</div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Tổng giá trị sau VAT</span><div className="mv-detail-v" style={{ color: '#1d4ed8' }}>{fmtVnd(contract.totalAfterVat)}</div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Tiền đặt cọc đã thu</span><div className="mv-detail-v" style={{ color: '#059669' }}>{fmtVnd(contract.depositAmount)}</div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Ưu đãi / Khuyến mại</span><div className="mv-detail-v">{fmtVnd(contract.promoAmount)}</div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Phí đăng ký / Lăn bánh</span><div className="mv-detail-v">{fmtVnd(contract.regFee)}</div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Chi phí khác</span><div className="mv-detail-v">{fmtVnd(contract.otherCost)}</div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Số tiền còn phải thu</span><div className="mv-detail-v" style={{ color: '#d97706' }}>{fmtVnd(remainVal)}</div></div>
          </div>
          <div style={{ fontSize: 13, marginBottom: 6, display: 'flex', justifyContent: 'space-between' }}>
            <span>Tỷ lệ thanh toán / Đặt cọc</span>
            <strong>{depositPct}%</strong>
          </div>
          <div className="mv-progress"><div className="mv-progress-bar" style={{ width: `${depositPct}%` }} /></div>
        </div>
      )}

      {tab === 'linked' && (
        <div className="mv-fp-grid-2">
          <div className="vc-card">
            <h3 className="mv-fp-card-title">Hóa đơn Bán xe liên kết ({invoices.length})</h3>
            {invoices.length === 0 ? (
              <div style={{ color: '#64748b', fontSize: 13 }}>Chưa xuất hóa đơn bán xe cho hợp đồng này.</div>
            ) : (
              <div className="vc-table-wrap">
                <table className="vc-table" data-no-row-detail="true">
                  <thead><tr><th>Số HĐơn</th><th>Ngày</th><th>Tổng thanh toán</th><th>Trạng thái</th></tr></thead>
                  <tbody>
                    {invoices.map(i => (
                      <tr key={i.id}><td><code>{i.invoiceNo}</code></td><td>{i.invoiceDate}</td><td><b>{fmtVnd(i.totalAmount)}</b></td><td><span className={STATUS_BADGE(i.status).className}>{i.status}</span></td></tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
          <div className="vc-card">
            <h3 className="mv-fp-card-title">Biên bản Bàn giao Xe (PDI) liên kết ({handovers.length})</h3>
            {handovers.length === 0 ? (
              <div style={{ color: '#64748b', fontSize: 13 }}>Chưa lập Biên bản Bàn giao cho hợp đồng này.</div>
            ) : (
              <div className="vc-table-wrap">
                <table className="vc-table" data-no-row-detail="true">
                  <thead><tr><th>Số BBBG</th><th>Ngày giao</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
                  <tbody>
                    {handovers.map(h => (
                      <tr key={h.id}>
                        <td><code>{h.handoverNo}</code></td>
                        <td>{h.handoverDate}</td>
                        <td><span className={STATUS_BADGE(h.status).className}>{h.status}</span></td>
                        <td>
                          <button type="button" className="vc-btn mv-btn-sm" onClick={() => onNavigatePath?.(`/handovers/${encodeURIComponent(h.handoverNo)}`)}>
                            Mở PDI →
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </div>
      )}

      {tab === 'edit' && (
        <form className="vc-card" onSubmit={e => { e.preventDefault(); saveContract(editForm); }}>
          <h3 className="mv-fp-card-title">Cập nhật thông tin Hợp đồng {contract.contractNo}</h3>
          <div className="mv-form-grid">
            <div className="mv-field"><label>Khách hàng</label><input className="vc-input" value={editForm.customerName || ''} onChange={e => setEditForm({ ...editForm, customerName: e.target.value })} required /></div>
            <div className="mv-field"><label>Số điện thoại</label><input className="vc-input" value={editForm.customerPhone || ''} onChange={e => setEditForm({ ...editForm, customerPhone: e.target.value })} /></div>
            <div className="mv-field"><label>Dòng xe</label><input className="vc-input" value={editForm.modelName || ''} onChange={e => setEditForm({ ...editForm, modelName: e.target.value })} /></div>
            <div className="mv-field"><label>Màu ngoại thất</label><input className="vc-input" value={editForm.colorExtNameVN || ''} onChange={e => setEditForm({ ...editForm, colorExtNameVN: e.target.value })} /></div>
            <div className="mv-field"><label>Số khung VIN</label><input className="vc-input" value={editForm.vin || ''} onChange={e => setEditForm({ ...editForm, vin: e.target.value })} /></div>
            <div className="mv-field"><label>Tiền đặt cọc (VNĐ)</label><input type="number" className="vc-input" value={editForm.depositAmount ?? 0} onChange={e => setEditForm({ ...editForm, depositAmount: e.target.value })} /></div>
            <div className="mv-field"><label>Tổng giá trị sau VAT (VNĐ)</label><input type="number" className="vc-input" value={editForm.totalAfterVat ?? 0} onChange={e => setEditForm({ ...editForm, totalAfterVat: e.target.value })} /></div>
            <div className="mv-field">
              <label>Trạng thái HĐ</label>
              <select className="vc-select" value={editForm.status || 'Signed'} onChange={e => setEditForm({ ...editForm, status: e.target.value })}>
                <option value="Draft">Draft (Nháp)</option>
                <option value="Signed">Signed (Đã ký)</option>
                <option value="Delivered">Delivered (Đã giao xe)</option>
                <option value="Cancelled">Cancelled (Đã hủy)</option>
              </select>
            </div>
          </div>
          <div style={{ marginTop: 14, display: 'flex', justifyContent: 'flex-end' }}>
            <button type="submit" className="vc-btn vc-btn-primary" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu cập nhật Hợp đồng'}</button>
          </div>
        </form>
      )}
    </div>
  );
}

/* ============================================================================
 * 2. HANDOVER DETAIL PAGE (WITH INTERACTIVE PDI CHECKLIST): /handovers/:handoverNo
 * ============================================================================ */
export function HandoverDetailPage({ handoverNo, onBack, onNavigatePath, onToast, onAfterMutate }) {
  const code = decodeURIComponent(handoverNo || '');
  const [tab, setTab] = useState('pdi');
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [handover, setHandover] = useState(null);
  const [checklist, setChecklist] = useState({});
  const [gifts, setGifts] = useState('');
  const [notes, setNotes] = useState('');
  const [testDrive, setTestDrive] = useState(true);

  const loadAll = useCallback(async () => {
    setLoading(true);
    try {
      const list = await apiGet('/api/idealer/handovers');
      const found = (list || []).find(
        x => String(x.handoverNo || '').toLowerCase() === code.toLowerCase() || String(x.id) === code
      ) || (list || [])[0] || null;
      setHandover(found);
      if (found) {
        const parsed = safeParseJson(found.checklistJson, {});
        const normalized = {};
        PDI_CHECKLIST_ITEMS.forEach(item => {
          normalized[item.key] = parsed[item.key] !== undefined ? Boolean(parsed[item.key]) : true;
        });
        setChecklist(normalized);
        setGifts(found.promotionalGifts || '');
        setNotes(found.otherNotes || '');
        setTestDrive(Boolean(found.flagTestDrive ?? true));
      }
    } catch (e) {
      onToast?.(e.message || 'Không tải được Biên bản Bàn giao.', true);
    } finally {
      setLoading(false);
    }
  }, [code, onToast]);

  useEffect(() => { loadAll(); }, [loadAll]);

  const passedCount = useMemo(() => PDI_CHECKLIST_ITEMS.filter(i => checklist[i.key]).length, [checklist]);
  const pdiPct = Math.round((passedCount / PDI_CHECKLIST_ITEMS.length) * 100);

  useVinaPageExport(
    handover ? {
      title: `Biên bản Bàn giao ${handover.handoverNo}`,
      onExportExcel: () => exportCurrentTable(
        'xlsx',
        `Checklist PDI — ${handover.handoverNo}`,
        ['STT', 'Nhóm', 'Hạng mục kiểm tra PDI', 'Kết quả'],
        PDI_CHECKLIST_ITEMS.map((item, idx) => [idx + 1, item.group, item.label, checklist[item.key] ? 'Đạt' : 'Cần kiểm tra lại']),
        `Xe ${handover.modelName} · VIN ${handover.vin} · KH ${handover.customerName}`,
        `pdi-${handover.handoverNo}`
      ),
      onExportPdf: () => {
        window.open(`/api/idealer/handovers/${handover.id}/pdf`, '_blank', 'noopener,noreferrer');
      }
    } : null,
    [handover, checklist]
  );

  const saveHandover = async (overrideStatus) => {
    if (!handover) return;
    setSaving(true);
    try {
      await apiPut(`/api/idealer/handovers/${handover.id}`, {
        ...handover,
        checklistJson: JSON.stringify(checklist),
        promotionalGifts: gifts,
        otherNotes: notes,
        flagTestDrive: testDrive,
        status: overrideStatus || handover.status
      });
      onToast?.(`Đã lưu Checklist PDI (${passedCount}/${PDI_CHECKLIST_ITEMS.length} Đạt) cho ${handover.handoverNo}.`);
      await loadAll();
      onAfterMutate?.();
    } catch (e) {
      onToast?.(e.message || 'Lưu biên bản thất bại.', true);
    } finally {
      setSaving(false);
    }
  };

  if (loading && !handover) return <div className="vc-card">Đang tải Biên bản Bàn giao {code}...</div>;
  if (!handover) {
    return (
      <div className="vc-card">
        <h3>Không tìm thấy Biên bản Bàn giao {code}</h3>
        <button type="button" className="vc-btn" onClick={onBack}>← Quay lại Danh sách Bàn giao</button>
      </div>
    );
  }

  const badge = STATUS_BADGE(handover.status);

  return (
    <div className="mv-fp-page">
      <div className="vc-card mv-fp-head">
        <div className="mv-fp-head-top">
          <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
            <button type="button" className="vc-btn mv-btn-sm" onClick={onBack}>← Biên bản Bàn giao</button>
            <span className="mv-code-pill">{handover.handoverNo}</span>
            <span className={badge.className}>{badge.text}</span>
            <span className={`mv-badge ${passedCount === PDI_CHECKLIST_ITEMS.length ? 'mv-badge-green' : 'mv-badge-amber'}`}>
              PDI {passedCount}/{PDI_CHECKLIST_ITEMS.length} Đạt ({pdiPct}%)
            </span>
          </div>
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
            <a href={`/api/idealer/handovers/${handover.id}/pdf`} target="_blank" rel="noopener noreferrer" className="vc-btn vc-btn-pdf mv-btn-sm">
              In PDF Biên bản
            </a>
            {handover.status !== 'Signed' && (
              <button type="button" className="vc-btn vc-btn-primary mv-btn-sm" disabled={saving} onClick={() => saveHandover('Signed')}>
                ✓ Ký xác nhận Bàn giao
              </button>
            )}
            <button type="button" className="vc-btn vc-btn-primary mv-btn-sm" disabled={saving} onClick={() => saveHandover()}>
              {saving ? 'Đang lưu...' : 'Lưu Checklist PDI'}
            </button>
          </div>
        </div>
        <h1 className="mv-section-title" style={{ marginTop: 8 }}>{handover.customerName} — {handover.modelName}</h1>
        <p className="mv-section-sub">
          HĐMB: <b>{handover.dlrContractNo}</b> · VIN: <code>{handover.vin}</code> · Số máy: <code>{handover.engineNo || '—'}</code> · Ngày bàn giao: <b>{handover.handoverDate}</b>
        </p>
      </div>

      <div className="mv-fp-tabs">
        {[
          { k: 'pdi', l: `1. Checklist PDI 11 Hạng mục (${passedCount}/${PDI_CHECKLIST_ITEMS.length})` },
          { k: 'info', l: '2. Thông tin Bàn giao & Xe' },
          { k: 'gifts', l: '3. Quà tặng, Lái thử & Ghi chú' },
          { k: 'contract', l: '4. Hợp đồng & In PDF Biên bản' }
        ].map(t => (
          <button key={t.k} type="button" className={`mv-fp-tab ${tab === t.k ? 'active' : ''}`} onClick={() => setTab(t.k)}>{t.l}</button>
        ))}
      </div>

      {tab === 'pdi' && (
        <div className="vc-card">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 10, marginBottom: 14 }}>
            <div>
              <h3 className="mv-fp-card-title" style={{ margin: 0 }}>Kiểm tra Chất lượng Trước Bàn giao (PDI — 11 Hạng mục)</h3>
              <div style={{ fontSize: 12.5, color: '#64748b', marginTop: 2 }}>
                Tích chọn từng hạng mục đạt chuẩn — dữ liệu đồng bộ trực tiếp vào Biên bản PDF và cơ sở dữ liệu
              </div>
            </div>
            <div style={{ display: 'flex', gap: 8 }}>
              <button
                type="button"
                className="vc-btn mv-btn-sm"
                onClick={() => {
                  const all = {};
                  PDI_CHECKLIST_ITEMS.forEach(i => { all[i.key] = true; });
                  setChecklist(all);
                }}
              >
                ✓ Chọn Đạt tất cả
              </button>
              <button type="button" className="vc-btn vc-btn-primary mv-btn-sm" disabled={saving} onClick={() => saveHandover()}>
                {saving ? 'Đang lưu...' : 'Lưu Checklist PDI'}
              </button>
            </div>
          </div>

          <div className="mv-progress" style={{ marginBottom: 16 }}>
            <div className="mv-progress-bar" style={{ width: `${pdiPct}%`, background: pdiPct === 100 ? '#16a34a' : '#2563eb' }} />
          </div>

          <div className="mv-pdi-grid">
            {PDI_CHECKLIST_ITEMS.map((item) => {
              const checked = Boolean(checklist[item.key]);
              return (
                <label key={item.key} className={`mv-pdi-item ${checked ? 'checked' : 'unchecked'}`}>
                  <input
                    type="checkbox"
                    checked={checked}
                    onChange={(e) => setChecklist(prev => ({ ...prev, [item.key]: e.target.checked }))}
                  />
                  <div style={{ flex: 1 }}>
                    <div className="mv-pdi-group">{item.group}</div>
                    <div className="mv-pdi-label">{item.label}</div>
                  </div>
                  <span className={`mv-badge ${checked ? 'mv-badge-green' : 'mv-badge-amber'}`}>
                    {checked ? 'Đạt ✓' : 'Kiểm tra lại'}
                  </span>
                </label>
              );
            })}
          </div>
        </div>
      )}

      {tab === 'info' && (
        <div className="mv-fp-grid-2">
          <div className="vc-card">
            <h3 className="mv-fp-card-title">Bên Giao (Đại lý) &amp; Bên Nhận (Khách hàng)</h3>
            <div className="mv-detail-grid">
              <div className="mv-detail-item"><span className="mv-detail-k">Đại lý bàn giao</span><div className="mv-detail-v">{handover.dealerName}</div></div>
              <div className="mv-detail-item"><span className="mv-detail-k">Đại diện ký giao</span><div className="mv-detail-v">{handover.authorizeSignCtrName || handover.userAuthorization || '—'}</div></div>
              <div className="mv-detail-item"><span className="mv-detail-k">Khách hàng nhận xe</span><div className="mv-detail-v">{handover.customerName}</div></div>
              <div className="mv-detail-item"><span className="mv-detail-k">SĐT khách hàng</span><div className="mv-detail-v">{handover.customerPhoneNo || '—'}</div></div>
              <div className="mv-detail-item full"><span className="mv-detail-k">Địa chỉ khách hàng</span><div className="mv-detail-v">{handover.customerAddress || '—'}</div></div>
            </div>
          </div>
          <div className="vc-card">
            <h3 className="mv-fp-card-title">Định danh Phương tiện Bàn giao</h3>
            <div className="mv-detail-grid">
              <div className="mv-detail-item full"><span className="mv-detail-k">Dòng xe</span><div className="mv-detail-v">{handover.modelName}</div></div>
              <div className="mv-detail-item"><span className="mv-detail-k">Màu ngoại thất</span><div className="mv-detail-v">{handover.colorExtNameVN || '—'}</div></div>
              <div className="mv-detail-item"><span className="mv-detail-k">Ngày bàn giao</span><div className="mv-detail-v">{handover.handoverDate}</div></div>
              <div className="mv-detail-item"><span className="mv-detail-k">Số khung (VIN)</span><div className="mv-detail-v"><code>{handover.vin}</code></div></div>
              <div className="mv-detail-item"><span className="mv-detail-k">Số máy (Engine No)</span><div className="mv-detail-v"><code>{handover.engineNo || '—'}</code></div></div>
            </div>
          </div>
        </div>
      )}

      {tab === 'gifts' && (
        <div className="vc-card">
          <h3 className="mv-fp-card-title">Quà tặng Khuyến mại, Lái thử Nghiệm thu &amp; Ghi chú Bàn giao</h3>
          <div className="mv-form-grid">
            <div className="mv-field full">
              <label>Danh mục Quà tặng / Phụ kiện bàn giao kèm xe</label>
              <input className="vc-input" value={gifts} onChange={e => setGifts(e.target.value)} placeholder="VD: Phim cách nhiệt, Thảm sàn 6D, Bộ sạc AC..." />
            </div>
            <div className="mv-field full">
              <label>Ghi chú hiện trạng bàn giao &amp; Giấy tờ gốc</label>
              <input className="vc-input" value={notes} onChange={e => setNotes(e.target.value)} placeholder="VD: Bàn giao đủ 2 chìa khóa thông minh, sổ bảo hành..." />
            </div>
            <div className="mv-field full">
              <label style={{ display: 'inline-flex', alignItems: 'center', gap: 8, cursor: 'pointer' }}>
                <input type="checkbox" checked={testDrive} onChange={e => setTestDrive(e.target.checked)} style={{ width: 18, height: 18 }} />
                <span>Khách hàng đã lái thử nghiệm thu vận hành xe trước khi ký biên bản bàn giao</span>
              </label>
            </div>
          </div>
          <div style={{ marginTop: 14, display: 'flex', justifyContent: 'flex-end' }}>
            <button type="button" className="vc-btn vc-btn-primary" disabled={saving} onClick={() => saveHandover()}>
              {saving ? 'Đang lưu...' : 'Lưu thông tin Quà tặng & Ghi chú'}
            </button>
          </div>
        </div>
      )}

      {tab === 'contract' && (
        <div className="vc-card">
          <h3 className="mv-fp-card-title">Liên kết Hợp đồng Mua bán &amp; Xuất Bản in Biên bản PDF</h3>
          <div className="mv-detail-grid" style={{ marginBottom: 16 }}>
            <div className="mv-detail-item"><span className="mv-detail-k">Số Hợp đồng liên kết</span><div className="mv-detail-v"><code>{handover.dlrContractNo || '—'}</code></div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Người ủy quyền bàn giao</span><div className="mv-detail-v">{handover.userAuthorization || handover.authorizeSignCtrName || '—'}</div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Trạng thái ký</span><div className="mv-detail-v"><span className={badge.className}>{badge.text}</span></div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Tỷ lệ đạt PDI</span><div className="mv-detail-v"><b>{passedCount}/{PDI_CHECKLIST_ITEMS.length} hạng mục ({pdiPct}%)</b></div></div>
          </div>
          <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap' }}>
            {handover.dlrContractNo && (
              <button type="button" className="vc-btn" onClick={() => onNavigatePath?.(`/contracts/${encodeURIComponent(handover.dlrContractNo)}`)}>
                Mở Hợp đồng {handover.dlrContractNo} →
              </button>
            )}
            <a href={`/api/idealer/handovers/${handover.id}/pdf`} target="_blank" rel="noopener noreferrer" className="vc-btn vc-btn-pdf">
              Tải / In PDF Biên bản Bàn giao Unicode
            </a>
          </div>
        </div>
      )}
    </div>
  );
}

/* ============================================================================
 * 3. BULLETIN DETAIL PAGE (PARSED VinListJson & PartListJson): /bulletins/:bulletinNo
 * ============================================================================ */
export function BulletinDetailPage({ bulletinNo, onBack, onToast, onAfterMutate }) {
  const code = decodeURIComponent(bulletinNo || '');
  const [tab, setTab] = useState('vins');
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [bulletin, setBulletin] = useState(null);
  const [vinRows, setVinRows] = useState([]);
  const [partRows, setPartRows] = useState([]);
  const [newVin, setNewVin] = useState({ vin: '', plateNo: '', modelCode: 'VLC-TCS', dealerCode: 'DL-HN01', repairStatus: 'Pending' });
  const [newPart, setNewPart] = useState({ productCodePart: '', productCodeUser: '', productNamePart: '', qty: 1 });

  const loadAll = useCallback(async () => {
    setLoading(true);
    try {
      const list = await apiGet('/api/skycic/bulletins');
      const found = (list || []).find(
        x => String(x.bulletinNo || '').toLowerCase() === code.toLowerCase() || String(x.id) === code
      ) || (list || [])[0] || null;
      setBulletin(found);
      if (found) {
        const vins = safeParseJson(found.vinListJson, []);
        const parts = safeParseJson(found.partListJson, []);
        setVinRows(Array.isArray(vins) ? vins : []);
        setPartRows(Array.isArray(parts) ? parts : []);
      }
    } catch (e) {
      onToast?.(e.message || 'Không tải được Bản tin kỹ thuật.', true);
    } finally {
      setLoading(false);
    }
  }, [code, onToast]);

  useEffect(() => { loadAll(); }, [loadAll]);

  useVinaPageExport(
    bulletin ? {
      title: `Bản tin Kỹ thuật ${bulletin.bulletinNo}`,
      onExportExcel: () => exportCurrentTable(
        'xlsx',
        `Danh sách VIN — ${bulletin.bulletinNo} (${bulletin.bulletinNoUser})`,
        ['Số VIN', 'Biển số', 'Model', 'Đại lý', 'Trạng thái xử lý'],
        vinRows.map(v => [v.vin || '—', v.plateNo || '—', v.modelCode || '—', v.dealerCode || '—', v.repairStatus || 'Pending']),
        bulletin.title,
        `bulletin-${bulletin.bulletinNo}`
      ),
      onExportPdf: () => exportCurrentTable(
        'pdf',
        `BẢN TIN KỸ THUẬT ${bulletin.bulletinNo}`,
        ['Số VIN', 'Biển số', 'Model', 'Đại lý', 'Trạng thái'],
        vinRows.map(v => [v.vin || '—', v.plateNo || '—', v.modelCode || '—', v.dealerCode || '—', v.repairStatus || 'Pending']),
        bulletin.title,
        `bulletin-${bulletin.bulletinNo}`
      )
    } : null,
    [bulletin, vinRows]
  );

  const persistBulletin = async (nextVins, nextParts, nextStatus) => {
    if (!bulletin) return;
    setSaving(true);
    try {
      await apiPut(`/api/skycic/bulletins/${bulletin.id}`, {
        ...bulletin,
        status: nextStatus || bulletin.status,
        vinListJson: JSON.stringify(nextVins),
        partListJson: JSON.stringify(nextParts),
        vinCount: nextVins.length,
        partCount: nextParts.length
      });
      onToast?.(`Đã cập nhật Bản tin ${bulletin.bulletinNo} (${nextVins.length} VIN, ${nextParts.length} phụ tùng).`);
      await loadAll();
      onAfterMutate?.();
    } catch (e) {
      onToast?.(e.message || 'Cập nhật bản tin thất bại.', true);
    } finally {
      setSaving(false);
    }
  };

  if (loading && !bulletin) return <div className="vc-card">Đang tải Bản tin kỹ thuật {code}...</div>;
  if (!bulletin) {
    return (
      <div className="vc-card">
        <h3>Không tìm thấy Bản tin kỹ thuật {code}</h3>
        <button type="button" className="vc-btn" onClick={onBack}>← Quay lại Danh sách Bản tin</button>
      </div>
    );
  }

  const completedVins = vinRows.filter(v => String(v.repairStatus || '').toLowerCase() === 'completed').length;
  const completionPct = vinRows.length > 0 ? Math.round((completedVins / vinRows.length) * 100) : 0;

  return (
    <div className="mv-fp-page">
      <div className="vc-card mv-fp-head">
        <div className="mv-fp-head-top">
          <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
            <button type="button" className="vc-btn mv-btn-sm" onClick={onBack}>← Bản tin Kỹ thuật</button>
            <span className="mv-code-pill">{bulletin.bulletinNo}</span>
            <span className="mv-badge mv-badge-blue">{bulletin.bulletinNoUser}</span>
            <span className={STATUS_BADGE(bulletin.bulletinType).className}>{bulletin.bulletinType}</span>
            <span className={STATUS_BADGE(bulletin.status).className}>{bulletin.status}</span>
          </div>
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
            {bulletin.status !== 'Published' && (
              <button type="button" className="vc-btn vc-btn-primary mv-btn-sm" disabled={saving} onClick={() => persistBulletin(vinRows, partRows, 'Published')}>
                Phát hành (Published)
              </button>
            )}
            {bulletin.status === 'Published' && (
              <button type="button" className="vc-btn mv-btn-sm" disabled={saving} onClick={() => persistBulletin(vinRows, partRows, 'Closed')}>
                Đóng chiến dịch (Closed)
              </button>
            )}
          </div>
        </div>
        <h1 className="mv-section-title" style={{ marginTop: 8 }}>{bulletin.title}</h1>
        <p className="mv-section-sub">
          Hết hạn: <b>{bulletin.dateExpired || '—'}</b> · Người lập: <b>{bulletin.createdBy}</b> · Tài liệu: <code>{bulletin.fileNameAttachment || '—'}</code>
        </p>
      </div>

      <div className="mv-mini-kpis">
        <div className="mv-mini-kpi"><span className="mv-mini-kpi-label">Tổng số VIN ảnh hưởng</span><strong className="mv-mini-kpi-val">{fmtNum(vinRows.length)} xe</strong></div>
        <div className="mv-mini-kpi"><span className="mv-mini-kpi-label">Đã hoàn thành xử lý</span><strong className="mv-mini-kpi-val" style={{ color: '#059669' }}>{completedVins} / {vinRows.length} ({completionPct}%)</strong></div>
        <div className="mv-mini-kpi"><span className="mv-mini-kpi-label">Phụ tùng chiến dịch</span><strong className="mv-mini-kpi-val" style={{ color: '#1d4ed8' }}>{fmtNum(partRows.length)} mã PT</strong></div>
        <div className="mv-mini-kpi"><span className="mv-mini-kpi-label">Ngày hết hạn</span><strong className="mv-mini-kpi-val">{bulletin.dateExpired || '—'}</strong></div>
      </div>

      <div className="mv-fp-tabs">
        {[
          { k: 'vins', l: `1. Danh sách VIN ảnh hưởng (${vinRows.length})` },
          { k: 'parts', l: `2. Phụ tùng Chiến dịch (${partRows.length})` },
          { k: 'overview', l: '3. Thông tin Bản tin & Phạm vi' },
          { k: 'governance', l: '4. Tài liệu & Quản trị phát hành' }
        ].map(t => (
          <button key={t.k} type="button" className={`mv-fp-tab ${tab === t.k ? 'active' : ''}`} onClick={() => setTab(t.k)}>{t.l}</button>
        ))}
      </div>

      {tab === 'vins' && (
        <>
          <div className="vc-card">
            <h3 className="mv-fp-card-title">Bảng Danh sách Số khung VIN bị ảnh hưởng (Btl_Bulletin_VIN — {vinRows.length} xe)</h3>
            <div className="vc-table-wrap">
              <table className="vc-table" data-no-row-detail="true">
                <thead>
                  <tr><th>#</th><th>Số khung (VIN)</th><th>Biển số</th><th>Model</th><th>Đại lý phụ trách</th><th>Trạng thái xử lý</th><th>Thao tác</th></tr>
                </thead>
                <tbody>
                  {vinRows.length === 0 && <tr><td colSpan={7} style={{ textAlign: 'center', color: '#64748b' }}>Chưa có xe VIN nào trong chiến dịch này.</td></tr>}
                  {vinRows.map((v, idx) => (
                    <tr key={`${v.vin}-${idx}`}>
                      <td>{idx + 1}</td>
                      <td><code><b>{v.vin}</b></code></td>
                      <td>{v.plateNo || '—'}</td>
                      <td><code>{v.modelCode || '—'}</code></td>
                      <td>{v.dealerCode || '—'}</td>
                      <td><span className={STATUS_BADGE(v.repairStatus || 'Pending').className}>{v.repairStatus || 'Pending'}</span></td>
                      <td>
                        <div className="mv-row-actions">
                          {v.repairStatus !== 'Completed' && (
                            <button
                              type="button"
                              className="vc-btn vc-btn-primary mv-btn-sm"
                              disabled={saving}
                              onClick={() => {
                                const next = vinRows.map((row, i) => i === idx ? { ...row, repairStatus: 'Completed' } : row);
                                persistBulletin(next, partRows);
                              }}
                            >
                              ✓ Hoàn tất
                            </button>
                          )}
                          <button
                            type="button"
                            className="vc-btn mv-btn-sm"
                            style={{ color: '#b91c1c', borderColor: '#fecaca' }}
                            disabled={saving}
                            onClick={() => persistBulletin(vinRows.filter((_, i) => i !== idx), partRows)}
                          >
                            Gỡ
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>

          <form
            className="vc-card"
            onSubmit={e => {
              e.preventDefault();
              if (!newVin.vin.trim()) return;
              const next = [...vinRows, { ...newVin, vin: newVin.vin.trim().toUpperCase() }];
              setNewVin({ vin: '', plateNo: '', modelCode: 'VLC-TCS', dealerCode: 'DL-HN01', repairStatus: 'Pending' });
              persistBulletin(next, partRows);
            }}
          >
            <h3 className="mv-fp-card-title">+ Bổ sung Số khung VIN vào Bản tin</h3>
            <div className="mv-form-grid">
              <div className="mv-field"><label>Số khung (VIN) *</label><input className="vc-input" required value={newVin.vin} onChange={e => setNewVin({ ...newVin, vin: e.target.value })} placeholder="VD: RLUCN81BDPN009999" /></div>
              <div className="mv-field"><label>Biển số</label><input className="vc-input" value={newVin.plateNo} onChange={e => setNewVin({ ...newVin, plateNo: e.target.value })} placeholder="VD: 30K-888.99" /></div>
              <div className="mv-field"><label>Mã Model</label><input className="vc-input" value={newVin.modelCode} onChange={e => setNewVin({ ...newVin, modelCode: e.target.value })} /></div>
              <div className="mv-field"><label>Mã Đại lý</label><input className="vc-input" value={newVin.dealerCode} onChange={e => setNewVin({ ...newVin, dealerCode: e.target.value })} /></div>
            </div>
            <div style={{ marginTop: 12 }}><button type="submit" className="vc-btn vc-btn-primary" disabled={saving}>+ Thêm VIN vào danh sách</button></div>
          </form>
        </>
      )}

      {tab === 'parts' && (
        <>
          <div className="vc-card">
            <h3 className="mv-fp-card-title">Danh mục Phụ tùng / Vật tư Chiến dịch (Btl_BulletinPart — {partRows.length} mã)</h3>
            <div className="vc-table-wrap">
              <table className="vc-table" data-no-row-detail="true">
                <thead>
                  <tr><th>#</th><th>Mã PT hệ thống</th><th>Mã PT hiển thị</th><th>Tên Phụ tùng / Bộ Kit</th><th style={{ textAlign: 'right' }}>Định mức SL</th><th>Thao tác</th></tr>
                </thead>
                <tbody>
                  {partRows.length === 0 && <tr><td colSpan={6} style={{ textAlign: 'center', color: '#64748b' }}>Chưa cấu hình phụ tùng cho bản tin này.</td></tr>}
                  {partRows.map((p, idx) => (
                    <tr key={`${p.productCodePart}-${idx}`}>
                      <td>{idx + 1}</td>
                      <td><code><b>{p.productCodePart || '—'}</b></code></td>
                      <td><code>{p.productCodeUser || '—'}</code></td>
                      <td>{p.productNamePart || '—'}</td>
                      <td style={{ textAlign: 'right', fontWeight: 700 }}>{fmtNum(p.qty ?? 1)}</td>
                      <td>
                        <button
                          type="button"
                          className="vc-btn mv-btn-sm"
                          style={{ color: '#b91c1c', borderColor: '#fecaca' }}
                          disabled={saving}
                          onClick={() => persistBulletin(vinRows, partRows.filter((_, i) => i !== idx))}
                        >
                          Xóa
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>

          <form
            className="vc-card"
            onSubmit={e => {
              e.preventDefault();
              if (!newPart.productCodePart.trim()) return;
              const next = [...partRows, { ...newPart, qty: Number(newPart.qty || 1) }];
              setNewPart({ productCodePart: '', productCodeUser: '', productNamePart: '', qty: 1 });
              persistBulletin(vinRows, next);
            }}
          >
            <h3 className="mv-fp-card-title">+ Bổ sung Phụ tùng Chiến dịch</h3>
            <div className="mv-form-grid">
              <div className="mv-field"><label>Mã PT hệ thống *</label><input className="vc-input" required value={newPart.productCodePart} onChange={e => setNewPart({ ...newPart, productCodePart: e.target.value })} placeholder="VD: PT-ECU-8810" /></div>
              <div className="mv-field"><label>Mã PT hiển thị</label><input className="vc-input" value={newPart.productCodeUser} onChange={e => setNewPart({ ...newPart, productCodeUser: e.target.value })} placeholder="VD: ECU-2601" /></div>
              <div className="mv-field"><label>Tên phụ tùng *</label><input className="vc-input" required value={newPart.productNamePart} onChange={e => setNewPart({ ...newPart, productNamePart: e.target.value })} placeholder="VD: Cảm biến áp suất nhiên liệu" /></div>
              <div className="mv-field"><label>Định mức SL</label><input type="number" min="1" className="vc-input" value={newPart.qty} onChange={e => setNewPart({ ...newPart, qty: e.target.value })} /></div>
            </div>
            <div style={{ marginTop: 12 }}><button type="submit" className="vc-btn vc-btn-primary" disabled={saving}>+ Thêm Phụ tùng</button></div>
          </form>
        </>
      )}

      {tab === 'overview' && (
        <div className="vc-card">
          <h3 className="mv-fp-card-title">Chi tiết Bản tin Kỹ thuật</h3>
          <div className="mv-detail-grid">
            <div className="mv-detail-item"><span className="mv-detail-k">Số bản tin hệ thống</span><div className="mv-detail-v"><code>{bulletin.bulletinNo}</code></div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Mã TBKT hiển thị</span><div className="mv-detail-v"><code>{bulletin.bulletinNoUser}</code></div></div>
            <div className="mv-detail-item full"><span className="mv-detail-k">Tiêu đề chiến dịch</span><div className="mv-detail-v">{bulletin.title}</div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Phân loại</span><div className="mv-detail-v"><span className={STATUS_BADGE(bulletin.bulletinType).className}>{bulletin.bulletinType}</span></div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Trạng thái phát hành</span><div className="mv-detail-v"><span className={STATUS_BADGE(bulletin.status).className}>{bulletin.status}</span></div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Ngày hết hạn</span><div className="mv-detail-v">{bulletin.dateExpired || '—'}</div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Người lập / KTV</span><div className="mv-detail-v">{bulletin.createdBy}</div></div>
            <div className="mv-detail-item full"><span className="mv-detail-k">Ghi chú kỹ thuật &amp; Phạm vi áp dụng</span><div className="mv-detail-v">{bulletin.remark || '—'}</div></div>
          </div>
        </div>
      )}

      {tab === 'governance' && (
        <div className="vc-card">
          <h3 className="mv-fp-card-title">Tài liệu Hướng dẫn &amp; Kiểm soát Phát hành</h3>
          <div className="mv-detail-grid" style={{ marginBottom: 16 }}>
            <div className="mv-detail-item"><span className="mv-detail-k">Tệp hướng dẫn kỹ thuật</span><div className="mv-detail-v"><code>{bulletin.fileNameAttachment || 'Chưa đính kèm'}</code></div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Cập nhật lần cuối (UTC)</span><div className="mv-detail-v">{bulletin.updatedAtUtc || '—'}</div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Tiến độ xử lý toàn mạng lưới</span><div className="mv-detail-v"><b>{completedVins}/{vinRows.length} VIN ({completionPct}%)</b></div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Số mã phụ tùng kèm theo</span><div className="mv-detail-v"><b>{partRows.length} mã</b></div></div>
          </div>
          <div className="mv-progress"><div className="mv-progress-bar" style={{ width: `${completionPct}%`, background: '#16a34a' }} /></div>
        </div>
      )}
    </div>
  );
}

/* ============================================================================
 * 4. GUARANTEE CLAIM DETAIL PAGE: /guarantees/:carGrtNo
 * ============================================================================ */
export function GuaranteeDetailPage({ carGrtNo, onBack, onNavigatePath, onToast, onAfterMutate }) {
  const code = decodeURIComponent(carGrtNo || '');
  const [tab, setTab] = useState('overview');
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [claim, setClaim] = useState(null);
  const [relatedBulletins, setRelatedBulletins] = useState([]);
  const [editAmount, setEditAmount] = useState(0);
  const [editDesc, setEditDesc] = useState('');

  const loadAll = useCallback(async () => {
    setLoading(true);
    try {
      const [gList, bList] = await Promise.all([
        apiGet('/api/skycic/guarantees'),
        apiGet('/api/skycic/bulletins').catch(() => [])
      ]);
      const found = (gList || []).find(
        x => String(x.carGrtNo || '').toLowerCase() === code.toLowerCase() || String(x.id) === code
      ) || (gList || [])[0] || null;
      setClaim(found);
      if (found) {
        setEditAmount(Number(found.claimAmount || 0));
        setEditDesc(found.issueDesc || '');
        const vin = String(found.vin || '').toLowerCase();
        const grp = String(found.productGrpCode || '').toLowerCase();
        setRelatedBulletins((bList || []).filter(b =>
          (vin && String(b.vinListJson || '').toLowerCase().includes(vin)) ||
          (grp && String(b.vinListJson || '').toLowerCase().includes(grp))
        ));
      }
    } catch (e) {
      onToast?.(e.message || 'Không tải được Hồ sơ Bảo hành.', true);
    } finally {
      setLoading(false);
    }
  }, [code, onToast]);

  useEffect(() => { loadAll(); }, [loadAll]);

  useVinaPageExport(
    claim ? {
      title: `Hồ sơ Bảo hành ${claim.carGrtNo}`,
      onExportExcel: () => exportCurrentTable(
        'xlsx',
        `Hồ sơ Bảo hành Xe ${claim.carGrtNo}`,
        ['Trường thông tin', 'Giá trị'],
        [
          ['Số phiếu bảo hành', claim.carGrtNo],
          ['Biển số', claim.plateNo],
          ['Số VIN', claim.vin],
          ['Dòng xe', claim.productGrpCode],
          ['Đại lý', claim.dealerCode],
          ['Mô tả hư hỏng', claim.issueDesc],
          ['Chi phí đề xuất', fmtVnd(claim.claimAmount)],
          ['Trạng thái', claim.claimStatus]
        ],
        `Đại lý ${claim.dealerCode}`,
        `bao-hanh-${claim.carGrtNo}`
      ),
      onExportPdf: () => exportCurrentTable(
        'pdf',
        `HỒ SƠ BẢO HÀNH XE — ${claim.carGrtNo}`,
        ['Hạng mục', 'Nội dung'],
        [
          ['Số phiếu / Trạng thái', `${claim.carGrtNo} · ${claim.claimStatus}`],
          ['Biển số / VIN', `${claim.plateNo} · ${claim.vin}`],
          ['Đại lý / Dòng xe', `${claim.dealerCode} · ${claim.productGrpCode}`],
          ['Chi phí đề xuất', fmtVnd(claim.claimAmount)],
          ['Triệu chứng hư hỏng', claim.issueDesc]
        ],
        `Đại lý ${claim.dealerCode}`,
        `bao-hanh-${claim.carGrtNo}`
      )
    } : null,
    [claim]
  );

  const updateClaim = async (patch) => {
    if (!claim) return;
    setSaving(true);
    try {
      await apiPut(`/api/skycic/guarantees/${claim.id}`, {
        ...claim,
        ...patch,
        claimAmount: Number((patch.claimAmount ?? claim.claimAmount) || 0)
      });
      onToast?.(`Đã cập nhật hồ sơ bảo hành ${claim.carGrtNo}.`);
      await loadAll();
      onAfterMutate?.();
    } catch (e) {
      onToast?.(e.message || 'Cập nhật hồ sơ bảo hành thất bại.', true);
    } finally {
      setSaving(false);
    }
  };

  if (loading && !claim) return <div className="vc-card">Đang tải Hồ sơ Bảo hành {code}...</div>;
  if (!claim) {
    return (
      <div className="vc-card">
        <h3>Không tìm thấy Hồ sơ Bảo hành {code}</h3>
        <button type="button" className="vc-btn" onClick={onBack}>← Quay lại Danh sách Bảo hành</button>
      </div>
    );
  }

  const badge = STATUS_BADGE(claim.claimStatus);

  return (
    <div className="mv-fp-page">
      <div className="vc-card mv-fp-head">
        <div className="mv-fp-head-top">
          <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
            <button type="button" className="vc-btn mv-btn-sm" onClick={onBack}>← Bảo hành Xe</button>
            <span className="mv-code-pill">{claim.carGrtNo}</span>
            <span className={badge.className}>{badge.text}</span>
            <span className="mv-badge mv-badge-blue">{claim.dealerCode}</span>
          </div>
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
            {claim.claimStatus === 'Pending' && (
              <button type="button" className="vc-btn vc-btn-primary mv-btn-sm" disabled={saving} onClick={() => updateClaim({ claimStatus: 'Approved' })}>
                ✓ Duyệt Bảo hành (Approved)
              </button>
            )}
            {claim.claimStatus !== 'Completed' && (
              <button type="button" className="vc-btn vc-btn-primary mv-btn-sm" disabled={saving} onClick={() => updateClaim({ claimStatus: 'Completed' })}>
                ✓ Quyết toán Hoàn tất (Completed)
              </button>
            )}
          </div>
        </div>
        <h1 className="mv-section-title" style={{ marginTop: 8 }}>{claim.plateNo} — {claim.productGrpCode}</h1>
        <p className="mv-section-sub">
          VIN: <code>{claim.vin}</code> · Đại lý tiếp nhận: <b>{claim.dealerCode}</b> · Chi phí đề xuất: <b>{fmtVnd(claim.claimAmount)}</b>
        </p>
      </div>

      <div className="mv-fp-tabs">
        {[
          { k: 'overview', l: '1. Hồ sơ Xe & Triệu chứng' },
          { k: 'cost', l: '2. Thẩm định Chi phí Bảo hành' },
          { k: 'bulletins', l: `3. Bản tin Kỹ thuật / VIN liên quan (${relatedBulletins.length})` },
          { k: 'approval', l: '4. Phê duyệt & Quyết toán' }
        ].map(t => (
          <button key={t.k} type="button" className={`mv-fp-tab ${tab === t.k ? 'active' : ''}`} onClick={() => setTab(t.k)}>{t.l}</button>
        ))}
      </div>

      {tab === 'overview' && (
        <div className="vc-card">
          <h3 className="mv-fp-card-title">Thông tin Phương tiện &amp; Mô tả Hư hỏng</h3>
          <div className="mv-detail-grid">
            <div className="mv-detail-item"><span className="mv-detail-k">Số phiếu bảo hành</span><div className="mv-detail-v"><code>{claim.carGrtNo}</code></div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Trạng thái duyệt</span><div className="mv-detail-v"><span className={badge.className}>{badge.text}</span></div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Biển số xe</span><div className="mv-detail-v"><b>{claim.plateNo}</b></div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Số khung VIN</span><div className="mv-detail-v"><code>{claim.vin}</code></div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Hãng / Dòng xe</span><div className="mv-detail-v">{claim.brandCode || 'VELOCA'} · {claim.productGrpCode}</div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Đại lý tiếp nhận</span><div className="mv-detail-v">{claim.dealerCode}</div></div>
            <div className="mv-detail-item full"><span className="mv-detail-k">Mô tả triệu chứng kỹ thuật</span><div className="mv-detail-v">{claim.issueDesc}</div></div>
          </div>
        </div>
      )}

      {tab === 'cost' && (
        <form
          className="vc-card"
          onSubmit={e => {
            e.preventDefault();
            updateClaim({ claimAmount: editAmount, issueDesc: editDesc });
          }}
        >
          <h3 className="mv-fp-card-title">Thẩm định Dự toán &amp; Chẩn đoán Bảo hành</h3>
          <div className="mv-form-grid">
            <div className="mv-field">
              <label>Chi phí bảo hành thẩm định (VNĐ)</label>
              <input type="number" className="vc-input" value={editAmount} onChange={e => setEditAmount(e.target.value)} />
            </div>
            <div className="mv-field">
              <label>Giá trị hiển thị</label>
              <input className="vc-input" disabled value={fmtVnd(editAmount)} />
            </div>
            <div className="mv-field full">
              <label>Kết luận chẩn đoán kỹ thuật</label>
              <input className="vc-input" value={editDesc} onChange={e => setEditDesc(e.target.value)} required />
            </div>
          </div>
          <div style={{ marginTop: 14, display: 'flex', justifyContent: 'flex-end' }}>
            <button type="submit" className="vc-btn vc-btn-primary" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu thẩm định chi phí'}</button>
          </div>
        </form>
      )}

      {tab === 'bulletins' && (
        <div className="vc-card">
          <h3 className="mv-fp-card-title">Bản tin Kỹ thuật &amp; Chiến dịch Triệu hồi liên quan tới VIN {claim.vin} ({relatedBulletins.length})</h3>
          {relatedBulletins.length === 0 ? (
            <div style={{ color: '#64748b', fontSize: 13 }}>Xe không nằm trong danh sách triệu hồi kỹ thuật mở nào.</div>
          ) : (
            <div className="vc-table-wrap">
              <table className="vc-table" data-no-row-detail="true">
                <thead><tr><th>Số bản tin</th><th>Mã TBKT</th><th>Tiêu đề</th><th>Loại</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
                <tbody>
                  {relatedBulletins.map(b => (
                    <tr key={b.id}>
                      <td><code><b>{b.bulletinNo}</b></code></td>
                      <td><code>{b.bulletinNoUser}</code></td>
                      <td>{b.title}</td>
                      <td><span className={STATUS_BADGE(b.bulletinType).className}>{b.bulletinType}</span></td>
                      <td><span className={STATUS_BADGE(b.status).className}>{b.status}</span></td>
                      <td>
                        <button type="button" className="vc-btn mv-btn-sm" onClick={() => onNavigatePath?.(`/bulletins/${encodeURIComponent(b.bulletinNo)}`)}>
                          Mở Bản tin →
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}

      {tab === 'approval' && (
        <div className="vc-card">
          <h3 className="mv-fp-card-title">Quy trình Phê duyệt &amp; Quyết toán Đại lý</h3>
          <div className="mv-detail-grid" style={{ marginBottom: 16 }}>
            <div className="mv-detail-item"><span className="mv-detail-k">Trạng thái hiện tại</span><div className="mv-detail-v"><span className={badge.className}>{badge.text}</span></div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Tổng chi phí quyết toán</span><div className="mv-detail-v" style={{ color: '#1d4ed8' }}>{fmtVnd(claim.claimAmount)}</div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Thời điểm tạo hồ sơ (UTC)</span><div className="mv-detail-v">{claim.createdAtUtc || '—'}</div></div>
            <div className="mv-detail-item"><span className="mv-detail-k">Đại lý hưởng quyết toán</span><div className="mv-detail-v">{claim.dealerCode}</div></div>
          </div>
          <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap' }}>
            <button type="button" className="vc-btn" disabled={saving || claim.claimStatus === 'Pending'} onClick={() => updateClaim({ claimStatus: 'Pending' })}>Chuyển Chờ duyệt (Pending)</button>
            <button type="button" className="vc-btn vc-btn-primary" disabled={saving || claim.claimStatus === 'Approved'} onClick={() => updateClaim({ claimStatus: 'Approved' })}>Duyệt Hồ sơ (Approved)</button>
            <button type="button" className="vc-btn vc-btn-primary" disabled={saving || claim.claimStatus === 'Completed'} onClick={() => updateClaim({ claimStatus: 'Completed' })}>Quyết toán Hoàn tất (Completed)</button>
          </div>
        </div>
      )}
    </div>
  );
}
