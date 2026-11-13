import { useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { ArrowLeft, CalendarDays, Check, Clock3, MapPin, Ticket as TicketIcon, Users } from 'lucide-react';
import toast from 'react-hot-toast';
import { getEvent, getEventTickets } from '../../../services/eventService';
import { createRegistration } from '../../../services/registrationService';
import { hasPermission, permissions } from '../../../shared/auth/permissions';
import { useUser } from '../../../shared/store/userStore';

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
      const message = (error as { response?: { data?: { message?: string } } }).response?.data?.message;
      toast.error(message ?? 'We couldn’t complete the reservation.');
    } finally {
      setBooking(false);
    }
  };

  if (isPending) return <div className="page-loading"><span className="spinner" /> Loading event…</div>;
  if (isError || !event) return <div className="empty-state"><h2>We couldn’t find that event</h2><p>It may have been removed or is no longer available.</p><button className="button button-outline" onClick={() => void refetch()}>Try again</button><Link className="text-link" to="/">Back to events</Link></div>;

  return (
    <div className="detail-page">
      <Link to="/" className="back-link"><ArrowLeft size={17} /> All events</Link>
      <section className="detail-hero">
        <div className="detail-cover"><span className="event-category">{event.categoryName}</span><div className="cover-glyph">✳</div><span className="cover-word">GATHER</span></div>
        <div className="detail-heading">
          <p className="eyebrow">{event.categoryName} · HOSTED BY {event.organizerName}</p>
          <h1>{event.title}</h1>
          <div className="detail-facts">
            <span><CalendarDays size={17} />{dateTime(event.startTime)}</span>
            <span><Clock3 size={17} />Ends {new Date(event.endTime).toLocaleTimeString(undefined, { hour: 'numeric', minute: '2-digit' })}</span>
            <span><MapPin size={17} />{event.location}</span>
          </div>
        </div>
      </section>
      <div className="detail-layout">
        <section className="detail-about">
          <p className="eyebrow">ABOUT THIS EVENT</p>
          <h2>Come as you are.</h2>
          <p>{event.description || 'Bring your curiosity and enjoy a thoughtfully planned experience with a welcoming community.'}</p>
          <div className="host-note"><Users size={20} /><span><strong>Hosted by {event.organizerName}</strong><small>Bringing people together through shared experiences.</small></span></div>
        </section>
        <aside className="booking-card">
          <p className="eyebrow">SAVE YOUR SPOT</p>
          <h2>Choose your ticket</h2>
          {ticketsQuery.isError ? <div className="notice notice-error">Tickets couldn’t be loaded. <button className="text-link" onClick={() => void ticketsQuery.refetch()}>Try again</button></div> : tickets.length ? (
            <div className="ticket-options">
              {tickets.map((ticket) => (
                <button key={ticket.id} className={`ticket-option ${selectedTicket === ticket.id ? 'selected' : ''}`} onClick={() => setSelectedTicket(ticket.id)}>
                  <span className="ticket-radio">{selectedTicket === ticket.id && <Check size={13} />}</span>
                  <span className="ticket-option-copy"><strong>{ticket.name}</strong><small>{ticket.quantityAvailable} spots left</small></span>
                  <strong className="ticket-price">{ticket.price === 0 ? 'Free' : `$${ticket.price.toFixed(2)}`}</strong>
                </button>
              ))}
              <label className="quantity-label">Quantity
                <select value={quantity} onChange={(event) => setQuantity(Number(event.target.value))}>
                  {Array.from({ length: Math.min(20, tickets.find((ticket) => ticket.id === selectedTicket)?.quantityAvailable ?? 20) }, (_, index) => index + 1).map((count) => <option key={count} value={count}>{count}</option>)}
                </select>
              </label>
              <button className="button button-primary booking-submit" disabled={booking || Boolean(user && !canRegister)} onClick={() => void reserveTicket()}>
                <TicketIcon size={17} /> {booking ? 'Reserving…' : user && !canRegister ? 'Reservation unavailable' : user ? 'Reserve tickets' : 'Sign in to reserve'}
              </button>
              <p className="booking-caption">Secure your place in just a moment.</p>
            </div>
          ) : <div className="notice">Tickets are not available right now.</div>}
        </aside>
      </div>
    </div>
  );
}
