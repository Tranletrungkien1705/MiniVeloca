import React, { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { apiGet, apiPost } from './api.js';
import { AuthConsentPanel } from './components/AuthConsentModal.jsx';
import { DashboardView } from './components/DashboardView.jsx';
import { EntityWorkspace } from './components/EntityWorkspace.jsx';
import {
  BulletinDetailPage,
  ContractDetailPage,
  GuaranteeDetailPage,
  HandoverDetailPage
} from './components/VelocaDetailPages.jsx';
import { SIDEBAR_GROUPS } from './config/moduleSchemas.js';

function parseVelocaDetailPath(pathname) {
  const p = pathname || '/';
  const cMatch = p.match(/^\/contracts\/([^/]+)\/?$/i);
  if (cMatch) return { kind: 'contracts', param: decodeURIComponent(cMatch[1]), moduleKey: 'contracts', label: `Hợp đồng ${decodeURIComponent(cMatch[1])}` };
  const hMatch = p.match(/^\/handovers\/([^/]+)\/?$/i);
  if (hMatch) return { kind: 'handovers', param: decodeURIComponent(hMatch[1]), moduleKey: 'handovers', label: `Biên bản Bàn giao ${decodeURIComponent(hMatch[1])}` };
  const bMatch = p.match(/^\/bulletins\/([^/]+)\/?$/i);
  if (bMatch) return { kind: 'bulletins', param: decodeURIComponent(bMatch[1]), moduleKey: 'bulletins', label: `Bản tin ${decodeURIComponent(bMatch[1])}` };
  const gMatch = p.match(/^\/guarantees\/([^/]+)\/?$/i);
  if (gMatch) return { kind: 'guarantees', param: decodeURIComponent(gMatch[1]), moduleKey: 'guarantees', label: `Bảo hành ${decodeURIComponent(gMatch[1])}` };
  return null;
}
import {
  VinaSkyTopbar,
  VinaNotifBell,
  VinaRowDetailHost,
  VinaLanguageSwitcher,
  VinaCopilotDrawer,
  VinaPageExportProvider,
  useVinaPageExportContext
} from './vinacore-ui/index.js';

const CarBrandIcon = () => (
  <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.9" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <path d="M19 17h2c.6 0 1-.4 1-1v-3c0-.9-.7-1.7-1.5-1.9C18.7 10.6 16 10 16 10s-1.3-1.4-2.2-2.3c-.5-.4-1.1-.7-1.8-.7H5c-.6 0-1.1.4-1.4.9l-1.4 2.9A3.7 3.7 0 0 0 2 12v4c0 .6.4 1 1 1h2" />
    <circle cx="7" cy="17" r="2" />
    <path d="M9 17h6" />
    <circle cx="17" cy="17" r="2" />
  </svg>
);

const UserIcon = () => (
  <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.9" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <path d="M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2" />
    <circle cx="12" cy="7" r="4" />
  </svg>
);

const LogOutIcon = () => (
  <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.9" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4" />
    <polyline points="16 17 21 12 16 7" />
    <line x1="21" x2="9" y1="12" y2="12" />
  </svg>
);

const SHORT_GROUP_LABELS = {
  'Khách hàng & Chăm sóc': 'Khách hàng & CSKH',
  'Hợp đồng, Giá & Kho xe': 'Hợp đồng & Kho xe',
  'Bàn giao, Bảo hành & Bảo hiểm': 'Bàn giao & Bảo hành',
  'Danh mục & Tài khoản': 'Danh mục & Tài khoản'
};

const TOP_NAV_GROUPS = SIDEBAR_GROUPS.map((grp, idx) => ({
  id: `mv-grp-${idx}`,
  label: SHORT_GROUP_LABELS[grp.group] || grp.group,
  items: grp.items.map((it) => ({
    id: it.key,
    label: it.label,
    badge: it.badge
  }))
}));

const DEFAULT_SESSION = {
  authenticated: false,
  name: null,
  email: null,
  tenant: null,
  roles: [],
  ssoAuthority: 'https://minisso-pw2f.onrender.com',
  ssoLoginUrl: '/api/auth/sso/login',
  ssoRegisterUrl: 'https://minisso-pw2f.onrender.com/register',
  ssoPortalUrl: 'https://minisso-pw2f.onrender.com/portal'
};

function AppInner() {
  const initialDetail = useMemo(() => parseVelocaDetailPath(window.location.pathname), []);
  const [activeKey, setActiveKey] = useState(initialDetail?.moduleKey || 'dashboard');
  const [detailView, setDetailView] = useState(initialDetail);
  const [session, setSession] = useState({ ...DEFAULT_SESSION, checked: false });
  const [ssoError, setSsoError] = useState(
    () => new URLSearchParams(window.location.search).get('sso_error') || ''
  );
  const [authModalOpen, setAuthModalOpen] = useState(false);
  const [authModalTab, setAuthModalTab] = useState('login');
  const [dashboardData, setDashboardData] = useState(null);
  const [dashboardLoading, setDashboardLoading] = useState(true);
  const [runningSync, setRunningSync] = useState(false);
  const [exportBusy, setExportBusy] = useState('');
  const [refreshNonce, setRefreshNonce] = useState(0);
  const [toast, setToast] = useState(null);
  const authBackdropDown = useRef(false);

  const { exportConfig, setExportConfig } = useVinaPageExportContext();

  const showToast = useCallback((message, isError = false) => {
    setToast({ message, isError, id: Date.now() });
  }, []);

  useEffect(() => {
    if (!toast) return undefined;
    const t = setTimeout(() => setToast(null), 4000);
    return () => clearTimeout(t);
  }, [toast]);

  // Clear previous screen's export config whenever active screen changes
  useEffect(() => {
    setExportConfig(null);
  }, [activeKey, detailView, setExportConfig]);

  useEffect(() => {
    const onPopState = () => {
      const next = parseVelocaDetailPath(window.location.pathname);
      setDetailView(next);
      if (next?.moduleKey) setActiveKey(next.moduleKey);
    };
    window.addEventListener('popstate', onPopState);
    return () => window.removeEventListener('popstate', onPopState);
  }, []);

  // Handle ?sso_error=... cleanly on OAuth2 callback failure
  useEffect(() => {
    const params = new URLSearchParams(window.location.search);
    if (params.get('sso_error')) {
      params.delete('sso_error');
      const clean = `${window.location.pathname}${params.toString() ? `?${params}` : ''}${window.location.hash}`;
      window.history.replaceState({}, '', clean);
    }
  }, []);

  const loadSession = useCallback(async () => {
    try {
      const s = await apiGet('/api/auth/session');
      setSession((prev) => ({ ...prev, ...s, checked: true }));
    } catch {
      setSession({ ...DEFAULT_SESSION, checked: true });
    }
  }, []);

  const loadDashboard = useCallback(async () => {
    setDashboardLoading(true);
    try {
      const d = await apiGet('/api/dashboard');
      setDashboardData(d);
    } catch (err) {
      showToast(err.message || 'Không tải được dữ liệu Dashboard.', true);
    } finally {
      setDashboardLoading(false);
    }
  }, [showToast]);

  useEffect(() => {
    loadSession();
  }, [loadSession]);

  useEffect(() => {
    if (session.authenticated) loadDashboard();
  }, [session.authenticated, loadDashboard]);

  const startSsoLogin = useCallback(() => {
    const returnTo = `${window.location.pathname}${window.location.search}${window.location.hash}`;
    const base = session?.ssoLoginUrl || '/api/auth/sso/login';
    window.location.assign(`${base}?returnTo=${encodeURIComponent(returnTo)}`);
  }, [session?.ssoLoginUrl]);

  const ssoRetrying = Boolean(
    ssoError &&
      (() => {
        try {
          return sessionStorage.getItem('vc_sso_retried') !== '1';
        } catch {
          return false;
        }
      })()
  );

  // Full-page redirect to MiniSSO when unauthenticated
  useEffect(() => {
    if (session.authenticated) {
      try {
        sessionStorage.removeItem('vc_sso_retried');
      } catch (err) {
        console.debug('[SSO] sessionStorage removeItem skipped:', err?.message || err);
      }
      return;
    }
    if (!session.checked) return;
    if (!ssoError) {
      startSsoLogin();
      return;
    }
    try {
      if (sessionStorage.getItem('vc_sso_retried') !== '1') {
        const t = setTimeout(() => {
          try {
            sessionStorage.setItem('vc_sso_retried', '1');
          } catch (err) {
            console.debug('[SSO] sessionStorage setItem skipped:', err?.message || err);
          }
          startSsoLogin();
        }, 1200);
        return () => clearTimeout(t);
      }
    } catch (err) {
      console.debug('[SSO] sessionStorage unavailable:', err?.message || err);
    }
  }, [session.checked, session.authenticated, ssoError, startSsoLogin]);

  const handleLogout = useCallback(async () => {
    let ssoLogoutUrl = null;
    try {
      const res = await apiPost('/api/auth/logout', {});
      ssoLogoutUrl = res?.ssoLogoutUrl || null;
    } catch (err) {
      console.warn('[Auth] Logout warning:', err?.message || err);
    }
    setSession((prev) => ({
      ...prev,
      authenticated: false,
      name: null,
      email: null,
      tenant: null,
      roles: []
    }));
    showToast('Đã đăng xuất phiên làm việc.');
    if (ssoLogoutUrl) {
      window.location.assign(ssoLogoutUrl);
    }
  }, [showToast]);

  const currentContext = useMemo(() => {
    if (detailView) {
      const parent = SIDEBAR_GROUPS.find(g => g.items.some(i => i.key === detailView.moduleKey));
      return { group: parent?.group || 'MiniVeloca', label: detailView.label };
    }
    for (const g of SIDEBAR_GROUPS) {
      const found = g.items.find((i) => i.key === activeKey);
      if (found) return { group: g.group, label: found.label };
    }
    return { group: 'MiniVeloca', label: 'MiniVeloca Enterprise' };
  }, [activeKey, detailView]);

  const handleScreenExport = async (kind) => {
    if (exportBusy) return;
    const handler = kind === 'xlsx' ? exportConfig?.onExportExcel : exportConfig?.onExportPdf;
    if (!handler) {
      showToast(`Màn hình "${currentContext.label}" đang chuẩn bị dữ liệu để xuất ${kind.toUpperCase()}.`, true);
      return;
    }
    setExportBusy(kind);
    try {
      await handler();
      showToast(`Đã xuất ${kind === 'xlsx' ? 'Excel (.xlsx)' : 'PDF (.pdf)'} cho: ${exportConfig?.title || currentContext.label}.`);
    } catch (err) {
      showToast(err?.message || 'Xuất tệp thất bại.', true);
    } finally {
      setExportBusy('');
    }
  };

  const handleRunPriceSync = async () => {
    setRunningSync(true);
    try {
      const run = await apiPost('/api/skycic/price-sync/run', {});
      showToast(`JobCapNhatGiaHangHoa hoàn tất: ${run.skusProcessed} SKU, cập nhật ${run.pricesUpdated} giá.`);
      await loadDashboard();
      setRefreshNonce((n) => n + 1);
    } catch (err) {
      showToast(err.message || 'Lỗi chạy job đồng bộ giá.', true);
    } finally {
      setRunningSync(false);
    }
  };

  const navigateDetailPath = useCallback((path) => {
    const parsed = parseVelocaDetailPath(path);
    if (!parsed) return;
    if (window.location.pathname !== path) {
      window.history.pushState({}, '', path);
    }
    setDetailView(parsed);
    setActiveKey(parsed.moduleKey);
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }, []);

  const handleSelectNav = (key) => {
    if (typeof key === 'string' && key.startsWith('/')) {
      navigateDetailPath(key);
      return;
    }
    if (window.location.pathname !== '/') {
      window.history.pushState({}, '', '/');
    }
    setDetailView(null);
    setActiveKey(key);
  };

  const openAuthModal = (tab = 'login') => {
    setAuthModalTab(tab);
    setAuthModalOpen(true);
  };

  const hasExport = Boolean(exportConfig?.onExportExcel || exportConfig?.onExportPdf);

  if (!session.checked || (!session.authenticated && (!ssoError || ssoRetrying))) {
    return (
      <div
        style={{
          minHeight: '100dvh',
          display: 'grid',
          placeItems: 'center',
          background: '#0f172a',
          color: '#e2e8f0',
          fontSize: '15px',
          fontWeight: 600,
          padding: '16px',
          textAlign: 'center'
        }}
      >
        Đang đồng bộ phiên đăng nhập tập trung MiniSSO...
      </div>
    );
  }

  if (!session.authenticated) {
    return (
      <div
        style={{
          minHeight: '100dvh',
          display: 'grid',
          placeItems: 'center',
          background: '#0f172a',
          padding: '16px'
        }}
      >
        <div
          style={{
            background: '#ffffff',
            borderRadius: '14px',
            padding: '28px',
            maxWidth: '420px',
            width: '100%',
            textAlign: 'center',
            display: 'flex',
            flexDirection: 'column',
            gap: '14px'
          }}
        >
          <h2 style={{ margin: 0, color: '#0f172a' }}>MiniVeloca Enterprise</h2>
          <p style={{ margin: 0, color: '#b91c1c', fontSize: '13.5px' }}>
            Đăng nhập tập trung MiniSSO chưa hoàn tất ({ssoError}). Vui lòng thử lại.
          </p>
          <button type="button" className="vc-btn vc-btn-primary" onClick={startSsoLogin}>
            Đăng nhập qua MiniSSO
          </button>
        </div>
      </div>
    );
  }

  return (
    <div className="vsky-shell">
      <VinaRowDetailHost />
      <VinaSkyTopbar
        brandName="MiniVeloca"
        brandSub="Auto Dealer"
        brandMark="MV"
        brandIcon={<CarBrandIcon />}
        showAppSwitcher={true}
        groups={TOP_NAV_GROUPS}
        activeKey={detailView?.moduleKey || activeKey}
        onNavigate={(item) => handleSelectNav(item.id)}
        onBrandClick={() => handleSelectNav('dashboard')}
        rightSlot={
          <>
            <VinaNotifBell />
            <VinaLanguageSwitcher />
            <button
              type="button"
              className="mv-user-pill"
              onClick={() => openAuthModal('login')}
              title="Xem thông tin tài khoản MiniSSO & Đồng thuận"
            >
              <UserIcon />
              <span className="mv-user-pill-text">
                {session.tenant ? `[${session.tenant}] ` : ''}
                {session.name || session.email}
              </span>
            </button>
            <button
              type="button"
              className="vc-btn mv-btn-sm mv-logout-btn"
              onClick={handleLogout}
              title="Đăng xuất"
              aria-label="Đăng xuất"
            >
              <LogOutIcon />
              <span className="mv-btn-label">Đăng xuất</span>
            </button>
          </>
        }
      />

      <main className="vsky-main">
        {hasExport ? (
          <div className="vc-export-bar mv-page-subbar" role="toolbar" aria-label="Thanh xuất dữ liệu màn hình">
            {exportConfig?.onExportExcel ? (
              <button
                type="button"
                className="vc-btn vc-btn-excel"
                disabled={Boolean(exportBusy)}
                onClick={() => handleScreenExport('xlsx')}
                title={`Xuất Excel (.xlsx) · ${exportConfig?.title || currentContext.label}`}
              >
                <span>{exportBusy === 'xlsx' ? 'Đang xuất...' : 'Xuất Excel (.xlsx)'}</span>
              </button>
            ) : null}
            {exportConfig?.onExportPdf ? (
              <button
                type="button"
                className="vc-btn vc-btn-pdf"
                disabled={Boolean(exportBusy)}
                onClick={() => handleScreenExport('pdf')}
                title={`In / Tải PDF · ${exportConfig?.title || currentContext.label}`}
              >
                <span>{exportBusy === 'pdf' ? 'Đang tạo...' : 'In / Tải PDF'}</span>
              </button>
            ) : null}
          </div>
        ) : null}
        {detailView?.kind === 'contracts' ? (
          <ContractDetailPage
            contractNo={detailView.param}
            onBack={() => handleSelectNav('contracts')}
            onNavigatePath={navigateDetailPath}
            onToast={showToast}
            onAfterMutate={loadDashboard}
          />
        ) : detailView?.kind === 'handovers' ? (
          <HandoverDetailPage
            handoverNo={detailView.param}
            onBack={() => handleSelectNav('handovers')}
            onNavigatePath={navigateDetailPath}
            onToast={showToast}
            onAfterMutate={loadDashboard}
          />
        ) : detailView?.kind === 'bulletins' ? (
          <BulletinDetailPage
            bulletinNo={detailView.param}
            onBack={() => handleSelectNav('bulletins')}
            onToast={showToast}
            onAfterMutate={loadDashboard}
          />
        ) : detailView?.kind === 'guarantees' ? (
          <GuaranteeDetailPage
            carGrtNo={detailView.param}
            onBack={() => handleSelectNav('guarantees')}
            onNavigatePath={navigateDetailPath}
            onToast={showToast}
            onAfterMutate={loadDashboard}
          />
        ) : activeKey === 'dashboard' ? (
          <DashboardView
            data={dashboardData}
            loading={dashboardLoading}
            onReload={loadDashboard}
            onNavigate={handleSelectNav}
            onRunPriceSync={handleRunPriceSync}
            runningSync={runningSync}
          />
        ) : activeKey === 'auth-consent' ? (
          <div style={{ display: 'flex', flexDirection: 'column', gap: '14px' }}>
            <div className="mv-section-header">
              <div>
                <h1 className="mv-section-title">Tài khoản MiniSSO &amp; Quản trị Đồng thuận NĐ 13/2023</h1>
                <p className="mv-section-sub">
                  Đăng nhập tập trung OAuth2/OIDC MiniSSO, Đăng ký (kèm NĐ 13/2023) và xuất bản sao dữ liệu cá nhân
                </p>
              </div>
            </div>
            <AuthConsentPanel
              session={session}
              registerScreenExport
              onStartSsoLogin={startSsoLogin}
              onLogout={handleLogout}
              onSessionChanged={loadSession}
              onToast={showToast}
            />
          </div>
        ) : (
          <EntityWorkspace
            key={activeKey}
            moduleKey={activeKey}
            refreshNonce={refreshNonce}
            onToast={showToast}
            onAfterMutate={loadDashboard}
            onNavigate={handleSelectNav}
            onOpenDetailPath={navigateDetailPath}
          />
        )}
      </main>

      {authModalOpen ? (
        <div
          className="vc-modal-backdrop"
          role="dialog"
          aria-modal="true"
          aria-label="Xác thực Tài khoản & MiniSSO"
          onMouseDown={(e) => {
            authBackdropDown.current = e.target === e.currentTarget;
          }}
          onClick={(e) => {
            if (authBackdropDown.current && e.target === e.currentTarget) {
              setAuthModalOpen(false);
            }
            authBackdropDown.current = false;
          }}
        >
          <div className="vc-modal">
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '12px' }}>
              <h3 style={{ margin: 0, fontSize: '17px', color: '#0f172a' }}>
                {session?.authenticated ? 'Thông tin Tài khoản MiniSSO' : 'Xác thực Tài khoản & MiniSSO'}
              </h3>
              <button type="button" className="vc-btn mv-btn-sm" onClick={() => setAuthModalOpen(false)}>
                Đóng
              </button>
            </div>
            <AuthConsentPanel
              session={session}
              initialTab={authModalTab}
              onStartSsoLogin={startSsoLogin}
              onLogout={handleLogout}
              onSessionChanged={loadSession}
              onToast={showToast}
              onCloseModal={() => setAuthModalOpen(false)}
            />
          </div>
        </div>
      ) : null}

      <VinaCopilotDrawer
        key={session?.email || 'guest'}
        botName="VelocaCopilot"
        ssoLoginUrl="/api/auth/sso/login"
        roleLabel={session?.roles?.length ? session.roles.join(', ') : 'Guest'}
        providerLabel="Gemini 3.5 Flash · Hybrid AI"
        suggestedPrompts={[
          'Tra cứu bản tin kỹ thuật ECU',
          'Kiểm tra hạn mức thuê bao Portal',
          'Lập biên bản bàn giao xe cho anh Hùng 0903123456',
          'Chạy job cập nhật giá hàng hóa',
          'Xuất báo cáo tổng hợp PDF'
        ]}
        onActionConfirmed={() => {
          loadDashboard();
          setRefreshNonce((n) => n + 1);
        }}
      />

      {toast ? (
        <div className={`mv-toast ${toast.isError ? 'error' : ''}`} role="status">
          {toast.message}
        </div>
      ) : null}
    </div>
  );
}

export default function App() {
  return (
    <VinaPageExportProvider>
      <AppInner />
    </VinaPageExportProvider>
  );
}
