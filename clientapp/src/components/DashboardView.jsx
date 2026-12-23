import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { apiGet, downloadExport, fmtNum, fmtVnd } from '../api.js';
import { STATUS_BADGE, VELOCA_STAGES } from '../config/moduleSchemas.js';
import { VinaScene } from '../scene/VinaScene.jsx';
import { VinaWorkflowMap, useVinaPageExport } from '../vinacore-ui/index.js';

const loadScene = () => import('../scene/velodrome.js');
/** Sáu làn, từ trong ra ngoài. */
const LANES = [
  { key: 'contracts', label: 'Hợp đồng đang chạy', unit: 'hợp đồng', color: '#b8271f', of: (k) => k.runningContracts },
  { key: 'handovers', label: 'Biên bản bàn giao', unit: 'biên bản', color: '#f2c230', of: (k) => k.handoverCount },
  { key: 'borrows', label: 'Xe đang cho mượn', unit: 'xe', color: '#2c6aa0', of: (k) => k.openBorrows },
  { key: 'guarantees', label: 'Bảo hành chờ duyệt', unit: 'yêu cầu', color: '#f4efe0', of: (k) => k.pendingGuarantees },
  { key: 'tickets', label: 'Phiếu hỗ trợ mở', unit: 'phiếu', color: '#8a4f9e', of: (k) => k.openTickets },
  { key: 'subscriptions', label: 'Thuê bao hoạt động', unit: 'thuê bao', color: '#4e8f3a', of: (k) => k.activeSubs }
];
const Num = ({ v }) => (v == null ? <i className="lc-wait" aria-label="Đang tải" /> : fmtNum(v));

