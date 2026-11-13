import { useState } from 'react';
import { Link } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowRight, CalendarDays, CheckCircle2, Clock3, UserRound, XCircle } from 'lucide-react';
import toast from 'react-hot-toast';
import { cancelRegistration, getMyRegistrations } from '../../../services/registrationService';
import { updateMyProfile } from '../../../services/userService';
import { hasPermission, permissions } from '../../../shared/auth/permissions';
import type { Registration } from '../../../shared/types/EventTypes';
import { useUser } from '../../../shared/store/userStore';

function registrationDate(value: string) {
  return new Intl.DateTimeFormat(undefined, { month: 'short', day: 'numeric', year: 'numeric' }).format(new Date(value));
}

function RegistrationCard({ item, onCancel, disabled }: { item: Registration; onCancel: (id: number) => void; disabled: boolean }) {
  const cancelled = item.status.toLowerCase() === 'cancelled';
  return (
    <article className={`registration-card ${cancelled ? 'registration-cancelled' : ''}`}>
      <div className="registration-date"><span>{new Date(item.registrationDate).toLocaleDateString(undefined, { month: 'short' })}</span><strong>{new Date(item.registrationDate).getDate()}</strong></div>
      <div className="registration-info"><h3>{item.eventTitle}</h3><p>{item.ticketName} · {item.quantity} {item.quantity === 1 ? 'ticket' : 'tickets'}</p><small>Booked {registrationDate(item.registrationDate)}</small></div>
      <div className="registration-price"><strong>${item.totalPrice.toFixed(2)}</strong><span className={cancelled ? 'status-pill status-muted' : 'status-pill status-success'}>{cancelled ? <XCircle size={13} /> : <CheckCircle2 size={13} />}{item.status}</span></div>
      {!cancelled && <button className="text-button danger-text" disabled={disabled} onClick={() => onCancel(item.id)}>Cancel</button>}
    </article>
  );
}

export default function DashboardPage() {
  const user = useUser((state) => state.user);
  const setUser = useUser((state) => state.setUser);
  const granted = useUser((state) => state.permissions);
  const [fullName, setFullName] = useState(user?.fullName ?? '');
  const [phone, setPhone] = useState(user?.phone ?? '');
  const queryClient = useQueryClient();
  const { data: registrations = [], isPending, isError } = useQuery({
    queryKey: ['my-registrations'],
    queryFn: getMyRegistrations,
    enabled: hasPermission(granted, permissions.registrationsView),
  });
  const cancelMutation = useMutation({
    mutationFn: cancelRegistration,
    onSuccess: () => {
      toast.success('Registration cancelled.');
      void queryClient.invalidateQueries({ queryKey: ['my-registrations'] });
    },
    onError: () => toast.error('Could not cancel this registration.'),
  });
  const profileMutation = useMutation({
    mutationFn: () => updateMyProfile({ fullName: fullName.trim(), phone: phone.trim() || null }),
    onSuccess: (updated) => {
      setUser(updated);
      toast.success('Your profile has been updated.');
    },
    onError: () => toast.error('Could not update your profile.'),
  });

  const activeCount = registrations.filter((item) => item.status.toLowerCase() !== 'cancelled').length;
  const canCancel = hasPermission(granted, permissions.registrationsDelete);

  return (
    <div className="workspace-page">
      <section className="workspace-welcome">
        <div><p className="eyebrow">YOUR GATHERLY</p><h1>Good to see you, {user?.fullName.split(' ')[0]}.</h1><p>Your next great experience is closer than you think.</p></div>
        <Link to="/" className="button button-primary">Explore events <ArrowRight size={17} /></Link>
      </section>
      <div className="stat-grid">
        <article className="stat-card"><span className="stat-icon stat-violet"><CalendarDays size={19} /></span><div><strong>{activeCount}</strong><small>Upcoming bookings</small></div></article>
        <article className="stat-card"><span className="stat-icon stat-green"><CheckCircle2 size={19} /></span><div><strong>{registrations.length}</strong><small>All registrations</small></div></article>
        <article className="stat-card"><span className="stat-icon stat-amber"><Clock3 size={19} /></span><div><strong>{user?.createdAt ? registrationDate(user.createdAt) : '—'}</strong><small>Member since</small></div></article>
      </div>

      <div className="dashboard-columns">
        <section className="panel registrations-panel">
          <div className="panel-heading"><div><p className="eyebrow">YOUR PLANS</p><h2>Registrations</h2></div><Link to="/" className="text-link">Find events <ArrowRight size={15} /></Link></div>
          {!hasPermission(granted, permissions.registrationsView) ? <div className="notice">Your account doesn’t have permission to view registrations.</div>
            : isPending ? <div className="page-loading"><span className="spinner" /> Loading bookings…</div>
              : isError ? <div className="notice notice-error">Bookings couldn’t be loaded. Please try again later.</div>
                : registrations.length ? <div className="registration-list">{registrations.map((item) => <RegistrationCard key={item.id} item={item} disabled={!canCancel || cancelMutation.isPending} onCancel={(id) => {
                  if (canCancel && window.confirm('Cancel this registration?')) cancelMutation.mutate(id);
                }} />)}</div>
                  : <div className="empty-inline"><CalendarDays size={25} /><strong>Nothing on the calendar yet</strong><span>Find something you love and reserve your spot.</span><Link to="/" className="text-link">Explore events</Link></div>}
        </section>

        <section className="panel profile-panel">
          <div className="panel-heading"><div><p className="eyebrow">ACCOUNT</p><h2>Your profile</h2></div><span className="profile-avatar"><UserRound size={20} /></span></div>
          <form className="profile-form" onSubmit={(event) => { event.preventDefault(); profileMutation.mutate(); }}>
            <label>Full name<input required maxLength={100} value={fullName} onChange={(event) => setFullName(event.target.value)} /></label>
            <label>Email address<input value={user?.email ?? ''} readOnly /></label>
            <label>Phone number<input maxLength={20} value={phone} placeholder="Add a contact number" onChange={(event) => setPhone(event.target.value)} /></label>
            <button type="submit" className="button button-dark" disabled={profileMutation.isPending}>{profileMutation.isPending ? 'Saving…' : 'Save changes'}</button>
          </form>
        </section>
      </div>
    </div>
  );
}
