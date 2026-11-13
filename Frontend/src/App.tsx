import { useEffect, type ReactNode } from 'react';
import { Link, Navigate, Outlet, Route, Routes, useNavigate } from 'react-router';
import { CalendarDays, Compass, LayoutDashboard, LogOut, Shield, Ticket } from 'lucide-react';
import { Toaster, toast } from 'react-hot-toast';
import './App.css';
import LoginSignup from './features/auth/components/LoginSignup';
import EventsPage from './features/events/pages/EventsPage';
import EventDetailPage from './features/events/pages/EventDetailPage';
import DashboardPage from './features/dashboard/pages/DashboardPage';
import ManagementPage from './features/dashboard/pages/ManagementPage';
import AdminPage from './features/dashboard/pages/AdminPage';
import { getMe } from './services/userService';
import { hasPermission, permissions } from './shared/auth/permissions';
import { useUser } from './shared/store/userStore';

function getStoredPermissions() {
  try {
    const stored: unknown = JSON.parse(localStorage.getItem('permissions') ?? '[]');
    return Array.isArray(stored) ? stored.filter((value): value is string => typeof value === 'string') : [];
  } catch {
    return [];
  }
}

function RequireAuth() {
  const { loading, user } = useUser();
  if (loading) return <div className="page-loading"><span className="spinner" /> Loading your account…</div>;
  return user ? <Outlet /> : <Navigate to="/login" replace />;
}

function RequirePermission({ allowed, children }: { allowed: readonly string[]; children: ReactNode }) {
  const granted = useUser((state) => state.permissions);
  return hasPermission(granted, allowed) ? <>{children}</> : <Navigate to="/dashboard" replace />;
}

function SiteLayout() {
  const user = useUser((state) => state.user);
  const granted = useUser((state) => state.permissions);
  const setUser = useUser((state) => state.setUser);
  const navigate = useNavigate();

  const signOut = () => {
    localStorage.removeItem('token');
    localStorage.removeItem('expiresAt');
    localStorage.removeItem('permissions');
    setUser(null);
    toast.success('You have signed out.');
    navigate('/');
  };

  return (
    <div className="app-shell">
      <header className="site-header">
        <Link to="/" className="brand"><span className="brand-mark"><CalendarDays size={19} /></span>Gatherly</Link>
        <nav className="main-nav" aria-label="Main navigation">
          <Link to="/"><Compass size={17} /> Explore</Link>
          {user && <Link to="/dashboard"><LayoutDashboard size={17} /> My space</Link>}
          {user && hasPermission(granted, [...permissions.eventsView, ...permissions.eventsCreate]) && <Link to="/manage"><Ticket size={17} /> Manage events</Link>}
          {user && hasPermission(granted, [...permissions.rolesView, ...permissions.rolesCreate, ...permissions.rolesAssign, ...permissions.categoriesView, ...permissions.categoriesCreate, ...permissions.categoriesUpdate, ...permissions.categoriesDelete, ...permissions.registrationsAll]) && <Link to="/admin"><Shield size={17} /> Admin</Link>}
        </nav>
        <div className="header-account">
          {user ? (
            <>
              <span className="account-name">{user.fullName}</span>
              <button className="icon-button" onClick={signOut} aria-label="Sign out" title="Sign out"><LogOut size={18} /></button>
            </>
          ) : <Link to="/login" className="button button-dark button-small">Sign in</Link>}
        </div>
      </header>
      <main className="site-main"><Outlet /></main>
      <footer className="site-footer"><span>Gatherly</span><span>Make room for good things.</span></footer>
    </div>
  );
}

function App() {
  const setUserStore = useUser((state) => state.setUser);
  const setLoading = useUser((state) => state.setLoading);

  useEffect(() => {
    const fetchUser = async () => {
      if (!localStorage.getItem('token')) {
        setLoading(false);
        return;
      }

      try {
        const { data: user } = await getMe();
        setUserStore(user, getStoredPermissions());
      } catch (error) {
        setUserStore(null);
        const status = typeof error === 'object' && error !== null && 'response' in error
          ? (error as { response?: { status?: number } }).response?.status
          : undefined;
        if (status !== 401) toast.error('Could not verify your saved session. Please sign in again.');
      } finally {
        setLoading(false);
      }
    };

    void fetchUser();
    const handleExpired = () => {
      setUserStore(null);
      setLoading(false);
      toast.error('Your session expired. Please sign in again.');
    };
    window.addEventListener('auth:expired', handleExpired);
    return () => window.removeEventListener('auth:expired', handleExpired);
  }, [setUserStore, setLoading]);

  return (
    <>
      <Toaster position="top-right" toastOptions={{ duration: 3500 }} />
      <Routes>
        <Route path="/login" element={<LoginSignup isLoginPage />} />
        <Route path="/register" element={<LoginSignup />} />
        <Route element={<SiteLayout />}>
          <Route index element={<EventsPage />} />
          <Route path="events/:id" element={<EventDetailPage />} />
          <Route element={<RequireAuth />}>
            <Route path="dashboard" element={<DashboardPage />} />
            <Route path="manage" element={<RequirePermission allowed={[...permissions.eventsView, ...permissions.eventsCreate]}><ManagementPage /></RequirePermission>} />
            <Route path="admin" element={<RequirePermission allowed={[...permissions.rolesView, ...permissions.rolesCreate, ...permissions.rolesAssign, ...permissions.categoriesView, ...permissions.categoriesCreate, ...permissions.categoriesUpdate, ...permissions.categoriesDelete, ...permissions.registrationsAll]}><AdminPage /></RequirePermission>} />
          </Route>
          <Route path="*" element={<div className="empty-state"><h1>Page not found</h1><Link to="/" className="text-link">Browse events</Link></div>} />
        </Route>
      </Routes>
    </>
  );
}

export default App;
