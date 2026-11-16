import { useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { ArrowLeft, CalendarDays, Check, Clock3, MapPin, Ticket as TicketIcon, Users } from 'lucide-react';
import toast from 'react-hot-toast';
import { getEvent, getEventTickets } from '../../../services/eventService';
import { createRegistration } from '../../../services/registrationService';
import { hasPermission, permissions } from '../../../shared/auth/permissions';
import { useUser } from '../../../shared/store/userStore';
import { getApiErrorMessage } from '../../../utils/getApiErrorMessage';
import { errorNoticeStyles, eyebrowStyles, outlineButtonStyles, panelStyles, primaryButtonStyles, textLinkStyles } from '../../../shared/styles';

const dateTime = (value: string) => new Intl.DateTimeFormat(undefined, {
  weekday: 'long', month: 'long', day: 'numeric', year: 'numeric', hour: 'numeric', minute: '2-digit',
}).format(new Date(value));

export default function EventDetailPage() {
  const { id } = useParams();
  const eventId = Number(id);
  const navigate = useNavigate();
  const user = useUser((state) => state.user);
  const granted = useUser((state) => state.permissions);
  const canRegister = hasPermission(granted, permissions.registrationsCreate);
  const [selectedTicket, setSelectedTicket] = useState<number | null>(null);
  const [quantity, setQuantity] = useState(1);
  const [booking, setBooking] = useState(false);
  const { data: event, isPending, isError, refetch } = useQuery({
    queryKey: ['event', eventId],
    queryFn: () => getEvent(eventId),
    enabled: Number.isInteger(eventId) && eventId > 0,
  });
  const ticketsQuery = useQuery({
    queryKey: ['event-tickets', eventId],
    queryFn: () => getEventTickets(eventId),
    enabled: Number.isInteger(eventId) && eventId > 0,
  });
  const tickets = ticketsQuery.data ?? [];

  const reserveTicket = async () => {
    if (!selectedTicket) return toast.error('Choose a ticket type first.');
    if (!user) return navigate('/login');
    if (!canRegister) return toast.error('Your account does not have permission to reserve tickets.');
    setBooking(true);
    try {
      await createRegistration(selectedTicket, quantity);
      toast.success('Your place is reserved. See you there!');
      navigate('/dashboard');
    } catch (error) {
      toast.error(getApiErrorMessage(error, 'We couldn’t complete the reservation.'));
    } finally {
      setBooking(false);
    }
  };

  if (isPending) return <div className="flex min-h-40 items-center justify-center gap-2.5 text-xs text-muted"><span className="size-[17px] animate-spin rounded-full border-2 border-[#e1dcf5] border-t-violet" /> Loading event…</div>;
  if (isError || !event) return <div className="flex min-h-[250px] flex-col items-center justify-center gap-2.5 text-center text-muted"><h2 className="m-0 text-ink">We couldn’t find that event</h2><p className="mb-[5px] text-xs">It may have been removed or is no longer available.</p><button className={`${outlineButtonStyles} min-h-9 rounded-lg px-[14px] text-xs`} onClick={() => void refetch()}>Try again</button><Link className={textLinkStyles} to="/">Back to events</Link></div>;

  return (
    <div className="pt-8">
      <Link to="/" className="inline-flex items-center gap-[7px] text-xs font-semibold text-[#77736d] hover:text-violet"><ArrowLeft size={17} /> All events</Link>
      <section className="my-[25px] mb-[45px] grid grid-cols-[.75fr_1.25fr] items-center gap-[45px] max-[650px]:mb-[30px] max-[650px]:grid-cols-1 max-[650px]:gap-[23px]">
        <div className="relative grid min-h-[300px] place-items-center overflow-hidden rounded-[18px] bg-[linear-gradient(145deg,#f1ca97,#d98279_48%,#655287)] text-white max-[650px]:min-h-[230px]"><span className="absolute left-[14px] top-[13px] z-[2] rounded-full bg-white/90 px-2.5 py-1.5 text-[10px] font-bold text-[#38322f]">{event.categoryName}</span><div className="text-[120px] opacity-30">✳</div><span className="absolute bottom-5 right-5 text-2xl font-extrabold tracking-[.18em]">GATHER</span></div>
        <div>
          <p className={eyebrowStyles}>{event.categoryName} · HOSTED BY {event.organizerName}</p>
          <h1 className="mb-6 mt-0 max-w-[700px] text-[clamp(38px,5vw,61px)] font-bold leading-[1.04] tracking-[-.07em] max-[650px]:text-[42px]">{event.title}</h1>
          <div className="grid gap-[13px] text-[13px] text-[#6f6b65]">
            <span className="flex items-center gap-2.5"><CalendarDays size={17} className="text-violet" />{dateTime(event.startTime)}</span>
            <span className="flex items-center gap-2.5"><Clock3 size={17} className="text-violet" />Ends {new Date(event.endTime).toLocaleTimeString(undefined, { hour: 'numeric', minute: '2-digit' })}</span>
            <span className="flex items-center gap-2.5"><MapPin size={17} className="text-violet" />{event.location}</span>
          </div>
        </div>
      </section>
      <div className="grid grid-cols-[minmax(0,1fr)_390px] items-start gap-14 border-t border-line pt-[34px] max-[900px]:grid-cols-[minmax(0,1fr)_340px] max-[900px]:gap-[25px] max-[650px]:grid-cols-1 max-[650px]:gap-[26px]">
        <section>
          <p className={eyebrowStyles}>ABOUT THIS EVENT</p>
          <h2 className="mb-3 mt-0 text-2xl font-semibold tracking-[-.05em]">Come as you are.</h2>
          <p className="max-w-[650px] whitespace-pre-line text-sm leading-[1.8] text-[#716e68]">{event.description || 'Bring your curiosity and enjoy a thoughtfully planned experience with a welcoming community.'}</p>
          <div className="mt-[30px] flex max-w-[430px] items-center gap-3 rounded-xl border border-line bg-white p-[15px] text-violet"><Users size={20} /><span className="grid gap-1 text-ink"><strong className="text-xs">Hosted by {event.organizerName}</strong><small className="text-[11px] text-muted">Bringing people together through shared experiences.</small></span></div>
        </section>
        <aside className={`${panelStyles} rounded-[15px] border-[#e7e4dc] shadow-[0_12px_35px_rgb(34_31_25_/_5%)]`}>
          <p className={eyebrowStyles}>SAVE YOUR SPOT</p>
          <h2 className="mb-[17px] mt-0 text-xl font-semibold tracking-[-.05em]">Choose your ticket</h2>
          {ticketsQuery.isError ? <div className={`${errorNoticeStyles} text-xs`}>Tickets couldn’t be loaded. <button className={textLinkStyles} onClick={() => void ticketsQuery.refetch()}>Try again</button></div> : tickets.length ? (
            <div className="grid gap-2.5">
              {tickets.map((ticket) => (
                <button key={ticket.id} className={`flex w-full items-center gap-2.5 rounded-[11px] border p-3 text-left ${selectedTicket === ticket.id ? 'border-violet bg-[#faf8ff]' : 'border-[#e6e3dd] bg-white'}`} onClick={() => setSelectedTicket(ticket.id)}>
                  <span className={`grid size-[18px] shrink-0 place-items-center rounded-full border text-white ${selectedTicket === ticket.id ? 'border-violet bg-violet' : 'border-[#d7d4ce]'}`}>{selectedTicket === ticket.id && <Check size={13} />}</span>
                  <span className="grid min-w-0 flex-1 gap-[3px]"><strong className="text-xs">{ticket.name}</strong><small className="text-[10px] text-muted">{ticket.quantityAvailable} spots left</small></span>
                  <strong className="text-xs">{ticket.price === 0 ? 'Free' : `$${ticket.price.toFixed(2)}`}</strong>
                </button>
              ))}
              <label className="my-[5px] flex items-center justify-between text-xs text-[#625f59]">Quantity
                <select className="w-[77px] rounded-lg border border-[#e3e1da] bg-white p-2" value={quantity} onChange={(event) => setQuantity(Number(event.target.value))}>
                  {Array.from({ length: Math.min(20, tickets.find((ticket) => ticket.id === selectedTicket)?.quantityAvailable ?? 20) }, (_, index) => index + 1).map((count) => <option key={count} value={count}>{count}</option>)}
                </select>
              </label>
              <button className={`${primaryButtonStyles} w-full`} disabled={booking || Boolean(user && !canRegister)} onClick={() => void reserveTicket()}>
                <TicketIcon size={17} /> {booking ? 'Reserving…' : user && !canRegister ? 'Reservation unavailable' : user ? 'Reserve tickets' : 'Sign in to reserve'}
              </button>
              <p className="m-0 text-center text-[10px] text-muted">Secure your place in just a moment.</p>
            </div>
          ) : <div className="rounded-[9px] bg-[#f5f3ed] p-[13px] text-[11px] text-[#726c60]">Tickets are not available right now.</div>}
        </aside>
      </div>
    </div>
  );
}
