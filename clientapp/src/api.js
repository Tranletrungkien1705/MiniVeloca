async function parseResponse(res) {
  const ct = res.headers.get('content-type') || '';
  if (ct.includes('application/json')) {
    const data = await res.json();
    if (!res.ok) {
      throw new Error(data?.message || data?.error || `Lỗi máy chủ (${res.status})`);
    }
    return data;
  }
  const text = await res.text();
  if (!res.ok) {
    throw new Error(text || `Lỗi máy chủ (${res.status})`);
  }
  return text;
}

export async function apiGet(url) {
  const res = await fetch(url, { credentials: 'include' });
  return parseResponse(res);
}

export async function apiPost(url, body = {}) {
  const res = await fetch(url, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    credentials: 'include',
    body: JSON.stringify(body)
  });
  return parseResponse(res);
}

export async function apiPut(url, body = {}) {
  const res = await fetch(url, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    credentials: 'include',
    body: JSON.stringify(body)
  });
  return parseResponse(res);
}

export async function apiDelete(url) {
  const res = await fetch(url, {
    method: 'DELETE',
    credentials: 'include'
  });
  return parseResponse(res);
}

export async function downloadExport(url, fallbackName, opts = {}) {
  const headers = {};
  if (opts.body !== undefined) headers['Content-Type'] = 'application/json';
  const res = await fetch(url, {
    method: opts.method || 'GET',
    credentials: 'include',
    headers,
    body: opts.body !== undefined ? JSON.stringify(opts.body) : undefined
  });
  if (!res.ok) {
    const errTxt = await res.text();
    let msg = `Xuất tệp thất bại (HTTP ${res.status})`;
    try {
      const j = JSON.parse(errTxt);
      if (j?.error || j?.message) msg = j.error || j.message;
    } catch (parseErr) {
      console.debug('[Export] Non-JSON error response:', parseErr?.message || parseErr);
    }
    throw new Error(msg);
  }
  const blob = await res.blob();
  const blobUrl = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = blobUrl;
  a.download = fallbackName;
  document.body.appendChild(a);
  a.click();
  a.remove();
  setTimeout(() => URL.revokeObjectURL(blobUrl), 2000);
}

export function slugifyVietnamese(value, fallback = 'du-lieu-miniveloca') {
  const slug = String(value || '')
    .toLowerCase()
    .replace(/đ/g, 'd')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/(^-|-$)/g, '');
  return slug || fallback;
}

export function exportCurrentTable(kind, title, columns, rows, subtitle = '', fileSlug = '') {
  const isXlsx = kind === 'xlsx';
  const url = isXlsx ? '/api/export/table.xlsx' : '/api/export/table.pdf';
  const baseName = slugifyVietnamese(fileSlug || title);
  const filename = `${baseName}.${kind}`;
  return downloadExport(url, filename, {
    method: 'POST',
    body: {
      title,
      subtitle,
      fileName: filename,
      columns,
      rows
    }
  });
}

export function fmtVnd(value) {
  const num = Number(value ?? 0);
  if (Number.isNaN(num)) return '0 đ';
  return `${Math.round(num).toLocaleString('vi-VN')} đ`;
}

export function fmtNum(value) {
  const num = Number(value ?? 0);
  if (Number.isNaN(num)) return '0';
  return num.toLocaleString('vi-VN');
}

export function fmtPercent(value) {
  const num = Number(value ?? 0);
  if (Number.isNaN(num)) return '0%';
  return `${num.toFixed(1)}%`;
}
