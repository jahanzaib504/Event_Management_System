import { CalendarDays, Compass, LayoutDashboard, LogOut, Shield, Ticket } from 'lucide-react';
import { useUser } from '../store/userStore';
import toast from 'react-hot-toast';
import { Link, Outlet, useNavigate } from 'react-router';
import { hasPermission, permissions } from '../auth/permissions';
import { ChatbotSection } from '@/features/intelligence/components/ChatbotSection';

const menu = [
  { path: "/", label: "Explore", icon: <CalendarDays size={19} />, required: [] },
  { path: "/dashboard", label: "My Space", icon: <LayoutDashboard size={17} />, required: [...permissions.eventsView, ...permissions.eventsCreate] },
  { path: "/manage", label: "Manage Events", icon: <Ticket size={17} />, required: [] },
  { path: "/admin", label: "Admin", icon: <Shield size={17} />, required: [] }
];

export default function SiteLayout() {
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
              <ChatbotSection key={user.id} />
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