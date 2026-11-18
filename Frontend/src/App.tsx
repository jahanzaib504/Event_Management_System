import { useEffect, type ReactNode } from 'react';
import { Link, Navigate, Outlet, Route, Routes, useNavigate } from 'react-router';

import { Toaster, toast } from 'react-hot-toast';
import LoginSignup from './features/auth/components/LoginSignup';
import EventsPage from './features/events/pages/EventsPage';
import EventDetailPage from './features/events/pages/EventDetailPage';
import DashboardPage from './features/dashboard/pages/DashboardPage';
import ManagementPage from './features/dashboard/pages/ManagementPage';
import AdminPage from './features/dashboard/pages/AdminPage';
import { getMe } from './services/userService';
import { hasPermission, permissions } from './shared/auth/permissions';
import { useUser } from './shared/store/userStore';
import { getApiErrorMessage } from './utils/getApiErrorMessage';
import SiteLayout from './shared/components/SideLayout';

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
  if (loading) return <div className="flex min-h-40 items-center justify-center gap-2.5 text-muted text-xs"><span className="size-[17px] animate-spin rounded-full border-2 border-[#e1dcf5] border-t-violet" /> Loading your account…</div>;
  return user ? <Outlet /> : <Navigate to="/login" replace />;
}

function RequirePermission({ allowed, children }: { allowed: readonly string[]; children: ReactNode }) {
  const granted = useUser((state) => state.permissions);
  return hasPermission(granted, allowed) ? <>{children}</> : <Navigate to="/dashboard" replace />;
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
        if (status !== 401) toast.error(getApiErrorMessage(error, 'Could not verify your saved session. Please sign in again.'));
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
          <Route path="*" element={<div className="flex min-h-[250px] flex-col items-center justify-center gap-2.5 text-center text-muted"><h1 className="m-0 text-ink">Page not found</h1><Link to="/" className="inline-flex items-center gap-1.5 text-[13px] font-bold text-violet hover:text-violet-dark">Browse events</Link></div>} />
        </Route>
      </Routes>
    </>
  );
}

export default App;
