import { useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { CalendarPlus, Edit3, Plus, Trash2, X } from 'lucide-react';
import toast from 'react-hot-toast';
import { deleteEvent, deleteTicket, getCategories, getManagedEvents, saveEvent, saveTicket, updateEventStatus } from '../../../services/eventService';
import { hasPermission, permissions } from '../../../shared/auth/permissions';
import type { Category, EventItem, EventRequest, Ticket, TicketRequest } from '../../../shared/types/EventTypes';
import { useUser } from '../../../shared/store/userStore';

const localInputTime = (value: string) => {
  const date = new Date(value);
  date.setMinutes(date.getMinutes() - date.getTimezoneOffset());
  return date.toISOString().slice(0, 16);
};

const emptyEvent: EventRequest = {
  title: '', description: '', location: '', categoryId: 0,
  startTime: '', endTime: '',
};

function EventForm({ event, categories, onClose, onSaved }: { event?: EventItem; categories: Category[]; onClose: () => void; onSaved: () => void }) {
  const [values, setValues] = useState({
    ...emptyEvent,
    title: event?.title ?? '',
    description: event?.description ?? '',
    location: event?.location ?? '',
    categoryId: event?.categoryId ?? categories[0]?.id ?? 0,
    startTime: event ? localInputTime(event.startTime) : '',
    endTime: event ? localInputTime(event.endTime) : '',
  });
  const mutation = useMutation({
    mutationFn: () => saveEvent({
      ...values,
      description: values.description || null,
      startTime: new Date(values.startTime).toISOString(),
      endTime: new Date(values.endTime).toISOString(),
    }, event?.id),
    onSuccess: () => { toast.success(event ? 'Event updated.' : 'Event created as a draft.'); onSaved(); },
    onError: () => toast.error('Could not save this event. Check the details and try again.'),
  });

  const update = (field: keyof typeof values, value: string | number) => setValues((current) => ({ ...current, [field]: value }));
  const submit = (formEvent: FormEvent) => {
    formEvent.preventDefault();
    if (new Date(values.endTime) <= new Date(values.startTime)) return toast.error('The end time must be after the start time.');
    mutation.mutate();
  };

  return (
    <div className="modal-backdrop" role="presentation" onMouseDown={(event) => { if (event.target === event.currentTarget) onClose(); }}>
      <section className="modal-card" role="dialog" aria-modal="true" aria-labelledby="event-form-title">
        <div className="modal-heading"><div><p className="eyebrow">EVENT DETAILS</p><h2 id="event-form-title">{event ? 'Edit event' : 'Create an event'}</h2></div><button className="icon-button" onClick={onClose} aria-label="Close"><X /></button></div>
        <form className="form-grid" onSubmit={submit}>
          <label className="span-two">Event name<input required maxLength={200} value={values.title} onChange={(e) => update('title', e.target.value)} placeholder="Give your event a name" /></label>
          <label className="span-two">Description<textarea rows={4} value={values.description} onChange={(e) => update('description', e.target.value)} placeholder="What should guests know?" /></label>
          <label>Category<select required value={values.categoryId || ''} onChange={(e) => update('categoryId', Number(e.target.value))}><option value="" disabled>Choose a category</option>{categories.map((category) => <option value={category.id} key={category.id}>{category.name}</option>)}</select>{!categories.length && <small className="field-note">A category is required. Ask an administrator to add one.</small>}</label>
          <label>Location<input required maxLength={255} value={values.location} onChange={(e) => update('location', e.target.value)} placeholder="Venue or address" /></label>
          <label>Starts<input required type="datetime-local" value={values.startTime} onChange={(e) => update('startTime', e.target.value)} /></label>
          <label>Ends<input required type="datetime-local" value={values.endTime} onChange={(e) => update('endTime', e.target.value)} /></label>
          <div className="span-two modal-actions"><button type="button" className="button button-outline" onClick={onClose}>Cancel</button><button type="submit" className="button button-primary" disabled={mutation.isPending || !categories.length}>{mutation.isPending ? 'Saving…' : event ? 'Save changes' : 'Create draft'}</button></div>
        </form>
      </section>
    </div>
  );
}

function TicketForm({ eventId, ticket, onClose, onSaved }: { eventId: number; ticket?: Ticket; onClose: () => void; onSaved: () => void }) {
  const [values, setValues] = useState<TicketRequest>({
    name: ticket?.name ?? '', price: ticket?.price ?? 0, quantityAvailable: ticket?.quantityAvailable ?? 1,
    salesStartTime: ticket?.salesStartTime ? localInputTime(ticket.salesStartTime) : '',
    salesEndTime: ticket?.salesEndTime ? localInputTime(ticket.salesEndTime) : '',
  });
  const mutation = useMutation({
    mutationFn: () => saveTicket(eventId, {
      ...values,
      salesStartTime: values.salesStartTime ? new Date(values.salesStartTime).toISOString() : null,
      salesEndTime: values.salesEndTime ? new Date(values.salesEndTime).toISOString() : null,
    }, ticket?.id),
    onSuccess: () => { toast.success(ticket ? 'Ticket updated.' : 'Ticket added.'); onSaved(); },
    onError: () => toast.error('Could not save this ticket.'),
  });
  return (
    <form className="ticket-edit-form" onSubmit={(event) => { event.preventDefault(); mutation.mutate(); }}>
      <input required maxLength={100} aria-label="Ticket name" placeholder="Ticket name" value={values.name} onChange={(e) => setValues({ ...values, name: e.target.value })} />
      <input required type="number" min="0" step="0.01" aria-label="Ticket price" placeholder="Price" value={values.price} onChange={(e) => setValues({ ...values, price: Number(e.target.value) })} />
      <input required type="number" min="0" aria-label="Available quantity" placeholder="Quantity" value={values.quantityAvailable} onChange={(e) => setValues({ ...values, quantityAvailable: Number(e.target.value) })} />
      <input type="datetime-local" aria-label="Sales start time" title="Sales start (optional)" value={values.salesStartTime ?? ''} onChange={(e) => setValues({ ...values, salesStartTime: e.target.value })} />
      <input type="datetime-local" aria-label="Sales end time" title="Sales end (optional)" value={values.salesEndTime ?? ''} onChange={(e) => setValues({ ...values, salesEndTime: e.target.value })} />
      <button className="button button-primary button-small" disabled={mutation.isPending}>{mutation.isPending ? 'Saving…' : 'Save ticket'}</button>
      <button type="button" className="text-button" onClick={onClose}>Cancel</button>
    </form>
  );
}

export default function ManagementPage() {
  const granted = useUser((state) => state.permissions);
  const queryClient = useQueryClient();
  const [editingEvent, setEditingEvent] = useState<EventItem | null | undefined>();
  const [ticketEvent, setTicketEvent] = useState<number | null>(null);
  const [editingTicket, setEditingTicket] = useState<Ticket | undefined>();
  const canCreate = hasPermission(granted, permissions.eventsCreate);
  const canUpdate = hasPermission(granted, permissions.eventsUpdate);
  const canDelete = hasPermission(granted, permissions.eventsDelete);
  const canAddTicket = hasPermission(granted, ['tickets:create']);
  const canEditTicket = hasPermission(granted, ['tickets:update', 'tickets:update:own']);
  const canDeleteTicket = hasPermission(granted, ['tickets:delete', 'tickets:delete:own']);
  const { data: events = [], isPending, isError } = useQuery({ queryKey: ['managed-events'], queryFn: getManagedEvents });
  const { data: categories = [] } = useQuery({
    queryKey: ['categories'],
    queryFn: getCategories,
    enabled: canCreate || Boolean(editingEvent),
  });
  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: ['managed-events'] });
    void queryClient.invalidateQueries({ queryKey: ['events'] });
    setEditingEvent(undefined);
    setTicketEvent(null);
    setEditingTicket(undefined);
  };
  const deleteMutation = useMutation({
    mutationFn: deleteEvent,
    onSuccess: refresh,
    onError: () => toast.error('Could not delete the event.'),
  });
  const statusMutation = useMutation({
    mutationFn: ({ id, status }: { id: number; status: string }) => updateEventStatus(id, status),
    onSuccess: refresh,
    onError: () => toast.error('Could not change the event status.'),
  });
  const deleteTicketMutation = useMutation({
    mutationFn: ({ eventId, ticketId }: { eventId: number; ticketId: number }) => deleteTicket(eventId, ticketId),
    onSuccess: refresh,
    onError: () => toast.error('Could not remove the ticket tier.'),
  });

  return (
    <div className="workspace-page">
      <section className="workspace-welcome">
        <div><p className="eyebrow">ORGANIZER STUDIO</p><h1>Your events, your way.</h1><p>Create experiences and keep the details in one place.</p></div>
        {canCreate && <button className="button button-primary" onClick={() => setEditingEvent(null)}><CalendarPlus size={17} /> Create event</button>}
      </section>
      <section className="panel manage-panel">
        <div className="panel-heading"><div><p className="eyebrow">YOUR WORKSPACE</p><h2>Managed events <span className="count-badge">{events.length}</span></h2></div></div>
        {isPending ? <div className="page-loading"><span className="spinner" /> Loading events…</div>
          : isError ? <div className="notice notice-error">Your events couldn’t be loaded. Check your permissions and try again.</div>
            : events.length ? <div className="managed-event-list">
              {events.map((event) => (
                <article className="managed-event" key={event.id}>
                  <div className="managed-event-top">
                    <div className="managed-date"><span>{new Date(event.startTime).toLocaleDateString(undefined, { month: 'short' })}</span><strong>{new Date(event.startTime).getDate()}</strong></div>
                    <div className="managed-event-title"><span className="eyebrow">{event.categoryName}</span><h3>{event.title}</h3><p>{event.location} · {new Date(event.startTime).toLocaleString()}</p></div>
                    <span className={`status-pill status-${event.status.toLowerCase()}`}>{event.status}</span>
                    <div className="managed-actions">
                      {canUpdate && <button className="icon-button" title="Edit event" aria-label="Edit event" onClick={() => setEditingEvent(event)}><Edit3 size={17} /></button>}
                      {canDelete && <button className="icon-button danger-text" title="Delete event" aria-label="Delete event" onClick={() => { if (window.confirm(`Delete "${event.title}"?`)) deleteMutation.mutate(event.id); }}><Trash2 size={17} /></button>}
                    </div>
                  </div>
                  {canUpdate && <div className="event-status-control"><span>Event status</span><select value={event.status} onChange={(e) => statusMutation.mutate({ id: event.id, status: e.target.value })}><option>Draft</option><option>Published</option><option>Cancelled</option><option>Completed</option></select></div>}
                  <div className="managed-tickets">
                    <div className="managed-tickets-heading"><h4>Ticket tiers</h4>{canAddTicket && <button className="text-link" onClick={() => { setTicketEvent(event.id); setEditingTicket(undefined); }}><Plus size={15} /> Add tier</button>}</div>
                    {ticketEvent === event.id && !editingTicket && <TicketForm eventId={event.id} onClose={() => setTicketEvent(null)} onSaved={refresh} />}
                    {event.tickets?.length ? event.tickets.map((ticket) => (
                      <div className="managed-ticket" key={ticket.id}>
                        <span><strong>{ticket.name}</strong><small>{ticket.quantityAvailable} available</small></span><strong>{ticket.price === 0 ? 'Free' : `$${ticket.price.toFixed(2)}`}</strong>
                        <div>
                          {canEditTicket && <button className="icon-button" title="Edit ticket" aria-label="Edit ticket" onClick={() => { setTicketEvent(event.id); setEditingTicket(ticket); }}><Edit3 size={15} /></button>}
                          {canDeleteTicket && <button className="icon-button danger-text" title="Delete ticket" aria-label="Delete ticket" onClick={() => { if (window.confirm(`Remove "${ticket.name}"?`)) deleteTicketMutation.mutate({ eventId: event.id, ticketId: ticket.id }); }}><Trash2 size={15} /></button>}
                        </div>
                        {ticketEvent === event.id && editingTicket?.id === ticket.id && <TicketForm eventId={event.id} ticket={ticket} onClose={() => { setTicketEvent(null); setEditingTicket(undefined); }} onSaved={refresh} />}
                      </div>
                    )) : <p className="muted-copy">No ticket tiers have been added.</p>}
                  </div>
                </article>
              ))}
            </div> : <div className="empty-inline"><CalendarPlus size={25} /><strong>Your next great event starts here</strong><span>Set the details, add ticket tiers, and publish when you’re ready.</span>{canCreate && <button className="button button-primary" onClick={() => setEditingEvent(null)}>Create your first event</button>}</div>}
      </section>
      {editingEvent !== undefined && <EventForm event={editingEvent ?? undefined} categories={categories} onClose={() => setEditingEvent(undefined)} onSaved={refresh} />}
    </div>
  );
}
