import React, { useRef } from 'react';
import { STATUS_BADGE } from '../config/moduleSchemas.js';

export function RecordDetailDrawer({
  open,
  row,
  schema,
  onClose,
  onEdit,
  onDelete,
  onRunAction
}) {
  const backdropDown = useRef(false);

  if (!open || !row || !schema) return null;

  return (
    <div
      className="mv-drawer-backdrop"
      role="dialog"
      aria-modal="true"
      aria-label={`Chi tiết ${schema.title}`}
      onMouseDown={(e) => {
        backdropDown.current = e.target === e.currentTarget;
      }}
      onClick={(e) => {
        if (backdropDown.current && e.target === e.currentTarget) {
          onClose?.();
        }
        backdropDown.current = false;
      }}
    >
      <aside className="mv-drawer">
        <div className="mv-drawer-head">
          <div style={{ minWidth: 0 }}>
            <div style={{ fontSize: '11px', fontWeight: 700, color: '#2563eb', textTransform: 'uppercase' }}>
              Hồ sơ chi tiết nghiệp vụ
            </div>
            <h3 style={{ margin: '2px 0 0', fontSize: '16px', color: '#0f172a', overflowWrap: 'anywhere' }}>
              {row.contractNo || row.handoverNo || row.borrowNo || row.cancelCtrNo || row.bulletinNo || row.insContractNo || row.ticketCode || row.orderNo || row.dlCode || row.customerName || row.id}
            </h3>
          </div>
          <button type="button" className="vc-btn mv-btn-sm" onClick={onClose}>
            Đóng ✕
          </button>
        </div>

        <div className="mv-drawer-body">
          <div className="mv-detail-grid">
            {schema.columns.map((col) => {
              const raw = row[col.key];
              let display = raw === null || raw === undefined || raw === '' ? '—' : String(raw);
              if (col.badge) {
                const label = typeof col.badge === 'function' ? col.badge(raw) : raw;
                const b = STATUS_BADGE(raw, label);
                display = <span className={b.className}>{b.text}</span>;
              } else if (col.format && raw !== null && raw !== undefined && raw !== '') {
                display = col.format(raw);
              } else if (typeof raw === 'string' && ((raw.startsWith('{') && raw.endsWith('}')) || (raw.startsWith('[') && raw.endsWith(']')))) {
                try {
                  const parsed = JSON.parse(raw);
                  if (Array.isArray(parsed)) {
                    display = `${parsed.length} mục đã cấu hình`;
                  } else if (parsed && typeof parsed === 'object') {
                    display = Object.entries(parsed).map(([k, v]) => `${k}: ${v ? 'Đạt' : 'Chưa'}`).join(' · ');
                  }
                } catch (parseErr) {
                  console.debug('[DetailDrawer] Non-JSON field value:', parseErr?.message || parseErr);
                }
              }
              return (
                <div key={col.key} className="mv-detail-item">
                  <span className="mv-detail-k">{col.header}</span>
                  <div className="mv-detail-v">{display}</div>
                </div>
              );
            })}
            {row.remark || row.otherNotes || row.ticketDetail || row.brReason || row.cancelReason ? (
              <div className="mv-detail-item full">
                <span className="mv-detail-k">Ghi chú / Diễn giải</span>
                <div className="mv-detail-v">
                  {row.remark || row.otherNotes || row.ticketDetail || row.brReason || row.cancelReason}
                </div>
              </div>
            ) : null}
          </div>
        </div>

        <div className="mv-drawer-foot">
          {(schema.rowActions || []).map((act) =>
            act.pdfUrl ? (
              <a
                key={act.label}
                href={act.pdfUrl(row)}
                target="_blank"
                rel="noopener noreferrer"
                className="vc-btn vc-btn-pdf"
              >
                {act.label}
              </a>
            ) : (
              <button
                key={act.label}
                type="button"
                className={`vc-btn ${act.variant === 'primary' ? 'vc-btn-primary' : ''}`}
                onClick={() => onRunAction?.(act.actionUrl(row), act.method)}
              >
                {act.label}
              </button>
            )
          )}
          {schema.canEdit ? (
            <button
              type="button"
              className="vc-btn"
              onClick={() => {
                onClose();
                onEdit?.(row);
              }}
            >
              Chỉnh sửa
            </button>
          ) : null}
          {schema.canDelete ? (
            <button
              type="button"
              className="vc-btn"
              style={{ color: '#b91c1c', borderColor: '#fecaca' }}
              onClick={() => {
                onClose();
                onDelete?.(row);
              }}
            >
              Xóa
            </button>
          ) : null}
        </div>
      </aside>
    </div>
  );
}