export function DashboardView({ data, loading, onReload, onNavigate, onRunPriceSync, runningSync }) {
  const [latest, setLatest] = useState({ rows: null, error: '' });
  const loadLatest = useCallback(() => {
    setLatest({ rows: null, error: '' });
    apiGet('/api/idealer/contracts').then((rows) => setLatest({ rows: Array.isArray(rows) ? rows.slice(0, 5) : [], error: '' })).catch((e) => setLatest({ rows: null, error: e.message || 'máy chủ không trả lời' }));
  }, []);
  useEffect(() => { loadLatest(); }, [loadLatest]);

  useVinaPageExport(
    {
      title: 'Báo cáo Điều hành MiniVeloca',
      onExportExcel: () => downloadExport('/api/export/excel?module=dashboard', 'miniveloca-bao-cao-tong-hop-bi.xlsx'),
      onExportPdf: () => downloadExport('/api/export/pdf?module=dashboard', 'miniveloca-bao-cao-tong-hop-bi.pdf')
    },
    []
  );

  const k = data?.kpis;
  const lost = !data && !loading;
  const trend = data?.monthlyTrend || [];
  const dealers = data?.dealerStats || [];
  const lastSync = data?.lastPriceSync;
  const most = Math.max(1, ...trend.map((m) => Math.max(m.contracts, m.handovers)));
  const revenue = trend.reduce((sum, m) => sum + Number(m.revenue || 0), 0);
  const scene = useMemo(() => (k ? { lanes: LANES.map((l) => ({ color: l.color, count: l.of(k) || 0 })) } : {}), [k]);
  const items = LANES.map((l) => ({ label: l.label, note: k ? `${fmtNum(l.of(k))} ${l.unit}` : '' }));

  const todo = (k ? [
    [k.overdueTickets, 'phiếu hỗ trợ quá hạn', 'tickets'],
    [k.overdueBorrows, 'xe mượn quá ngày trả', 'borrows'],
    [k.draftHandovers, 'biên bản bàn giao còn nháp', 'handovers'],
    [k.expiringInsurances, 'bảo hiểm hết hạn trong 30 ngày', 'insurances'],
    [k.pendingSubs, 'thuê bao chờ duyệt', 'subscriptions']
  ] : []).filter(([n]) => n > 0);

  const workflowSteps = useMemo(() => {
    const m = k || {};
    const metaById = {
      b1: { count: fmtNum(m.activeBulletins || 0), countLabel: 'bản tin', status: 'ok' },
      b2: { count: fmtNum(m.customerCount || 0), countLabel: 'khách hàng', status: 'ok' },
      b3: { count: fmtNum(m.totalContracts || 0), countLabel: 'HĐMB', status: 'ok' },
      b4: { count: fmtNum(m.borrowCount || 0), countLabel: 'mượn xe', status: (m.borrowCount || 0) > 0 ? 'warn' : 'ok' },
      b5: { count: fmtNum(m.inventoryQty || 0), countLabel: 'QR/Serial', status: 'ok' },
      b6: { count: fmtNum((m.handoverCount || 0) + (m.guaranteeClaims || 0)), countLabel: 'BBBG & BH', status: 'ok' },
      b7: { count: fmtNum((m.renewalPending || 0) + (m.activeSubs || 0)), countLabel: 'tái tục & gói', status: (m.renewalPending || 0) > 0 ? 'warn' : 'ok' },
      b8: { count: lastSync ? `${lastSync.skusProcessed}` : fmtNum(m.dealerCount || 0), countLabel: lastSync ? 'mã hàng' : 'đại lý', status: 'ok' }
    };
    return VELOCA_STAGES.map((st) => ({ ...st, ...(metaById[st.id] || {}) }));
  }, [k, lastSync]);

  const lane = (l) => (
    <button key={l.key} type="button" className="lc-lane" onClick={() => onNavigate?.(l.key)}>
      <i style={{ background: l.color }} aria-hidden="true" /><b><Num v={lost ? 0 : k && l.of(k)} /></b><span>{l.label}</span>
    </button>
  );

  return (
    <div className="lc" data-dash="san-khau">
      <section className="lc-stage" aria-label="Lòng chảo công việc">
        <VinaScene load={loadScene} data={scene} items={items} onPick={(i) => onNavigate?.(LANES[i].key)} label="Sáu làn công việc" />
        <header className="lc-lead">
          <h1>Hợp đồng đang chạy</h1>
          <p className="lc-big">{lost ? '–' : <Num v={k?.runningContracts} />}</p>
          <p className="lc-money">{k ? <>Tổng giá trị ký <strong>{fmtVnd(k.contractTotalValue)}</strong></> : null}</p>
          {lost ? <p className="lc-err" role="alert">Chưa tải được số liệu. <button type="button" onClick={onReload}>Thử lại</button></p> : null}
        </header>
        <div className="lc-side">{lost ? null : LANES.slice(1).map(lane)}</div>
      </section>

      <div className="lc-row">
        <section>
          <h2>Mười hai tháng</h2>
          {trend.length ? (
            <>
              <p className="lc-sum">{fmtVnd(revenue)} <span>doanh số hợp đồng</span></p>
              <ol className="lc-laps">
                {trend.map((m) => (
                  <li key={m.month} title={`${m.month}: ${m.contracts} hợp đồng, ${m.handovers} bàn giao, ${fmtVnd(m.revenue)}`}>
                    <div><i className="lc-c" style={{ height: `${(m.contracts / most) * 100}%` }} /><i className="lc-h" style={{ height: `${(m.handovers / most) * 100}%` }} /></div>
                    <b>{m.contracts || ''}</b><span>T{Number(m.month.slice(5))}</span>
                  </li>
                ))}
              </ol>
              <p className="lc-key"><i className="lc-c" /> Hợp đồng ký <i className="lc-h" /> Xe bàn giao</p>
            </>
          ) : <p className="lc-none">{lost ? 'Chưa có số liệu.' : 'Đang tải…'}</p>}
        </section>

        <section>
          <h2>Cần xử lý</h2>
          {k && !todo.length ? <p className="lc-none">Không có việc tồn đọng.</p> : null}
          <ul className="lc-todo">
            {todo.map(([n, text, to]) => <li key={text}><button type="button" onClick={() => onNavigate?.(to)}><b>{fmtNum(n)}</b> {text}</button></li>)}
          </ul>
          <div className="lc-sync">
            <p>{lastSync ? <>Lần cập nhật giá gần nhất: <strong>{fmtNum(lastSync.pricesUpdated)}</strong> giá trên {fmtNum(lastSync.skusProcessed)} mã</> : 'Chưa chạy cập nhật giá lần nào.'}</p>
            <button type="button" onClick={onRunPriceSync} disabled={runningSync}>{runningSync ? 'Đang cập nhật…' : 'Cập nhật giá'}</button>
          </div>
        </section>
      </div>

      <section>
        <h2>Bục đại lý</h2>
        {dealers.length ? (
          <div className="lc-dealers">
            <ol className="lc-podium">
              {dealers.slice(0, 3).map((d, i) => <li key={d.dealerCode} className={`lc-p${i + 1}`}><strong>{d.dealerCode}</strong><span>{fmtVnd(d.revenue)}</span><div><b>{i + 1}</b><em>{fmtNum(d.contracts)} hợp đồng</em></div></li>)}
            </ol>
            {dealers.length > 3 ? <ol className="lc-rest" start={4}>{dealers.slice(3).map((d) => <li key={d.dealerCode}><strong>{d.dealerCode}</strong><span>{fmtNum(d.contracts)} hợp đồng</span><b>{fmtVnd(d.revenue)}</b></li>)}</ol> : null}
          </div>
        ) : <p className="lc-none">{data ? 'Chưa đại lý nào có hợp đồng.' : lost ? 'Chưa có số liệu.' : 'Đang tải…'}</p>}
      </section>

      <section>
        <header className="lc-head"><h2>Hợp đồng mới</h2><button type="button" onClick={() => onNavigate?.('contracts')}>Mở tất cả</button></header>
        {latest.error ? <p className="lc-err" role="alert">Chưa tải được: {latest.error} <button type="button" onClick={loadLatest}>Thử lại</button></p> : null}
        {latest.rows && !latest.rows.length ? <p className="lc-none">Chưa có hợp đồng.</p> : null}
        <ul className="lc-deals">
          {(latest.rows || []).map((r) => {
            const b = STATUS_BADGE(r.status);
            return <li key={r.id}><button type="button" onClick={() => onNavigate?.(`/contracts/${encodeURIComponent(r.contractNo)}`)}><strong>{r.contractNo}</strong><span>{r.customerName}</span><span>{r.modelName}</span><b>{fmtVnd(r.totalAfterVat)}</b><em className={b.className}>{b.text}</em></button></li>;
          })}
        </ul>
      </section>

      <VinaWorkflowMap
        title="Luồng nghiệp vụ"
        steps={workflowSteps}
        onSelectStep={(step) => { const target = step?.route || step?.defaultKey; if (target) onNavigate?.(target); }}
      />
    </div>
  );
}
