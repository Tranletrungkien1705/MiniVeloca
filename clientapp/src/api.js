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
