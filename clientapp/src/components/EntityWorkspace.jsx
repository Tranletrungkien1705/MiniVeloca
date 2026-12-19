import React, { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { apiDelete, apiGet, apiPost, apiPut, exportCurrentTable, fmtNum, fmtVnd } from '../api.js';
import { MODULE_SCHEMAS, STATUS_BADGE } from '../config/moduleSchemas.js';
import { VinaDataGrid, useVinaPageExport } from '../vinacore-ui/index.js';
import { RecordDetailDrawer } from './RecordDetailDrawer.jsx';
import { StagePipelineHeader } from './StagePipelineHeader.jsx';

function formatExportCell(col, val) {
  if (col.badge) {
    const label = typeof col.badge === 'function' ? col.badge(val) : val;
    return label === null || label === undefined || label === '' ? '—' : String(label);
  }
  if (col.format) {
    return col.format(val);
  }
  return val === null || val === undefined || val === '' ? '—' : String(val);
}

const FULL_PAGE_DETAIL_ROUTES = {
  contracts: (row) => `/contracts/${encodeURIComponent(row.contractNo || row.id)}`,
  handovers: (row) => `/handovers/${encodeURIComponent(row.handoverNo || row.id)}`,
  bulletins: (row) => `/bulletins/${encodeURIComponent(row.bulletinNo || row.id)}`,
  guarantees: (row) => `/guarantees/${encodeURIComponent(row.carGrtNo || row.id)}`
};

export function EntityWorkspace({ moduleKey, refreshNonce, onToast, onAfterMutate, onNavigate, onOpenDetailPath }) {
  const schema = MODULE_SCHEMAS[moduleKey];
  const fullPagePathForRow = FULL_PAGE_DETAIL_ROUTES[moduleKey] || null;
  const [rows, setRows] = useState([]);
  const [displayedRows, setDisplayedRows] = useState([]);
  const [loading, setLoading] = useState(true);
  const [filterVal, setFilterVal] = useState('ALL');
  const [detailRow, setDetailRow] = useState(null);
  const [modalOpen, setModalOpen] = useState(false);
  const [editingRow, setEditingRow] = useState(null);
  const [formState, setFormState] = useState({});
  const [saving, setSaving] = useState(false);
  const modalBackdropDown = useRef(false);

  const activeModuleRef = useRef(moduleKey);
  activeModuleRef.current = moduleKey;

  useEffect(() => {
    setRows([]);
    setDisplayedRows([]);
    setFilterVal('ALL');
    setDetailRow(null);
  }, [moduleKey]);

  const loadData = useCallback(async () => {
    if (!schema) return;
    const reqModule = moduleKey;
    setLoading(true);
    try {
      const data = await apiGet(schema.endpoint);
      if (activeModuleRef.current === reqModule) {
        setRows(Array.isArray(data) ? data : []);
      }
    } catch (err) {
      if (activeModuleRef.current === reqModule) {
        onToast?.(err.message || 'Không tải được dữ liệu.', true);
      }
    } finally {
      if (activeModuleRef.current === reqModule) {
        setLoading(false);
      }
    }
  }, [moduleKey, schema, onToast]);

  useEffect(() => {
    loadData();
  }, [loadData, refreshNonce]);

  const openCreate = () => {
    const initial = {};
    (schema.fields || []).forEach((f) => {
      initial[f.name] = f.defaultValue ?? '';
    });
    setEditingRow(null);
    setFormState(initial);
    setModalOpen(true);
  };

  const openEdit = (row) => {
    const initial = {};
    (schema.fields || []).forEach((f) => {
      initial[f.name] = row[f.name] ?? f.defaultValue ?? '';
    });
    setEditingRow(row);
    setFormState(initial);
    setModalOpen(true);
  };

  const handleSave = async (e) => {
    e.preventDefault();
    setSaving(true);
    try {
      const payload = editingRow ? { ...editingRow, ...formState } : { ...formState };
      (schema.fields || []).forEach((f) => {
        if (f.type === 'number') {
          payload[f.name] = Number(payload[f.name] || 0);
        }
      });

      if (editingRow) {
        await apiPut(`${schema.endpoint}/${editingRow.id}`, payload);
        onToast?.('Đã cập nhật bản ghi thành công.');
      } else {
        await apiPost(schema.endpoint, payload);
        onToast?.('Đã thêm mới bản ghi thành công.');
      }
      setModalOpen(false);
      await loadData();
      onAfterMutate?.();
    } catch (err) {
      onToast?.(err.message || 'Lỗi khi lưu bản ghi.', true);
    } finally {
      setSaving(false);
    }
  };

  const handleDelete = async (row) => {
    try {
      await apiDelete(`${schema.endpoint}/${row.id}`);
      onToast?.('Đã xóa bản ghi.');
      await loadData();
      onAfterMutate?.();
    } catch (err) {
      onToast?.(err.message || 'Không thể xóa bản ghi.', true);
    }
  };

  const runAction = async (url, method = 'POST') => {
    try {
      if (method === 'POST') await apiPost(url, {});
      else await apiGet(url);
      onToast?.('Đã thực thi tác vụ thành công.');
      await loadData();
      onAfterMutate?.();
    } catch (err) {
      onToast?.(err.message || 'Không thể thực thi tác vụ.', true);
    }
  };

  const filteredRows = useMemo(() => {
    if (!schema?.filterField || filterVal === 'ALL') return rows;
    return rows.filter((r) => String(r?.[schema.filterField] ?? '') === String(filterVal));
  }, [rows, schema, filterVal]);

  const activeExportRows = displayedRows.length || filteredRows.length === 0 ? displayedRows : filteredRows;

  useVinaPageExport(
    schema
      ? {
          title: schema.title,
          onExportExcel: () =>
            exportCurrentTable(
              'xlsx',
              schema.title,
              schema.columns.map((c) => c.header),
              activeExportRows.map((r) => schema.columns.map((col) => formatExportCell(col, r?.[col.key]))),
              schema.subtitle,
              `miniveloca-${moduleKey}`
            ),
          onExportPdf: () =>
            exportCurrentTable(
              'pdf',
              schema.title,
              schema.columns.map((c) => c.header),
              activeExportRows.map((r) => schema.columns.map((col) => formatExportCell(col, r?.[col.key]))),
              schema.subtitle,
              `miniveloca-${moduleKey}`
            )
        }
      : null,
    [schema, moduleKey, activeExportRows]
  );

  const summaryStats = useMemo(() => {
    const list = filteredRows;
    const attentionSet = new Set(['pending', 'draft', 'overdue', 'new', 'processing', '0', 'notyet', 'missed']);
    const doneSet = new Set(['published', 'active', 'signed', 'delivered', 'completed', 'approved', 'paid', 'closed', 'answered', 'sent', '1']);
    let attention = 0;
    let done = 0;
    let totalAmount = 0;

    for (const r of list) {
      const statusRaw = String(
        r?.status ?? r?.orderStatus ?? r?.claimStatus ?? r?.ticketStatus ?? r?.campaignStatus ?? r?.renewalStatus ?? r?.flagActive ?? ''
      ).toLowerCase();
      if (attentionSet.has(statusRaw)) attention += 1;
      if (doneSet.has(statusRaw)) done += 1;
      if (schema?.amountField) {
        const val = Number(r?.[schema.amountField] || 0);
        if (Number.isFinite(val)) totalAmount += val;
      }
    }

    return {
      totalAll: rows.length,
      totalFiltered: list.length,
      attention,
      done,
      totalAmount
    };
  }, [rows.length, filteredRows, schema]);

  const gridColumns = useMemo(() => {
    if (!schema) return [];
    const cols = schema.columns.map((c) => ({
      key: c.key,
      header: c.header,
      numeric: Boolean(c.numeric),
      nowrap: Boolean(c.nowrap),
      render: (val) => {
        if (c.badge) {
          const customLabel = typeof c.badge === 'function' ? c.badge(val) : val;
          const b = STATUS_BADGE(val, customLabel);
          return <span className={b.className}>{b.text}</span>;
        }
        if (c.format) return c.format(val);
        return val === null || val === undefined || val === '' ? '—' : String(val);
      }
    }));

    cols.push({
      key: '_actions',
      header: 'Thao tác',
      nowrap: true,
      render: (_v, row) => (
        <div className="mv-row-actions" onClick={(e) => e.stopPropagation()}>
          <button
            type="button"
            className="vc-btn mv-btn-sm"
            onClick={(e) => {
              e.stopPropagation();
              if (fullPagePathForRow && onOpenDetailPath) {
                onOpenDetailPath(fullPagePathForRow(row));
              } else {
                setDetailRow(row);
              }
            }}
          >
            {fullPagePathForRow ? 'Mở hồ sơ →' : 'Chi tiết'}
          </button>
          {(schema.rowActions || []).map((act) =>
            act.pdfUrl ? (
              <a
                key={act.label}
                href={act.pdfUrl(row)}
                target="_blank"
                rel="noopener noreferrer"
                className="vc-btn vc-btn-pdf mv-btn-sm"
              >
                {act.label}
              </a>
            ) : (
              <button
                key={act.label}
                type="button"
                className={`vc-btn mv-btn-sm ${act.variant === 'primary' ? 'vc-btn-primary' : ''}`}
                onClick={() => runAction(act.actionUrl(row), act.method)}
              >
                {act.label}
              </button>
            )
          )}
          {schema.canEdit ? (
            <button type="button" className="vc-btn mv-btn-sm" onClick={() => openEdit(row)}>
              Sửa
            </button>
          ) : null}
          {schema.canDelete ? (
            <button
              type="button"
              className="vc-btn mv-btn-sm"
              style={{ color: '#b91c1c', borderColor: '#fecaca' }}
              onClick={() => handleDelete(row)}
            >
              Xóa
            </button>
          ) : null}
        </div>
      )
    });
    return cols;
  }, [schema, fullPagePathForRow, onOpenDetailPath]);

  if (!schema) {
    return <div className="vc-card">Phân hệ không tồn tại.</div>;
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '14px' }}>
      <StagePipelineHeader
        moduleKey={moduleKey}
        stageId={schema.stageId}
        onNavigate={onNavigate}
      />

      <div className="mv-section-header">
        <div>
          <h1 className="mv-section-title">{schema.title}</h1>
          <p className="mv-section-sub">{schema.subtitle}</p>
        </div>
        <div style={{ display: 'flex', flexWrap: 'wrap', gap: '8px' }}>
          {(schema.toolbarButtons || []).map((btn) => (
            <button
              key={btn.label}
              type="button"
              className={`vc-btn ${btn.variant === 'primary' ? 'vc-btn-primary' : ''}`}
              onClick={() => runAction(btn.actionUrl, btn.method)}
            >
              {btn.label}
            </button>
          ))}
          {schema.canCreate ? (
            <button type="button" className="vc-btn vc-btn-primary" onClick={openCreate}>
              {schema.createLabel || '+ Thêm mới'}
            </button>
          ) : null}
        </div>
      </div>

      <div className="mv-mini-kpis">
        <div className="mv-mini-kpi">
          <span className="mv-mini-kpi-label">Tổng bản ghi</span>
          <strong className="mv-mini-kpi-val">{fmtNum(summaryStats.totalAll)}</strong>
        </div>
        <div className="mv-mini-kpi">
          <span className="mv-mini-kpi-label">Hiển thị theo bộ lọc</span>
          <strong className="mv-mini-kpi-val">{fmtNum(summaryStats.totalFiltered)}</strong>
        </div>
        <div className="mv-mini-kpi">
          <span className="mv-mini-kpi-label">Hoạt động / Hoàn tất</span>
          <strong className="mv-mini-kpi-val" style={{ color: '#059669' }}>{fmtNum(summaryStats.done)}</strong>
        </div>
        <div className="mv-mini-kpi">
          <span className="mv-mini-kpi-label">{schema.amountField ? schema.amountLabel : 'Cần xử lý / Chờ duyệt'}</span>
          <strong className="mv-mini-kpi-val" style={{ color: schema.amountField ? '#1d4ed8' : '#d97706' }}>
            {schema.amountField ? fmtVnd(summaryStats.totalAmount) : fmtNum(summaryStats.attention)}
          </strong>
        </div>
      </div>

      <div data-no-row-detail={fullPagePathForRow ? 'true' : undefined}>
        <VinaDataGrid
          key={moduleKey}
          columns={gridColumns}
          rows={filteredRows}
          defaultPageSize={15}
          pageSizeOptions={[15, 25, 50]}
          onFilteredRowsChange={setDisplayedRows}
          onRowClick={fullPagePathForRow && onOpenDetailPath ? (row) => onOpenDetailPath(fullPagePathForRow(row)) : undefined}
          emptyText={loading ? 'Đang tải dữ liệu từ máy chủ...' : 'Chưa có dữ liệu phù hợp.'}
        filterSlot={
          schema.filterOptions?.length ? (
            <div style={{ display: 'inline-flex', alignItems: 'center', gap: '6px', flexWrap: 'wrap' }}>
              <select
                className="vc-select"
                value={filterVal}
                onChange={(e) => setFilterVal(e.target.value)}
                aria-label={schema.filterLabel || 'Lọc dữ liệu'}
              >
                <option value="ALL">Tất cả {schema.filterLabel || 'trạng thái'}</option>
                {schema.filterOptions.map((opt) => (
                  <option key={opt.value} value={opt.value}>
                    {opt.label}
                  </option>
                ))}
              </select>
              {filterVal !== 'ALL' ? (
                <button type="button" className="vc-btn mv-btn-sm" onClick={() => setFilterVal('ALL')}>
                  Xóa lọc
                </button>
              ) : null}
            </div>
          ) : null
        }
        toolbarExtra={
          <button type="button" className="vc-btn" onClick={loadData} disabled={loading}>
            {loading ? 'Đang tải...' : '↻ Làm mới'}
          </button>
        }
        />
      </div>

      <RecordDetailDrawer
        open={Boolean(detailRow)}
        row={detailRow}
        schema={schema}
        onClose={() => setDetailRow(null)}
        onEdit={openEdit}
        onDelete={handleDelete}
        onRunAction={runAction}
      />

      {modalOpen ? (
        <div
          className="vc-modal-backdrop"
          role="dialog"
          aria-modal="true"
          aria-label={editingRow ? 'Cập nhật bản ghi' : 'Thêm mới bản ghi'}
          onMouseDown={(e) => {
            modalBackdropDown.current = e.target === e.currentTarget;
          }}
          onClick={(e) => {
            if (modalBackdropDown.current && e.target === e.currentTarget) {
              setModalOpen(false);
            }
            modalBackdropDown.current = false;
          }}
        >
          <div className="vc-modal">
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '14px' }}>
              <h3 style={{ margin: 0, fontSize: '17px', color: '#0f172a' }}>
                {editingRow ? 'Cập nhật bản ghi' : 'Thêm mới bản ghi'}
              </h3>
              <button type="button" className="vc-btn mv-btn-sm" onClick={() => setModalOpen(false)}>
                Đóng
              </button>
            </div>
            <form onSubmit={handleSave}>
              <div className="mv-form-grid">
                {(schema.fields || []).map((f) => (
                  <div key={f.name} className={`mv-field ${f.full ? 'full' : ''}`}>
                    <label htmlFor={`fld-${f.name}`}>{f.label}</label>
                    {f.type === 'select' ? (
                      <select
                        id={`fld-${f.name}`}
                        className="vc-select"
                        value={formState[f.name] ?? ''}
                        onChange={(e) => setFormState((prev) => ({ ...prev, [f.name]: e.target.value }))}
                      >
                        {(f.options || []).map((opt) => (
                          <option key={opt} value={opt}>
                            {opt}
                          </option>
                        ))}
                      </select>
                    ) : (
                      <input
                        id={`fld-${f.name}`}
                        type={f.type || 'text'}
                        className="vc-input"
                        value={formState[f.name] ?? ''}
                        placeholder={f.placeholder || ''}
                        required={Boolean(f.required)}
                        onChange={(e) => setFormState((prev) => ({ ...prev, [f.name]: e.target.value }))}
                      />
                    )}
                  </div>
                ))}
              </div>
              <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '8px', marginTop: '16px' }}>
                <button type="button" className="vc-btn" onClick={() => setModalOpen(false)}>
                  Hủy bỏ
                </button>
                <button type="submit" className="vc-btn vc-btn-primary" disabled={saving}>
                  {saving ? 'Đang lưu...' : 'Lưu xuống DB'}
                </button>
              </div>
            </form>
          </div>
        </div>
      ) : null}
    </div>
  );
}
