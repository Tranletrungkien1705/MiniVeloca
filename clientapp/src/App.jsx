import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { apiGet, apiPost } from './api.js';
import { AuthConsentPanel } from './components/AuthConsentModal.jsx';
import { DashboardView } from './components/DashboardView.jsx';
import { EntityWorkspace } from './components/EntityWorkspace.jsx';
import { MODULE_SCHEMAS, PILLAR_SHORTCUTS, SIDEBAR_GROUPS } from './config/moduleSchemas.js';
import { VinaCopilotDrawer, VinaExportBar, VinaMobileDrawer } from './vinacore-ui/index.js';

export default function App() {
  const [activeKey, setActiveKey] = useState('dashboard');
  const [mobileNavOpen, setMobileNavOpen] = useState(false);
  const [navSearch, setNavSearch] = useState('');
  const [session, setSession] = useState({ authenticated: false, roles: [] });
  const [authModalOpen, setAuthModalOpen] = useState(false);
  const [dashboardData, setDashboardData] = useState(null);
  const [dashboardLoading, setDashboardLoading] = useState(true);
  const [runningSync, setRunningSync] = useState(false);
  const [refreshNonce, setRefreshNonce] = useState(0);
  const [toast, setToast] = useState(null);

  const showToast = useCallback((message, isError = false) => {
    setToast({ message, isError, id: Date.now() });
  }, []);

  useEffect(() => {
    if (!toast) return undefined;
    const t = setTimeout(() => setToast(null), 3500);
    return () => clearTimeout(t);
  }, [toast]);

  const loadSession = useCallback(async () => {
    try {
      const s = await apiGet('/api/auth/session');
      setSession(s);
    } catch {
      setSession({ authenticated: false, roles: [] });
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

  const currentExportModule = useMemo(() => {
    if (activeKey === 'dashboard' || activeKey === 'auth-consent') return 'dashboard';
    return MODULE_SCHEMAS[activeKey]?.exportModule || activeKey;
  }, [activeKey]);

  const currentPageTitle = useMemo(() => {
    for (const g of SIDEBAR_GROUPS) {
      const found = g.items.find((i) => i.key === activeKey);
      if (found) return found.label;
    }
    return 'MiniVeloca Enterprise';
  }, [activeKey]);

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

  return (
    <div className="vc-shell">
      <VinaMobileDrawer
        open={mobileNavOpen}
        onClose={() => setMobileNavOpen(false)}
        brandTitle={
          <div className="mv-brand-block">
            <span>MiniVeloca Enterprise</span>
            <span className="mv-brand-sub">Skycic • iDealer • Portal</span>
          </div>
        }
        footerSlot={
          <div style={{ fontSize: '11.5px', color: '#94a3b8', borderTop: '1px solid rgba(255,255,255,0.1)', paddingTop: '10px' }}>
            <div>Nền tảng VinaCore .NET 10</div>
            <div>Tuân thủ NĐ 13/2023/NĐ-CP</div>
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
                className={`vc-nav-item ${activeKey === item.key ? 'active' : ''}`}
                onClick={() => handleSelectNav(item.key)}
              >
                <span>{item.icon}</span>
                <span>{item.label}</span>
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
            <div className="vc-topbar-title">MiniVeloca · {currentPageTitle}</div>
          </div>

          <div className="mv-topbar-right">
            <VinaExportBar
              excelUrl={`/api/export/excel?module=${currentExportModule}`}
              pdfUrl={`/api/export/pdf?module=${currentExportModule}`}
              extraActions={
                <button
                  type="button"
                  className="mv-user-pill"
                  onClick={() => setAuthModalOpen(true)}
                >
                  <span>{session?.authenticated ? `👤 ${session.name}` : '🔐 Đăng nhập / NĐ 13'}</span>
                </button>
              }
            />
          </div>
        </header>

        <div className="mv-subbar">
          <div className="vc-nav-strip" role="navigation" aria-label="Lối tắt phân hệ">
            {PILLAR_SHORTCUTS.map((p) => (
              <button
                key={p.key}
                type="button"
                className={`mv-pillar-pill ${activeKey === p.key ? 'active' : ''}`}
                onClick={() => setActiveKey(p.key)}
              >
                {p.label}
              </button>
            ))}
          </div>
        </div>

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
                  <h1 className="mv-section-title">Tài khoản SSO &amp; Quản trị Đồng thuận NĐ 13/2023/NĐ-CP</h1>
                  <p className="mv-section-sub">
                    Đăng nhập OIDC/Local, Đăng ký bắt buộc đồng thuận Mức 1 và xuất bản sao dữ liệu cá nhân
                  </p>
                </div>
              </div>
              <AuthConsentPanel
                session={session}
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
          aria-label="Xác thực & Đồng thuận NĐ 13/2023"
          onClick={() => setAuthModalOpen(false)}
        >
          <div className="vc-modal" onClick={(e) => e.stopPropagation()}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '12px' }}>
              <h3 style={{ margin: 0, fontSize: '17px', color: '#0f172a' }}>
                Xác thực MiniSSO &amp; Đồng thuận NĐ 13/2023
              </h3>
              <button type="button" className="vc-btn mv-btn-sm" onClick={() => setAuthModalOpen(false)}>
                Đóng
              </button>
            </div>
            <AuthConsentPanel
              session={session}
              onSessionChanged={loadSession}
              onToast={showToast}
              onCloseModal={() => setAuthModalOpen(false)}
            />
          </div>
        </div>
      ) : null}

      <VinaCopilotDrawer
        botName="VelocaCopilot"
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
