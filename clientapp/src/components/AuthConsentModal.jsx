import React, { useEffect, useState } from 'react';
import { apiGet, apiPost } from '../api.js';
import {
  VINACORE_CONSENT_POLICY_VERSION,
  VinaConsentCheckbox,
  validateVinaConsentState
} from '../vinacore-ui/index.js';

export function AuthConsentPanel({ session, onSessionChanged, onToast, onCloseModal }) {
  const [tab, setTab] = useState('login');
  const [email, setEmail] = useState('admin@veloca.vn');
  const [password, setPassword] = useState('Veloca@2026');
  const [fullName, setFullName] = useState('');
  const [phone, setPhone] = useState('');
  const [role, setRole] = useState('Sales');
  const [dealerCode, setDealerCode] = useState('DL-HN01');
  const [tier1, setTier1] = useState(false);
  const [tier2, setTier2] = useState(false);
  const [showConsentError, setShowConsentError] = useState(false);
  const [busy, setBusy] = useState(false);
  const [consentExport, setConsentExport] = useState(null);

  useEffect(() => {
    if (session?.authenticated) {
      apiGet('/api/v1/consent/export')
        .then(setConsentExport)
        .catch(() => {});
    }
  }, [session]);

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
        dealerCode,
        consentProfileAndLogin: tier1,
        consentPreferencesAndAiHistory: tier2,
        policyVersion: VINACORE_CONSENT_POLICY_VERSION
      });
      onToast?.('Đăng ký & lưu đồng thuận NĐ 13/2023 thành công.');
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
      const refreshed = await apiGet('/api/v1/consent/export');
      setConsentExport(refreshed);
    } catch (err) {
      onToast?.(err.message, true);
    } finally {
      setBusy(false);
    }
  };

  const handleLogout = async () => {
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
              <h3 style={{ margin: 0, fontSize: '16px' }}>Phiên đăng nhập: {session.name}</h3>
              <div style={{ fontSize: '13px', color: '#64748b' }}>
                Email: {session.email} • Vai trò: {(session.roles || []).join(', ')}
              </div>
            </div>
            <button type="button" className="vc-btn" onClick={handleLogout}>
              Đăng xuất
            </button>
          </div>
          <div style={{ marginTop: '12px', padding: '12px', background: '#f8fafc', borderRadius: '10px', border: '1px solid #e2e8f0' }}>
            <div style={{ fontWeight: 700, fontSize: '13.5px', marginBottom: '6px' }}>
              Trạng thái Đồng thuận Dữ liệu Cá nhân (Nghị định 13/2023/NĐ-CP · v{session.consent?.policyVersion || '2026.1'})
            </div>
            <div style={{ fontSize: '13px', color: '#334155', display: 'grid', gap: '4px' }}>
              <div>Mức 1 (Hồ sơ &amp; Đăng nhập): <strong>{session.consent?.hasAcceptedTier1 ? 'Đã đồng ý ✓' : 'Chưa đồng ý / Đã rút lại'}</strong></div>
              <div>Mức 2 (Giao diện &amp; Lịch sử Copilot AI): <strong>{session.consent?.hasAcceptedTier2 ? 'Đang bật ✓' : 'Đang tắt'}</strong></div>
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
              <button type="button" className="vc-btn mv-btn-sm" disabled={busy} onClick={() => handleRevoke(true)}>
                Tắt Mức 2 (Lịch sử AI)
              </button>
              <button
                type="button"
                className="vc-btn mv-btn-sm"
                style={{ color: '#b91c1c', borderColor: '#fecaca' }}
                disabled={busy}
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

      <div className="vc-card">
        <div className="mv-auth-tabs">
          <button
            type="button"
            className={`vc-btn ${tab === 'login' ? 'vc-btn-primary' : ''}`}
            onClick={() => setTab('login')}
          >
            Đăng nhập SSO / Tài khoản
          </button>
          <button
            type="button"
            className={`vc-btn ${tab === 'register' ? 'vc-btn-primary' : ''}`}
            onClick={() => setTab('register')}
          >
            Đăng ký (NĐ 13/2023)
          </button>
        </div>

        {tab === 'login' ? (
          <form onSubmit={handleLogin} style={{ display: 'flex', flexDirection: 'column', gap: '12px' }}>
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
                <input
                  id="login-pass"
                  type="password"
                  className="vc-input"
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  required
                />
              </div>
            </div>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: '8px', alignItems: 'center' }}>
              <button type="submit" className="vc-btn vc-btn-primary" disabled={busy}>
                {busy ? 'Đang xác thực...' : 'Đăng nhập'}
              </button>
              <button type="button" className="vc-btn mv-btn-sm" disabled={busy} onClick={() => handleQuickDemo('admin@veloca.vn')}>
                Demo Admin
              </button>
              <button type="button" className="vc-btn mv-btn-sm" disabled={busy} onClick={() => handleQuickDemo('sales@veloca.vn')}>
                Demo Sales (TVBH)
              </button>
              <button type="button" className="vc-btn mv-btn-sm" disabled={busy} onClick={() => handleQuickDemo('ketoan@veloca.vn')}>
                Demo Kế toán
              </button>
            </div>
          </form>
        ) : (
          <form onSubmit={handleRegister} style={{ display: 'flex', flexDirection: 'column', gap: '12px' }}>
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
                <input id="reg-pass" type="password" className="vc-input" value={password} onChange={(e) => setPassword(e.target.value)} required minLength={6} />
              </div>
              <div className="mv-field">
                <label htmlFor="reg-role">Vai trò công việc</label>
                <select id="reg-role" className="vc-select" value={role} onChange={(e) => setRole(e.target.value)}>
                  <option value="Sales">Sales (Tư vấn bán hàng)</option>
                  <option value="DealerManager">DealerManager (Giám đốc đại lý)</option>
                  <option value="Accountant">Accountant (Kế toán)</option>
                  <option value="ServiceAdvisor">ServiceAdvisor (Cố vấn dịch vụ)</option>
                  <option value="CSKH">CSKH (Tổng đài Portal)</option>
                </select>
              </div>
              <div className="mv-field">
                <label htmlFor="reg-dl">Mã Đại lý</label>
                <input id="reg-dl" type="text" className="vc-input" value={dealerCode} onChange={(e) => setDealerCode(e.target.value)} />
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
