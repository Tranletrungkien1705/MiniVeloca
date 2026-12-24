import React, { useEffect, useMemo, useState } from 'react';
import { apiGet, apiPost, apiPut, exportCurrentTable } from '../api.js';
import {
  VINACORE_CONSENT_POLICY_VERSION,
  VinaConsentCheckbox,
  useVinaPageExport,
  validateVinaConsentState
} from '../vinacore-ui/index.js';

/** Quản trị gán đại lý cho tài khoản nội bộ; người khác không thấy khối này (máy chủ trả 403). */
function DealerAssignments({ onToast }) {
  const [users, setUsers] = useState([]);
  const [dealers, setDealers] = useState([]);
  useEffect(() => {
    apiGet('/api/auth/users').then((list) => { setUsers(list); return apiGet('/api/master/dealers').then(setDealers); }).catch(() => setUsers([]));
  }, []);
  const assign = async (user, dealerCode) => {
    try {
      await apiPut(`/api/auth/users/${user.id}/dealer`, { dealerCode });
      setUsers((list) => list.map((u) => (u.id === user.id ? { ...u, dealerCode } : u)));
      onToast?.(dealerCode ? `Đã gán ${user.email} vào ${dealerCode}.` : `Đã gỡ đại lý của ${user.email}.`);
    } catch (err) {
      onToast?.(err.message, true);
    }
  };
  if (!users.length) return null;
  return (
    <div className="vc-card">
      <h3 style={{ margin: '0 0 10px', fontSize: '15px' }}>Đại lý của từng tài khoản</h3>
      {users.map((u) => (
        <div key={u.id} style={{ display: 'flex', flexWrap: 'wrap', gap: '8px', alignItems: 'center', justifyContent: 'space-between', padding: '8px 0', borderTop: '1px solid #e2e8f0', fontSize: '13px' }}>
          <span><strong>{u.fullName}</strong> · {u.email} · {u.role}</span>
          <select className="vc-select" style={{ width: 'min(260px, 100%)' }} aria-label={`Đại lý của ${u.email}`} value={u.dealerCode || ''} onChange={(e) => assign(u, e.target.value)}>
            <option value="">Chưa gán</option>
            {dealers.map((d) => <option key={d.id} value={d.dlCode ?? d.DLCode}>{d.dlCode ?? d.DLCode} · {d.dlName ?? d.DLName}</option>)}
          </select>
        </div>
      ))}
    </div>
  );
}

