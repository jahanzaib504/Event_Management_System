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
import { getApiErrorMessage } from '../../../utils/getApiErrorMessage';
import { darkButtonStyles, eyebrowStyles, emptyInlineStyles, panelStyles, textButtonStyles, textLinkStyles } from '../../../shared/styles';

function registrationDate(value: string) {
  return new Intl.DateTimeFormat(undefined, { month: 'short', day: 'numeric', year: 'numeric' }).format(new Date(value));
}

function RegistrationCard({ item, onCancel, disabled }: { item: Registration; onCancel: (id: number) => void; disabled: boolean }) {
  const cancelled = item.status.toLowerCase() === 'cancelled';
  return (
    <article className={`flex items-center gap-[13px] rounded-[11px] border border-[#eeece7] p-3 max-[650px]:gap-2 max-[650px]:p-[9px] ${cancelled ? 'opacity-65' : ''}`}>
      <div className="grid h-12 w-11 shrink-0 content-center justify-items-center rounded-[9px] bg-[#f2efff] text-violet"><span className="text-[9px] font-extrabold uppercase">{new Date(item.registrationDate).toLocaleDateString(undefined, { month: 'short' })}</span><strong className="text-[17px]">{new Date(item.registrationDate).getDate()}</strong></div>
      <div className="min-w-0 flex-1"><h3 className="mb-1 mt-0 overflow-hidden text-ellipsis whitespace-nowrap text-xs font-semibold">{item.eventTitle}</h3><p className="mb-[3px] mt-0 text-[10px] text-muted">{item.ticketName} · {item.quantity} {item.quantity === 1 ? 'ticket' : 'tickets'}</p><small className="mb-[3px] block text-[10px] text-muted">Booked {registrationDate(item.registrationDate)}</small></div>
      <div className="grid justify-items-end gap-1.5 max-[650px]:hidden"><strong className="text-[11px]">${item.totalPrice.toFixed(2)}</strong><span className={`inline-flex w-max items-center gap-1 rounded-full px-2 py-1 text-[9px] font-bold capitalize ${cancelled ? 'bg-[#efeeeb] text-[#807c75]' : 'bg-[#eaf5ee] text-[#32815d]'}`}>{cancelled ? <XCircle size={13} /> : <CheckCircle2 size={13} />}{item.status}</span></div>
      {!cancelled && <button className={`${textButtonStyles} text-danger max-[650px]:text-[10px]`} disabled={disabled} onClick={() => onCancel(item.id)}>Cancel</button>}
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
    onError: (error) => toast.error(getApiErrorMessage(error, 'Could not cancel this registration.')),
  });
  const profileMutation = useMutation({
    mutationFn: () => updateMyProfile({ fullName: fullName.trim(), phone: phone.trim() || null }),
    onSuccess: (updated) => {
      setUser(updated);
      toast.success('Your profile has been updated.');
    },
    onError: (error) => toast.error(getApiErrorMessage(error, 'Could not update your profile.')),
  });

  const activeCount = registrations.filter((item) => item.status.toLowerCase() !== 'cancelled').length;
  const canCancel = hasPermission(granted, permissions.registrationsDelete);

  return (
    <div className="pt-10 max-[650px]:pt-6">
      <section className="mb-[25px] flex min-h-[150px] items-center justify-between gap-[25px] rounded-[17px] bg-[linear-gradient(112deg,#282738,#45416f_63%,#715bd0)] px-[31px] py-[27px] text-white max-[650px]:mb-0 max-[650px]:flex-col max-[650px]:items-start max-[650px]:p-[22px]">
        <div><p className={`${eyebrowStyles} text-[#c9c1ef]`}>YOUR GATHERLY</p><h1 className="mb-2 mt-0 text-[clamp(27px,4vw,39px)] font-semibold tracking-[-.06em]">Good to see you, {user?.fullName.split(' ')[0]}.</h1><p className="m-0 text-xs text-[#d1cfdd]">Your next great experience is closer than you think.</p></div>
        <Link to="/" className="inline-flex min-h-[46px] shrink-0 items-center justify-center gap-[9px] rounded-[10px] bg-violet px-5 text-[13px] font-bold text-white shadow-[0_5px_15px_rgb(102_73_216_/_20%)] hover:bg-violet-dark max-[650px]:w-full">Explore events <ArrowRight size={17} /></Link>
      </section>
      <div className="mb-5 grid grid-cols-3 gap-[15px] max-[650px]:grid-cols-1 max-[650px]:gap-2">
        <article className="flex items-center gap-[13px] rounded-[13px] border border-line bg-white p-[17px] max-[650px]:p-3"><span className="grid size-[39px] place-items-center rounded-[11px] bg-[#f0ecff] text-violet"><CalendarDays size={19} /></span><div className="grid gap-[3px]"><strong className="text-base">{activeCount}</strong><small className="text-[10px] text-muted">Upcoming bookings</small></div></article>
        <article className="flex items-center gap-[13px] rounded-[13px] border border-line bg-white p-[17px] max-[650px]:p-3"><span className="grid size-[39px] place-items-center rounded-[11px] bg-[#e8f4ec] text-[#398460]"><CheckCircle2 size={19} /></span><div className="grid gap-[3px]"><strong className="text-base">{registrations.length}</strong><small className="text-[10px] text-muted">All registrations</small></div></article>
        <article className="flex items-center gap-[13px] rounded-[13px] border border-line bg-white p-[17px] max-[650px]:p-3"><span className="grid size-[39px] place-items-center rounded-[11px] bg-[#fff3df] text-[#bc8540]"><Clock3 size={19} /></span><div className="grid gap-[3px]"><strong className="text-base">{user?.createdAt ? registrationDate(user.createdAt) : '—'}</strong><small className="text-[10px] text-muted">Member since</small></div></article>
      </div>

      <div className="grid grid-cols-[1.2fr_.8fr] items-start gap-[18px] max-[900px]:grid-cols-1">
        <section className={panelStyles}>
          <div className="mb-[18px] flex items-center justify-between gap-[14px]"><div><p className={`${eyebrowStyles} mb-[5px]`}>YOUR PLANS</p><h2 className="m-0 text-[19px] font-semibold">Registrations</h2></div><Link to="/" className={`${textLinkStyles} text-[11px]`}>Find events <ArrowRight size={15} /></Link></div>
          {!hasPermission(granted, permissions.registrationsView) ? <div className="rounded-[9px] bg-[#f5f3ed] p-[13px] text-[11px] text-[#726c60]">Your account doesn’t have permission to view registrations.</div>
            : isPending ? <div className="flex min-h-40 items-center justify-center gap-2.5 text-xs text-muted"><span className="size-[17px] animate-spin rounded-full border-2 border-[#e1dcf5] border-t-violet" /> Loading bookings…</div>
              : isError ? <div className="rounded-[9px] bg-[#fff0ee] p-[13px] text-[11px] text-[#9b4545]">Bookings couldn’t be loaded. Please try again later.</div>
                : registrations.length ? <div className="grid gap-2">{registrations.map((item) => <RegistrationCard key={item.id} item={item} disabled={!canCancel || cancelMutation.isPending} onCancel={(id) => {
                  if (canCancel && window.confirm('Cancel this registration?')) cancelMutation.mutate(id);
                }} />)}</div>
                  : <div className={`${emptyInlineStyles} min-h-[175px]`}><CalendarDays size={25} className="text-[#9c88e7]" /><strong className="text-[13px] text-[#45413c]">Nothing on the calendar yet</strong><span className="max-w-[300px] text-[11px] leading-[1.5] text-muted">Find something you love and reserve your spot.</span><Link to="/" className={`${textLinkStyles} text-[11px]`}>Explore events</Link></div>}
        </section>

        <section className={panelStyles}>
          <div className="mb-[18px] flex items-center justify-between gap-[14px]"><div><p className={`${eyebrowStyles} mb-[5px]`}>ACCOUNT</p><h2 className="m-0 text-[19px] font-semibold">Your profile</h2></div><span className="grid size-[37px] place-items-center rounded-full bg-[#f0ecff] text-violet"><UserRound size={20} /></span></div>
          <form className="grid gap-[13px]" onSubmit={(event) => { event.preventDefault(); profileMutation.mutate(); }}>
            <label className="grid gap-1.5 text-[10px] font-bold text-[#625f59]">Full name<input className="w-full rounded-lg border border-[#e5e3dd] bg-white px-3 py-[11px] text-xs text-ink focus:border-violet focus:outline-none focus:ring-2 focus:ring-violet/20" required maxLength={100} value={fullName} onChange={(event) => setFullName(event.target.value)} /></label>
            <label className="grid gap-1.5 text-[10px] font-bold text-[#625f59]">Email address<input className="w-full rounded-lg border border-[#e5e3dd] bg-[#f8f7f4] px-3 py-[11px] text-xs text-[#929089]" value={user?.email ?? ''} readOnly /></label>
            <label className="grid gap-1.5 text-[10px] font-bold text-[#625f59]">Phone number<input className="w-full rounded-lg border border-[#e5e3dd] bg-white px-3 py-[11px] text-xs text-ink placeholder:text-[#99958d] focus:border-violet focus:outline-none focus:ring-2 focus:ring-violet/20" maxLength={20} value={phone} placeholder="Add a contact number" onChange={(event) => setPhone(event.target.value)} /></label>
            <button type="submit" className={darkButtonStyles} disabled={profileMutation.isPending}>{profileMutation.isPending ? 'Saving…' : 'Save changes'}</button>
          </form>
        </section>
      </div>
    </div>
  );
}
