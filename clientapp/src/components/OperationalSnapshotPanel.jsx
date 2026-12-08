import React, { useEffect, useState } from 'react';
import { apiGet, fmtVnd } from '../api.js';
import { STATUS_BADGE } from '../config/moduleSchemas.js';

const TABS = [
  { key: 'contracts', label: 'Hợp đồng iDealer', endpoint: '/api/idealer/contracts' },
  { key: 'bulletins', label: 'Bản tin Skycic VIN', endpoint: '/api/skycic/bulletins' },
  { key: 'insurances', label: 'Bảo hiểm & Tái tục', endpoint: '/api/skycic/insurances' },
  { key: 'tickets', label: 'eTicket & SLA Portal', endpoint: '/api/portal/tickets' }
];

export function OperationalSnapshotPanel({ onNavigate }) {
  const [activeTab, setActiveTab] = useState('contracts');
  const [rowsByTab, setRowsByTab] = useState({});
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    let cancelled = false;
    const current = TABS.find((t) => t.key === activeTab);
    if (!current || rowsByTab[activeTab]) return undefined;

    setLoading(true);
    apiGet(current.endpoint)
      .then((data) => {
        if (!cancelled) {
          setRowsByTab((prev) => ({ ...prev, [activeTab]: Array.isArray(data) ? data : [] }));
        }
      })
      .catch(() => {})
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [activeTab, rowsByTab]);

  const rows = (rowsByTab[activeTab] || []).slice(0, 6);

  return (
    <div className="vc-card">
      <div style={{ display: 'flex', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'center', gap: '10px', marginBottom: '12px' }}>
        <div>
          <h3 style={{ margin: 0, fontSize: '15.5px', color: '#0f172a' }}>
            Luồng Giao dịch Trực tiếp Theo Phân hệ (Live Operations Feed)
          </h3>
          <div style={{ fontSize: '12px', color: '#64748b' }}>
            Chuyển nhanh giữa 4 luồng dữ liệu sống &amp; bấm nút mở chi tiết xử lý
          </div>
        </div>
        <button type="button" className="vc-btn vc-btn-primary mv-btn-sm" onClick={() => onNavigate?.(activeTab)}>
          Mở toàn bộ phân hệ →
        </button>
      </div>

      <div className="mv-subtab-strip" role="tablist" aria-label="Luồng giao dịch trực tiếp" style={{ marginBottom: '12px' }}>
        {TABS.map((t) => (
          <button
            key={t.key}
            type="button"
            role="tab"
            aria-selected={activeTab === t.key}
            className={`mv-subtab-btn ${activeTab === t.key ? 'active' : ''}`}
            onClick={() => setActiveTab(t.key)}
          >
            {t.label}
          </button>
        ))}
      </div>

      <div className="vc-table-wrap table-wrap">
        <table className="vc-table">
          <thead>
            {activeTab === 'contracts' && (
              <tr><th>Số HĐ</th><th>Khách hàng</th><th>Dòng xe</th><th className="vc-cell-num">Giá trị VAT</th><th>Trạng thái</th></tr>
            )}
            {activeTab === 'bulletins' && (
              <tr><th>Mã TBKT</th><th>Tiêu đề bản tin</th><th>Loại</th><th>Hết hạn</th><th>Trạng thái</th></tr>
            )}
            {activeTab === 'insurances' && (
              <tr><th>Số HĐ BH</th><th>Biển số / VIN</th><th>Khách hàng</th><th>Hết hạn</th><th>Tái tục</th></tr>
            )}
            {activeTab === 'tickets' && (
              <tr><th>Mã Ticket</th><th>Yêu cầu hỗ trợ</th><th>Khách hàng</th><th>Mức SLA</th><th>Trạng thái</th></tr>
            )}
          </thead>
          <tbody>
            {loading && rows.length === 0 ? (
              <tr><td colSpan={5} style={{ textAlign: 'center', padding: '18px', color: '#64748b' }}>Đang nạp dữ liệu trực tiếp...</td></tr>
            ) : rows.length === 0 ? (
              <tr><td colSpan={5} style={{ textAlign: 'center', padding: '18px', color: '#64748b' }}>Chưa có bản ghi.</td></tr>
            ) : rows.map((r) => {
              if (activeTab === 'contracts') {
                const b = STATUS_BADGE(r.status);
                return (
                  <tr key={r.id} style={{ cursor: 'pointer' }} onClick={() => onNavigate?.('contracts')}>
                    <td className="vc-cell-nowrap"><strong>{r.contractNo}</strong></td>
                    <td>{r.customerName}</td>
                    <td>{r.modelName}</td>
                    <td className="vc-cell-num">{fmtVnd(r.totalAfterVat)}</td>
                    <td><span className={b.className}>{b.text}</span></td>
                  </tr>
                );
              }
              if (activeTab === 'bulletins') {
                const b = STATUS_BADGE(r.status);
                return (
                  <tr key={r.id} style={{ cursor: 'pointer' }} onClick={() => onNavigate?.('bulletins')}>
                    <td className="vc-cell-nowrap"><strong>{r.bulletinNoUser || r.bulletinNo}</strong></td>
                    <td>{r.title}</td>
                    <td>{r.bulletinType}</td>
                    <td className="vc-cell-nowrap">{r.dateExpired}</td>
                    <td><span className={b.className}>{b.text}</span></td>
                  </tr>
                );
              }
              if (activeTab === 'insurances') {
                const b = STATUS_BADGE(r.renewalStatus, r.renewalStatus === '1' ? 'Đã tái tục' : 'Chờ tái tục');
                return (
                  <tr key={r.id} style={{ cursor: 'pointer' }} onClick={() => onNavigate?.('insurances')}>
                    <td className="vc-cell-nowrap"><strong>{r.insContractNo}</strong></td>
                    <td className="vc-cell-nowrap">{r.plateNo} · {r.vin}</td>
                    <td>{r.customerName}</td>
                    <td className="vc-cell-nowrap">{r.insEndDate}</td>
                    <td><span className={b.className}>{b.text}</span></td>
                  </tr>
                );
              }
              const b = STATUS_BADGE(r.ticketStatus);
              return (
                <tr key={r.id} style={{ cursor: 'pointer' }} onClick={() => onNavigate?.('tickets')}>
                  <td className="vc-cell-nowrap"><strong>{r.ticketCode}</strong></td>
                  <td>{r.ticketName}</td>
                  <td>{r.customerName}</td>
                  <td className="vc-cell-nowrap">{r.slaLevel}</td>
                  <td><span className={b.className}>{b.text}</span></td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
    </div>
  );
}