export function AuthConsentPanel({
  session,
  initialTab = 'login',
  registerScreenExport = false,
  onStartSsoLogin,
  onLogout,
  onSessionChanged,
  onToast,
  onCloseModal
}) {
  const [tab, setTab] = useState(initialTab);
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [showPass, setShowPass] = useState(false);
  const [fullName, setFullName] = useState('');
  const [phone, setPhone] = useState('');
  const [role, setRole] = useState('Sales');
  const [tier1, setTier1] = useState(false);
  const [tier2, setTier2] = useState(false);
  const [showConsentError, setShowConsentError] = useState(false);
  const [busy, setBusy] = useState(false);
  const [consentStatus, setConsentStatus] = useState(null);
  const [consentExport, setConsentExport] = useState(null);

  useEffect(() => {
    setTab(initialTab);
  }, [initialTab]);

  useEffect(() => {
    if (session?.authenticated) {
      Promise.all([
        apiGet('/api/v1/consent/me').catch(() => null),
        apiGet('/api/v1/consent/export').catch(() => null)
      ]).then(([status, exp]) => {
        if (status) setConsentStatus(status);
        if (exp) setConsentExport(exp);
      });
    } else {
      setConsentStatus(null);
      setConsentExport(null);
    }
  }, [session]);

  const exportRows = useMemo(() => {
    if (!session?.authenticated) {
      return [['Chưa đăng nhập', '—', '—', '—', 'Vui lòng đăng nhập MiniSSO']];
    }
    return [
      [
        session.name || '—',
        session.email || '—',
        session.tenant || 'VinaCore',
        (session.roles || []).join(', ') || 'User',
        consentStatus?.hasAcceptedTier1 ? 'Đã đồng ý Mức 1' : 'Quản lý tại MiniSSO'
      ]
    ];
  }, [session, consentStatus]);

  useVinaPageExport(
    registerScreenExport
      ? {
          title: 'Hồ sơ Tài khoản MiniSSO & Đồng thuận NĐ 13/2023',
          onExportExcel: () =>
            exportCurrentTable(
              'xlsx',
              'Hồ sơ Tài khoản MiniSSO & Đồng thuận NĐ 13/2023',
              ['Họ và tên', 'Email', 'Tổ chức (Tenant)', 'Vai trò', 'Trạng thái NĐ 13'],
              exportRows,
              'MiniVeloca Enterprise • Đồng bộ định danh tập trung MiniSSO',
              'miniveloca-tai-khoan-minisso'
            ),
          onExportPdf: () =>
            exportCurrentTable(
              'pdf',
              'Hồ sơ Tài khoản MiniSSO & Đồng thuận NĐ 13/2023',
              ['Họ và tên', 'Email', 'Tổ chức (Tenant)', 'Vai trò', 'Trạng thái NĐ 13'],
              exportRows,
              'MiniVeloca Enterprise • Đồng bộ định danh tập trung MiniSSO',
              'miniveloca-tai-khoan-minisso'
            )
        }
      : null,
    [registerScreenExport, exportRows]
  );

  const ssoRegisterUrl = session?.ssoRegisterUrl || 'https://minisso-pw2f.onrender.com/register';
  const ssoPortalUrl = session?.ssoPortalUrl || 'https://minisso-pw2f.onrender.com/portal';
  const ssoAuthority = session?.ssoAuthority || 'https://minisso-pw2f.onrender.com';

  const handleLogin = async (e) => {
    e.preventDefault();
    setBusy(true);
    try {
      await apiPost('/api/auth/login', { email, password });
      onToast?.('Đăng nhập MiniVeloca thành công.');
      await onSessionChanged?.();
      onCloseModal?.();
    } catch (err) {
      onToast?.(err.message || 'Đăng nhập thất bại.', true);
    } finally {
      setBusy(false);
    }
  };

  const handleRegister = async (e) => {
    e.preventDefault();
    const check = validateVinaConsentState(tier1);
    if (!check.valid) {
      setShowConsentError(true);
      onToast?.(check.message, true);
      return;
    }

    setShowConsentError(false);
    setBusy(true);
    try {
      await apiPost('/api/auth/register', {
        email,
        password,
        fullName,
        phone,
        role,
        consentProfileAndLogin: tier1,
        consentPreferencesAndAiHistory: tier2,
        policyVersion: VINACORE_CONSENT_POLICY_VERSION
      });
      onToast?.('Đã tạo tài khoản. Quản trị gán đại lý xong, bạn đăng nhập lại để xem dữ liệu.');
      await onSessionChanged?.();
      onCloseModal?.();
    } catch (err) {
      onToast?.(err.message || 'Không thể đăng ký.', true);
    } finally {
      setBusy(false);
    }
  };

  const handleQuickDemo = async (demoEmail) => {
    setBusy(true);
    try {
      await apiPost('/api/auth/login', { email: demoEmail, password: 'Veloca@2026' });
      onToast?.(`Đã chuyển phiên sang ${demoEmail}.`);
      await onSessionChanged?.();
      onCloseModal?.();
    } catch (err) {
      onToast?.(err.message, true);
    } finally {
      setBusy(false);
    }
  };

  const handleRevoke = async (tier2Only) => {
    setBusy(true);
    try {
      await apiPost('/api/v1/consent/revoke', { revokeTier2Only: tier2Only });
      onToast?.(tier2Only ? 'Đã tắt đồng thuận Mức 2 (lưu lịch sử AI).' : 'Đã thu hồi đồng thuận dữ liệu cá nhân.');
      await onSessionChanged?.();
      const [status, exp] = await Promise.all([
        apiGet('/api/v1/consent/me').catch(() => null),
        apiGet('/api/v1/consent/export').catch(() => null)
      ]);
      if (status) setConsentStatus(status);
      if (exp) setConsentExport(exp);
    } catch (err) {
      onToast?.(err.message, true);
    } finally {
      setBusy(false);
    }
  };

  const handleLogoutClick = async () => {
    if (onLogout) {
      await onLogout();
      return;
    }
    await apiPost('/api/auth/logout', {});
    onToast?.('Đã đăng xuất.');
    await onSessionChanged?.();
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '14px' }}>
      {session?.authenticated ? (
        <div className="vc-card">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '8px' }}>
            <div>
              <h3 style={{ margin: 0, fontSize: '16px' }}>
                [{session.tenant || 'VinaCore'}] {session.name}
              </h3>
              <div style={{ fontSize: '13px', color: '#64748b' }}>
                Email: {session.email} • Tổ chức: <strong>{session.tenant || 'VinaCore'}</strong> • Vai trò:{' '}
                {(session.roles || []).join(', ') || 'User'}
              </div>
            </div>
            <button type="button" className="vc-btn" onClick={handleLogoutClick}>
              Đăng xuất
            </button>
          </div>
          <div style={{ marginTop: '12px', padding: '12px', background: '#f8fafc', borderRadius: '10px', border: '1px solid #e2e8f0' }}>
            <div style={{ fontWeight: 700, fontSize: '13.5px', marginBottom: '6px' }}>
              Trạng thái Đồng thuận Dữ liệu Cá nhân (Nghị định 13/2023/NĐ-CP · v
              {consentStatus?.policyVersion || VINACORE_CONSENT_POLICY_VERSION})
            </div>
            <div style={{ fontSize: '13px', color: '#334155', display: 'grid', gap: '4px' }}>
              <div>
                Mức 1 (Hồ sơ &amp; Đăng nhập):{' '}
                <strong>{consentStatus?.hasAcceptedTier1 ? 'Đã đồng ý ✓' : 'Quản lý tập trung tại MiniSSO'}</strong>
              </div>
              <div>
                Mức 2 (Giao diện &amp; Lịch sử Copilot AI):{' '}
                <strong>{consentStatus?.hasAcceptedTier2 ? 'Đang bật ✓' : 'Đang tắt'}</strong>
              </div>
            </div>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: '8px', marginTop: '10px' }}>
              <a
                href="/api/v1/consent/export?download=1"
                target="_blank"
                rel="noopener noreferrer"
                className="vc-btn vc-btn-xml mv-btn-sm"
              >
                Tải JSON Dữ liệu Cá nhân
              </a>
              <a
                href={`${ssoAuthority}/privacy-consent`}
                target="_blank"
                rel="noopener noreferrer"
                className="vc-btn mv-btn-sm"
              >
                Quản trị tại MiniSSO →
              </a>
              <button type="button" className="vc-btn mv-btn-sm" disabled={busy || !consentStatus?.hasAcceptedTier2} onClick={() => handleRevoke(true)}>
                Tắt Mức 2 (Lịch sử AI)
              </button>
              <button
                type="button"
                className="vc-btn mv-btn-sm"
                style={{ color: '#b91c1c', borderColor: '#fecaca' }}
                disabled={busy || !consentStatus?.hasAcceptedTier1}
                onClick={() => handleRevoke(false)}
              >
                Thu hồi Toàn bộ Đồng thuận
              </button>
            </div>
            {consentExport?.history?.length ? (
              <div style={{ marginTop: '10px', fontSize: '12px', color: '#64748b' }}>
                Số bản ghi lịch sử đồng thuận bất biến trong CSDL: <strong>{consentExport.history.length}</strong>
              </div>
            ) : null}
          </div>
        </div>
      ) : null}

      {session?.authenticated ? <DealerAssignments onToast={onToast} /> : null}

      <div className="vc-card">
        <div className="mv-auth-tabs">
          <button
            type="button"
            className={`vc-btn ${tab === 'login' ? 'vc-btn-primary' : ''}`}
            onClick={() => setTab('login')}
          >
            Đăng nhập MiniSSO
          </button>
          <button
            type="button"
            className={`vc-btn ${tab === 'register' ? 'vc-btn-primary' : ''}`}
            onClick={() => setTab('register')}
          >
            Đăng ký tài khoản
          </button>
        </div>

        {tab === 'login' ? (
          <div style={{ display: 'flex', flexDirection: 'column', gap: '14px' }}>
            <div
              style={{
                padding: '14px',
                borderRadius: '10px',
                background: '#eff6ff',
                border: '1px solid #bfdbfe',
                display: 'flex',
                flexDirection: 'column',
                gap: '10px'
              }}
            >
              <div style={{ fontWeight: 700, fontSize: '14px', color: '#1e3a8a' }}>
                Xác thực Tập trung MiniSSO (OAuth2 / OIDC PKCE)
              </div>
              <div style={{ fontSize: '13px', color: '#334155', lineHeight: 1.5 }}>
                Đăng nhập một lần cho toàn bộ hệ sinh thái VinaCore &amp; tự động đồng bộ Tổ chức (Tenant) và Vai trò.
              </div>
              <div style={{ display: 'flex', flexWrap: 'wrap', gap: '8px', alignItems: 'center' }}>
                <button
                  type="button"
                  className="vc-btn vc-btn-primary"
                  onClick={onStartSsoLogin}
                >
                  🔐 Đăng nhập tập trung qua MiniSSO
                </button>
                <a
                  href={ssoRegisterUrl}
                  target="_blank"
                  rel="noopener noreferrer"
                  className="vc-btn"
                >
                  Đăng ký tài khoản mới
                </a>
                <a
                  href={ssoPortalUrl}
                  target="_blank"
                  rel="noopener noreferrer"
                  className="vc-btn mv-btn-sm"
                >
                  Cổng ứng dụng MiniSSO
                </a>
              </div>
            </div>

            <form
              onSubmit={handleLogin}
              style={{
                display: 'flex',
                flexDirection: 'column',
                gap: '12px',
                paddingTop: '10px',
                borderTop: '1px solid #e2e8f0'
              }}
            >
              <div style={{ fontSize: '12.5px', fontWeight: 700, color: '#475569' }}>
                Hoặc đăng nhập bằng tài khoản cục bộ MiniVeloca
              </div>
              <div className="mv-form-grid">
                <div className="mv-field">
                  <label htmlFor="login-email">Email công việc</label>
                  <input
                    id="login-email"
                    type="email"
                    className="vc-input"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                    required
                  />
                </div>
                <div className="mv-field">
                  <label htmlFor="login-pass">Mật khẩu</label>
                  <div className="mv-pass-wrap">
                    <input
                      id="login-pass"
                      type={showPass ? 'text' : 'password'}
                      className="vc-input"
                      value={password}
                      onChange={(e) => setPassword(e.target.value)}
                      required
                    />
                    <button type="button" className="mv-pass-toggle" onClick={() => setShowPass((v) => !v)} aria-label={showPass ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}>
                      {showPass ? '🙈' : '👁'}
                    </button>
                  </div>
                </div>
              </div>
              <div style={{ display: 'flex', flexWrap: 'wrap', gap: '8px', alignItems: 'center' }}>
                <button type="submit" className="vc-btn" disabled={busy}>
                  {busy ? 'Đang xác thực...' : 'Đăng nhập cục bộ'}
                </button>
                {import.meta.env.DEV && (
                  <>
                    <button type="button" className="vc-btn mv-btn-sm" disabled={busy} onClick={() => handleQuickDemo('admin@veloca.vn')}>
                      Demo Admin
                    </button>
                    <button type="button" className="vc-btn mv-btn-sm" disabled={busy} onClick={() => handleQuickDemo('sales@veloca.vn')}>
                      Demo Sales (TVBH)
                    </button>
                    <button type="button" className="vc-btn mv-btn-sm" disabled={busy} onClick={() => handleQuickDemo('ketoan@veloca.vn')}>
                      Demo Kế toán
                    </button>
                  </>
                )}
              </div>
            </form>
          </div>
        ) : (
          <form onSubmit={handleRegister} style={{ display: 'flex', flexDirection: 'column', gap: '12px' }}>
            <div
              style={{
                padding: '10px 12px',
                borderRadius: '8px',
                background: '#f8fafc',
                border: '1px solid #e2e8f0',
                fontSize: '12.5px',
                color: '#334155',
                display: 'flex',
                flexWrap: 'wrap',
                alignItems: 'center',
                justifyContent: 'space-between',
                gap: '8px'
              }}
            >
              <span>Bạn muốn tạo tài khoản dùng chung cho toàn bộ 39 ứng dụng?</span>
              <a
                href={ssoRegisterUrl}
                target="_blank"
                rel="noopener noreferrer"
                className="vc-btn mv-btn-sm vc-btn-xml"
              >
                Đăng ký tài khoản mới →
              </a>
            </div>

            <div className="mv-form-grid">
              <div className="mv-field">
                <label htmlFor="reg-name">Họ và tên</label>
                <input id="reg-name" type="text" className="vc-input" value={fullName} onChange={(e) => setFullName(e.target.value)} required />
              </div>
              <div className="mv-field">
                <label htmlFor="reg-email">Email</label>
                <input id="reg-email" type="email" className="vc-input" value={email} onChange={(e) => setEmail(e.target.value)} required />
              </div>
              <div className="mv-field">
                <label htmlFor="reg-phone">Số điện thoại</label>
                <input id="reg-phone" type="tel" className="vc-input" value={phone} onChange={(e) => setPhone(e.target.value)} />
              </div>
              <div className="mv-field">
                <label htmlFor="reg-pass">Mật khẩu (&gt;= 6 ký tự)</label>
                <div className="mv-pass-wrap">
                  <input id="reg-pass" type={showPass ? 'text' : 'password'} className="vc-input" value={password} onChange={(e) => setPassword(e.target.value)} required minLength={6} />
                  <button type="button" className="mv-pass-toggle" onClick={() => setShowPass((v) => !v)} aria-label={showPass ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}>
                    {showPass ? '🙈' : '👁'}
                  </button>
                </div>
              </div>
              <div className="mv-field">
                <label htmlFor="reg-role">Vai trò công việc</label>
                <select id="reg-role" className="vc-select" value={role} onChange={(e) => setRole(e.target.value)}>
                  <option value="Sales">Sales (Tư vấn bán hàng)</option>
                  <option value="ServiceAdvisor">ServiceAdvisor (Cố vấn dịch vụ)</option>
                  <option value="CSKH">CSKH (Tổng đài Portal)</option>
                </select>
              </div>
            </div>

            <VinaConsentCheckbox
              consentProfileAndLogin={tier1}
              consentPreferencesAndAiHistory={tier2}
              onChangeTier1={(v) => {
                setTier1(v);
                if (v) setShowConsentError(false);
              }}
              onChangeTier2={setTier2}
              showError={showConsentError}
            />

            <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '8px' }}>
              <button
                type="submit"
                className="vc-btn vc-btn-primary"
                disabled={busy || !tier1}
                title={!tier1 ? 'Cần tích đồng ý Mức 1 (NĐ 13/2023) để đăng ký' : undefined}
              >
                {busy ? 'Đang tạo tài khoản...' : 'Đăng ký Tài khoản'}
              </button>
            </div>
          </form>
        )}
      </div>
    </div>
  );
}
