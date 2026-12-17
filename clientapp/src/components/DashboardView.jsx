import React, { useMemo } from 'react';
import { downloadExport, fmtNum, fmtVnd } from '../api.js';
import { VELOCA_STAGES } from '../config/moduleSchemas.js';
import { VinaWorkflowMap, useVinaPageExport } from '../vinacore-ui/index.js';
import { OperationalSnapshotPanel } from './OperationalSnapshotPanel.jsx';

export function DashboardView({ data, loading, onNavigate, onRunPriceSync, runningSync }) {
  useVinaPageExport(
    {
      title: 'Báo cáo Điều hành Hệ sinh thái MiniVeloca (BI 360°)',
      onExportExcel: () =>
        downloadExport('/api/export/excel?module=dashboard', 'miniveloca-bao-cao-tong-hop-bi.xlsx'),
      onExportPdf: () =>
        downloadExport('/api/export/pdf?module=dashboard', 'miniveloca-bao-cao-tong-hop-bi.pdf')
    },
    []
  );

  const k = data?.kpis || {};
  const trend = data?.monthlyTrend || [];
  const dealers = data?.dealerStats || [];
  const lastSync = data?.lastPriceSync;

  const maxRev = Math.max(1, ...trend.map((t) => Number(t.revenueTy || 0)));
  const maxDlrRev = Math.max(1, ...dealers.map((d) => Number(d.revenue || 0)));

  const workflowSteps = useMemo(() => {
    const metaById = {
      b1: { count: fmtNum(k.activeBulletins || 0), countLabel: 'bản tin', status: 'ok' },
      b2: { count: fmtNum(k.customerCount || 0), countLabel: 'khách hàng', status: 'ok' },
      b3: { count: fmtNum(k.totalContracts || 0), countLabel: 'HĐMB', status: 'ok' },
      b4: { count: fmtNum(k.borrowCount || 0), countLabel: 'mượn xe', status: (k.borrowCount || 0) > 0 ? 'warn' : 'ok' },
      b5: { count: fmtNum(k.inventoryQty || 0), countLabel: 'QR/Serial', status: 'ok' },
      b6: { count: fmtNum((k.handoverCount || 0) + (k.guaranteeClaims || 0)), countLabel: 'BBBG & BH', status: 'ok' },
      b7: { count: fmtNum((k.renewalPending || 0) + (k.activeSubs || 0)), countLabel: 'tái tục & gói', status: (k.renewalPending || 0) > 0 ? 'warn' : 'ok' },
      b8: { count: lastSync ? `${lastSync.skusProcessed}` : fmtNum(k.dealerCount || 0), countLabel: lastSync ? 'SKU sync' : 'đại lý', status: 'ok' }
    };
    return VELOCA_STAGES.map((st) => ({
      ...st,
      ...(metaById[st.id] || {})
    }));
  }, [k, lastSync]);

  if (loading && !data) {
    return (
      <div className="vc-card">
        <p style={{ margin: 0, color: '#64748b' }}>Đang tải dữ liệu điều hành tổng hợp MiniVeloca...</p>
      </div>
    );
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '16px' }}>
      <VinaWorkflowMap
        title="Bản đồ Luồng Nghiệp vụ Hợp nhất Veloca (8 Bước Đầu – Cuối)"
        subtitle="VinaCore Veloca Core • Veloca.iDealer • VelocaPortal CRM — Bấm trực tiếp vào bất kỳ bước nào hoặc lọc theo vai trò để mở màn hình thao tác."
        steps={workflowSteps}
        activeStepId="b8"
        onSelectStep={(step) => {
          const target = step?.route || step?.defaultKey;
          if (target) onNavigate?.(target);
        }}
      />

      <div className="mv-section-header">
        <div>
          <h1 className="mv-section-title">Trung tâm Điều hành 360° — MiniVeloca Enterprise</h1>
          <p className="mv-section-sub">
            Hợp nhất VinaCore Veloca Core • Veloca.iDealer Operations • VelocaPortal CRM &amp; Licensing
          </p>
        </div>
        <button
          type="button"
          className="vc-btn vc-btn-primary"
          onClick={onRunPriceSync}
          disabled={runningSync}
        >
          {runningSync ? 'Đang chạy Job Giá...' : '⚡ Chạy Job Cập nhật Giá'}
        </button>
      </div>

      {/* 8 KPI Tiles across 3 legacy platforms */}
      <div className="vc-grid-4">
        <div className="mv-kpi-card">
          <div className="mv-kpi-label">Hợp đồng iDealer</div>
          <div className="mv-kpi-val">{fmtNum(k.totalContracts)} HĐ</div>
          <div className="mv-kpi-sub">Giá trị: {fmtVnd(k.contractTotalValue)}</div>
        </div>
        <div className="mv-kpi-card">
          <div className="mv-kpi-label">Tiền đặt cọc hợp đồng</div>
          <div className="mv-kpi-val">{fmtVnd(k.depositTotalValue)}</div>
          <div className="mv-kpi-sub">{fmtNum(k.handoverCount)} BBBG • {fmtNum(k.borrowCount)} Mượn xe</div>
        </div>
        <div className="mv-kpi-card">
          <div className="mv-kpi-label">Bản tin Kỹ thuật &amp; BH</div>
          <div className="mv-kpi-val">{fmtNum(k.activeBulletins)} / {fmtNum(k.totalBulletins)}</div>
          <div className="mv-kpi-sub">{fmtNum(k.guaranteeClaims)} Bảo hành • {fmtNum(k.renewalPending)} BH chờ tái tục</div>
        </div>
        <div className="mv-kpi-card">
          <div className="mv-kpi-label">Kho QR / Lot / Serial</div>
          <div className="mv-kpi-val">{fmtNum(k.inventoryQty)} ĐV</div>
          <div className="mv-kpi-sub">Giá trị: {fmtVnd(k.inventoryVal)}</div>
        </div>
        <div className="mv-kpi-card">
          <div className="mv-kpi-label">Thuê bao VelocaPortal</div>
          <div className="mv-kpi-val">{fmtNum(k.activeSubs)} Gói Active</div>
          <div className="mv-kpi-sub">Doanh thu SaaS: {fmtVnd(k.subRevenue)}</div>
        </div>
        <div className="mv-kpi-card">
          <div className="mv-kpi-label">eTicket &amp; Chiến dịch</div>
          <div className="mv-kpi-val">{fmtNum(k.openTickets)} Ticket mở</div>
          <div className="mv-kpi-sub">{fmtNum(k.overdueTickets)} Quá hạn SLA • {fmtNum(k.runningCampaigns)} Chiến dịch</div>
        </div>
        <div className="mv-kpi-card">
          <div className="mv-kpi-label">Mạng lưới Đại lý &amp; KH</div>
          <div className="mv-kpi-val">{fmtNum(k.dealerCount)} Đại lý</div>
          <div className="mv-kpi-sub">{fmtNum(k.customerCount)} Khách hàng • {fmtNum(k.networkTenants)} Tenant</div>
        </div>
        <div className="mv-kpi-card">
          <div className="mv-kpi-label">JobCapNhatGiaHangHoa</div>
          <div className="mv-kpi-val">{lastSync ? `${lastSync.skusProcessed} SKU` : 'Sẵn sàng'}</div>
          <div className="mv-kpi-sub">
            {lastSync ? `Cập nhật ${lastSync.pricesUpdated} giá (${lastSync.durationMs} ms)` : 'Chưa có lượt chạy'}
          </div>
        </div>
      </div>

      {/* Charts & Quick Actions */}
      <div className="vc-grid-2">
        <div className="vc-card">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '10px', gap: '8px', flexWrap: 'wrap' }}>
            <div>
              <h3 style={{ margin: 0, fontSize: '15px', color: '#0f172a' }}>Xu hướng Hợp đồng &amp; Doanh số 6 tháng (Tỷ VNĐ)</h3>
              <div style={{ fontSize: '12px', color: '#64748b' }}>Biểu đồ tổng hợp từ SSE_Contract &amp; Frm_MinutesHandoverCar</div>
            </div>
            <button type="button" className="vc-btn mv-btn-sm" onClick={() => onNavigate('contracts')}>
              Mở Hợp đồng →
            </button>
          </div>
          <svg className="vc-svg-chart" viewBox="0 0 600 215" role="img" aria-label="Biểu đồ doanh số 6 tháng">
            <rect x="0" y="0" width="600" height="215" fill="#f8fafc" rx="10" />
            {[0, 1, 2, 3].map((idx) => {
              const yLine = 175 - idx * 45;
              return (
                <line key={idx} x1="36" y1={yLine} x2="580" y2={yLine} stroke="#e2e8f0" strokeWidth="1" />
              );
            })}
            {trend.map((t, idx) => {
              const barW = 46;
              const step = 88;
              const x = 54 + idx * step;
              const revVal = Number(t.revenueTy || 0);
              const barH = Math.max(8, (revVal / maxRev) * 130);
              const y = 175 - barH;
              return (
                <g key={t.month}>
                  <rect x={x} y={y} width={barW} height={barH} rx="6" fill="#2563eb" opacity="0.88" />
                  <text x={x + barW / 2} y={y - 6} textAnchor="middle" fontSize="11" fontWeight="700" fill="#0f172a">
                    {revVal.toFixed(1)}t
                  </text>
                  <text x={x + barW / 2} y="196" textAnchor="middle" fontSize="11" fontWeight="600" fill="#475569">
                    {t.month}
                  </text>
                </g>
              );
            })}
          </svg>
        </div>

        <div className="vc-card">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '10px', gap: '8px', flexWrap: 'wrap' }}>
            <div>
              <h3 style={{ margin: 0, fontSize: '15px', color: '#0f172a' }}>Hiệu suất Hợp đồng theo Đại lý 3S</h3>
              <div style={{ fontSize: '12px', color: '#64748b' }}>Đối soát doanh số thực tế trên toàn hệ thống đại lý</div>
            </div>
            <button type="button" className="vc-btn mv-btn-sm" onClick={() => onNavigate('dealers')}>
              Danh mục Đại lý →
            </button>
          </div>
          <div style={{ display: 'flex', flexDirection: 'column', gap: '10px' }}>
            {dealers.map((d) => {
              const pct = Math.max(8, Math.round((Number(d.revenue || 0) / maxDlrRev) * 100));
              return (
                <div key={d.dealerCode} style={{ display: 'flex', flexDirection: 'column', gap: '4px' }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '12.5px', fontWeight: 600 }}>
                    <span>{d.dealerCode} ({d.contracts} HĐ)</span>
                    <span style={{ color: '#1d4ed8' }}>{fmtVnd(d.revenue)}</span>
                  </div>
                  <div style={{ height: '9px', background: '#e2e8f0', borderRadius: '999px', overflow: 'hidden' }}>
                    <div style={{ width: `${pct}%`, height: '100%', background: 'linear-gradient(90deg, #0f172a, #2563eb)', borderRadius: '999px' }} />
                  </div>
                </div>
              );
            })}
          </div>
        </div>
      </div>

      {/* Quick Pillar Matrix */}
      <div className="vc-grid-3">
        <div className="vc-card">
          <div style={{ fontWeight: 700, fontSize: '15px', marginBottom: '6px' }}>1. VinaCore Veloca Core</div>
          <p style={{ margin: '0 0 12px', fontSize: '13px', color: '#64748b' }}>
            Quản trị Bản tin kỹ thuật VIN, Bảo hiểm tái tục, Bảo hành, Chiết khấu &amp; Job Giá.
          </p>
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '6px' }}>
            <button type="button" className="vc-btn mv-btn-sm" onClick={() => onNavigate('bulletins')}>Bản tin VIN</button>
            <button type="button" className="vc-btn mv-btn-sm" onClick={() => onNavigate('insurances')}>Bảo hiểm xe</button>
            <button type="button" className="vc-btn mv-btn-sm" onClick={() => onNavigate('networks')}>ToolGen Tenant</button>
          </div>
        </div>
        <div className="vc-card">
          <div style={{ fontWeight: 700, fontSize: '15px', marginBottom: '6px' }}>2. Veloca.iDealer Operations</div>
          <p style={{ margin: '0 0 12px', fontSize: '13px', color: '#64748b' }}>
            Hợp đồng mua bán, Hóa đơn, Biên bản Bàn giao / Mượn / Hủy (PDF chuẩn) &amp; Kho QR/Serial.
          </p>
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '6px' }}>
            <button type="button" className="vc-btn mv-btn-sm" onClick={() => onNavigate('handovers')}>Bàn giao PDF</button>
            <button type="button" className="vc-btn mv-btn-sm" onClick={() => onNavigate('borrows')}>Mượn xe PDF</button>
            <button type="button" className="vc-btn mv-btn-sm" onClick={() => onNavigate('inventory')}>Kho QR/Lot</button>
          </div>
        </div>
        <div className="vc-card">
          <div style={{ fontWeight: 700, fontSize: '15px', marginBottom: '6px' }}>3. VelocaPortal CRM &amp; Master</div>
          <p style={{ margin: '0 0 12px', fontSize: '13px', color: '#64748b' }}>
            Thuê bao License, Chiến dịch Call/Email, eTicket SLA &amp; Toàn bộ danh mục Master Data.
          </p>
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '6px' }}>
            <button type="button" className="vc-btn mv-btn-sm" onClick={() => onNavigate('subscriptions')}>Thuê bao License</button>
            <button type="button" className="vc-btn mv-btn-sm" onClick={() => onNavigate('tickets')}>eTicket SLA</button>
            <button type="button" className="vc-btn mv-btn-sm" onClick={() => onNavigate('catalogs')}>Ngân hàng / KTV</button>
          </div>
        </div>
      </div>

      <OperationalSnapshotPanel onNavigate={onNavigate} />
    </div>
  );
}
