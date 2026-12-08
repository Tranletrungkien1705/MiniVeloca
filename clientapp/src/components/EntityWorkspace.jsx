import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { apiDelete, apiGet, apiPost, apiPut } from '../api.js';
import { MODULE_SCHEMAS, STATUS_BADGE } from '../config/moduleSchemas.js';
import { VinaDataGrid } from '../vinacore-ui/index.js';

export function EntityWorkspace({ moduleKey, refreshNonce, onToast, onAfterMutate }) {
  const schema = MODULE_SCHEMAS[moduleKey];
  const [rows, setRows] = useState([]);
  const [loading, setLoading] = useState(true);
  const [modalOpen, setModalOpen] = useState(false);
  const [editingRow, setEditingRow] = useState(null);
  const [formState, setFormState] = useState({});
  const [saving, setSaving] = useState(false);

  const loadData = useCallback(async () => {
    if (!schema) return;
    setLoading(true);
    try {
      const data = await apiGet(schema.endpoint);
      setRows(Array.isArray(data) ? data : []);
    } catch (err) {
      onToast?.(err.message || 'Không tải được dữ liệu.', true);
    } finally {
      setLoading(false);
    }
  }, [schema, onToast]);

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
      const payload = { ...formState };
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

    const hasActions = schema.canEdit || schema.canDelete || (schema.rowActions?.length ?? 0) > 0;
    if (hasActions) {
      cols.push({
        key: '_actions',
        header: 'Thao tác',
        nowrap: true,
        render: (_v, row) => (
          <div className="mv-row-actions">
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
    }
    return cols;
  }, [schema]);

  if (!schema) {
    return <div className="vc-card">Phân hệ không tồn tại.</div>;
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '14px' }}>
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

      <VinaDataGrid
        columns={gridColumns}
        rows={rows}
        defaultPageSize={15}
        pageSizeOptions={[15, 25, 50]}
        excelUrl={`/api/export/excel?module=${schema.exportModule || moduleKey}`}
        pdfUrl={`/api/export/pdf?module=${schema.exportModule || moduleKey}`}
        emptyText={loading ? 'Đang tải dữ liệu từ máy chủ...' : 'Chưa có dữ liệu phù hợp.'}
        toolbarExtra={
          <button type="button" className="vc-btn" onClick={loadData} disabled={loading}>
            {loading ? 'Đang tải...' : '↻ Làm mới'}
          </button>
        }
      />

      {modalOpen ? (
        <div
          className="vc-modal-backdrop"
          role="dialog"
          aria-modal="true"
          aria-label={editingRow ? 'Cập nhật bản ghi' : 'Thêm mới bản ghi'}
          onClick={() => setModalOpen(false)}
        >
          <div className="vc-modal" onClick={(e) => e.stopPropagation()}>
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
