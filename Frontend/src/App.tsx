import { useEffect, type ReactNode } from 'react';
import { Link, Navigate, Outlet, Route, Routes, useNavigate } from 'react-router';
import { CalendarDays, Compass, LayoutDashboard, LogOut, Shield, Ticket } from 'lucide-react';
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
    <div className="flex min-h-screen flex-col">
      <header className="sticky top-0 z-20 flex h-[76px] items-center justify-between gap-[30px] border-b border-line bg-white/90 px-[max(5vw,calc((100vw-1200px)/2))] backdrop-blur-[18px] max-[900px]:gap-4 max-[900px]:px-[5vw] max-[650px]:h-16">
        <Link to="/" className="inline-flex items-center gap-2.5 text-[19px] font-extrabold tracking-[-.05em] text-ink max-[650px]:text-base"><span className="grid size-[35px] place-items-center rounded-[11px] bg-[#efeaff] text-violet"><CalendarDays size={19} /></span>Gatherly</Link>
        <nav className="mx-auto flex items-center gap-7 max-[900px]:gap-[15px] max-[650px]:gap-2.5" aria-label="Main navigation">
          <Link className="inline-flex items-center gap-2 text-[13px] font-semibold text-[#6d6a64] transition-colors hover:text-violet max-[900px]:text-[11px] max-[650px]:gap-[5px] max-[650px]:text-[0px] [&>svg]:max-[650px]:size-[19px]" to="/"><Compass size={17} /> Explore</Link>
          {user && <Link className="inline-flex items-center gap-2 text-[13px] font-semibold text-[#6d6a64] transition-colors hover:text-violet max-[900px]:text-[11px] max-[650px]:gap-[5px] max-[650px]:text-[0px] [&>svg]:max-[650px]:size-[19px]" to="/dashboard"><LayoutDashboard size={17} /> My space</Link>}
          {user && hasPermission(granted, [...permissions.eventsView, ...permissions.eventsCreate]) && <Link className="inline-flex items-center gap-2 text-[13px] font-semibold text-[#6d6a64] transition-colors hover:text-violet max-[900px]:text-[11px] max-[650px]:gap-[5px] max-[650px]:text-[0px] [&>svg]:max-[650px]:size-[19px]" to="/manage"><Ticket size={17} /> Manage events</Link>}
          {user && hasPermission(granted, [...permissions.rolesView, ...permissions.rolesCreate, ...permissions.rolesAssign, ...permissions.categoriesView, ...permissions.categoriesCreate, ...permissions.categoriesUpdate, ...permissions.categoriesDelete, ...permissions.registrationsAll]) && <Link className="inline-flex items-center gap-2 text-[13px] font-semibold text-[#6d6a64] transition-colors hover:text-violet max-[900px]:text-[11px] max-[650px]:gap-[5px] max-[650px]:text-[0px] [&>svg]:max-[650px]:size-[19px]" to="/admin"><Shield size={17} /> Admin</Link>}
        </nav>
        <div className="flex items-center gap-[14px]">
          {user ? (
            <>
              <span className="text-[13px] font-semibold text-[#57544f] max-[650px]:hidden">{user.fullName}</span>
              <button className="inline-grid place-items-center rounded-[9px] bg-transparent p-2 text-[#77736c] hover:bg-[#f0eeea] hover:text-ink" onClick={signOut} aria-label="Sign out" title="Sign out"><LogOut size={18} /></button>
            </>
          ) : <Link to="/login" className="inline-flex min-h-9 items-center justify-center gap-2 rounded-lg bg-ink px-[14px] text-xs font-bold text-white transition-colors hover:bg-[#393735]">Sign in</Link>}
        </div>
      </header>
      <main className="mx-auto w-[min(1200px,90vw)] flex-1"><Outlet /></main>
      <footer className="mx-auto mt-20 flex w-[min(1200px,90vw)] justify-between border-t border-line py-6 text-xs text-muted max-[650px]:mt-[50px]"><span className="font-bold text-[#55524c]">Gatherly</span><span>Make room for good things.</span></footer>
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
