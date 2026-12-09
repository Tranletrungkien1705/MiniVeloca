import React, { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { apiGet, apiPost } from './api.js';
import { AuthConsentPanel } from './components/AuthConsentModal.jsx';
import { DashboardView } from './components/DashboardView.jsx';
import { EntityWorkspace } from './components/EntityWorkspace.jsx';
import { SIDEBAR_GROUPS } from './config/moduleSchemas.js';
import {
  VinaCopilotDrawer,
  VinaMobileDrawer,
  VinaPageExportProvider,
  useVinaPageExportContext
} from './vinacore-ui/index.js';

const DEFAULT_SESSION = {
  authenticated: false,
  name: null,
  email: null,
  tenant: null,
  roles: [],
  ssoAuthority: 'https://minisso.onrender.com',
  ssoLoginUrl: '/api/auth/sso/login',
  ssoRegisterUrl: 'https://minisso.onrender.com/register',
  ssoPortalUrl: 'https://minisso.onrender.com/portal'
};

function AppInner() {
  const [activeKey, setActiveKey] = useState('dashboard');
  const [mobileNavOpen, setMobileNavOpen] = useState(false);
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const [navSearch, setNavSearch] = useState('');
  const [session, setSession] = useState(DEFAULT_SESSION);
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
  }, [activeKey, setExportConfig]);

  // Handle ?sso_error=... cleanly on OAuth2 callback failure
  useEffect(() => {
    const params = new URLSearchParams(window.location.search);
    const ssoErr = params.get('sso_error');
    if (ssoErr) {
      showToast(
        `Đăng nhập tập trung MiniSSO chưa hoàn tất (${ssoErr}). Vui lòng bấm Đăng nhập MiniSSO để thử lại.`,
        true
      );
      params.delete('sso_error');
      const clean = `${window.location.pathname}${params.toString() ? `?${params}` : ''}`;
      window.history.replaceState({}, '', clean);
    }
  }, [showToast]);

  const loadSession = useCallback(async () => {
    try {
      const s = await apiGet('/api/auth/session');
      setSession((prev) => ({ ...prev, ...s }));
    } catch {
      setSession(DEFAULT_SESSION);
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
    loadDashboard();
  }, [loadSession, loadDashboard]);

  const startSsoLogin = useCallback(() => {
    const returnTo = `${window.location.pathname}${window.location.search}`;
    const base = session?.ssoLoginUrl || '/api/auth/sso/login';
    window.location.assign(`${base}?returnTo=${encodeURIComponent(returnTo)}`);
  }, [session?.ssoLoginUrl]);

  const handleLogout = useCallback(async () => {
    let ssoLogoutUrl = null;
    try {
      const res = await apiPost('/api/auth/logout', {});
      ssoLogoutUrl = res?.ssoLogoutUrl || null;
    } catch {}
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

  const filteredGroups = useMemo(() => {
    const q = navSearch.trim().toLowerCase();
    if (!q) return SIDEBAR_GROUPS;
    return SIDEBAR_GROUPS.map((grp) => ({
      ...grp,
      items: grp.items.filter(
        (it) => it.label.toLowerCase().includes(q) || grp.group.toLowerCase().includes(q)
      )
    })).filter((grp) => grp.items.length > 0);
  }, [navSearch]);

  const currentContext = useMemo(() => {
    for (const g of SIDEBAR_GROUPS) {
      const found = g.items.find((i) => i.key === activeKey);
      if (found) return { group: g.group, label: found.label };
    }
    return { group: 'MiniVeloca', label: 'MiniVeloca Enterprise' };
  }, [activeKey]);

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

  const handleSelectNav = (key) => {
    setActiveKey(key);
    setMobileNavOpen(false);
  };

  const openAuthModal = (tab = 'login') => {
    setAuthModalTab(tab);
    setAuthModalOpen(true);
  };

  return (
    <div className="vc-shell">
      <VinaMobileDrawer
        open={mobileNavOpen}
        onClose={() => setMobileNavOpen(false)}
        collapsed={sidebarCollapsed}
        onToggleCollapse={() => setSidebarCollapsed((c) => !c)}
        brandTitle={
          <div className="mv-brand-block">
            <span>MiniVeloca Enterprise</span>
            <span className="mv-brand-sub">Skycic • iDealer • Portal</span>
          </div>
        }
        footerSlot={
          <div className="mv-sidebar-footer">
            <div>Nền tảng VinaCore .NET 10</div>
            <a
              href={session?.ssoPortalUrl || 'https://minisso.onrender.com/portal'}
              target="_blank"
              rel="noopener noreferrer"
              style={{ color: '#93c5fd', textDecoration: 'none', fontWeight: 600 }}
            >
              ← Cổng 39 Ứng dụng
            </a>
          </div>
        }
      >
        <div className="mv-sidebar-search">
          <input
            type="search"
            value={navSearch}
            onChange={(e) => setNavSearch(e.target.value)}
            placeholder="Lọc nhanh phân hệ..."
            aria-label="Lọc nhanh danh mục phân hệ"
          />
        </div>
        {filteredGroups.map((grp) => (
          <div key={grp.group}>
            <div className="mv-sidebar-group-title">{grp.group}</div>
            {grp.items.map((item) => (
              <button
                key={item.key}
                type="button"
                title={item.label}
                className={`vc-nav-item ${activeKey === item.key ? 'active' : ''}`}
                onClick={() => handleSelectNav(item.key)}
              >
                <span aria-hidden="true">{item.icon}</span>
                <span className="mv-nav-label">{item.label}</span>
                {item.badge ? <span className="mv-nav-badge">{item.badge}</span> : null}
              </button>
            ))}
          </div>
        ))}
      </VinaMobileDrawer>

      <div className="vc-main-wrap">
        <header className="vc-topbar">
          <div className="vc-topbar-left">
            <button
              type="button"
              className="vc-hamburger-btn"
              onClick={() => setMobileNavOpen((prev) => !prev)}
              aria-label="Mở menu"
              aria-expanded={mobileNavOpen}
            >
              ☰
            </button>
            <div className="mv-topbar-context">
              <div className="vc-topbar-title">MiniVeloca · {currentContext.label}</div>
              <div className="mv-topbar-crumb">{currentContext.group}</div>
            </div>
          </div>

          <div className="mv-topbar-right">
            <div className="vc-export-bar" role="toolbar" aria-label="Thanh xuất dữ liệu theo màn hình">
              <button
                type="button"
                className="vc-btn vc-btn-excel"
                disabled={Boolean(exportBusy) || !exportConfig?.onExportExcel}
                onClick={() => handleScreenExport('xlsx')}
                title={`Xuất Excel (.xlsx) · ${exportConfig?.title || currentContext.label}`}
              >
                <span>{exportBusy === 'xlsx' ? 'Đang xuất...' : 'Xuất Excel (.xlsx)'}</span>
              </button>
              <button
                type="button"
                className="vc-btn vc-btn-pdf"
                disabled={Boolean(exportBusy) || !exportConfig?.onExportPdf}
                onClick={() => handleScreenExport('pdf')}
                title={`In / Tải PDF · ${exportConfig?.title || currentContext.label}`}
              >
                <span>{exportBusy === 'pdf' ? 'Đang tạo...' : 'In / Tải PDF'}</span>
              </button>
            </div>

            {session?.authenticated ? (
              <>
                <button
                  type="button"
                  className="mv-user-pill"
                  onClick={() => openAuthModal('login')}
                  title="Xem thông tin tài khoản MiniSSO & Đồng thuận"
                >
                  <span>
                    👤 {session.tenant ? `[${session.tenant}] ` : ''}
                    {session.name || session.email}
                  </span>
                </button>
                <button type="button" className="vc-btn mv-btn-sm" onClick={handleLogout}>
                  Đăng xuất
                </button>
              </>
            ) : (
              <>
                <button type="button" className="vc-btn vc-btn-primary mv-btn-sm" onClick={startSsoLogin}>
                  🔐 Đăng nhập MiniSSO
                </button>
                <button
                  type="button"
                  className="vc-btn mv-btn-sm"
                  onClick={() => openAuthModal('register')}
                >
                  Đăng ký
                </button>
              </>
            )}
          </div>
        </header>

        <main className="vc-main-content">
          {activeKey === 'dashboard' ? (
            <DashboardView
              data={dashboardData}
              loading={dashboardLoading}
              onNavigate={setActiveKey}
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
              moduleKey={activeKey}
              refreshNonce={refreshNonce}
              onToast={showToast}
              onAfterMutate={loadDashboard}
              onNavigate={setActiveKey}
            />
          )}
        </main>
      </div>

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
