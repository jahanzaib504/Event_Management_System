import { useState, type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { CalendarPlus, Edit3, Plus, Trash2, X } from 'lucide-react';
import toast from 'react-hot-toast';
import { deleteEvent, deleteTicket, getCategories, getManagedEvents, saveEvent, saveTicket, updateEventStatus } from '../../../services/eventService';
import { hasPermission, permissions } from '../../../shared/auth/permissions';
import type { Category, EventItem, EventRequest, Ticket, TicketRequest } from '../../../shared/types/EventTypes';
import { useUser } from '../../../shared/store/userStore';
import { getApiErrorMessage } from '../../../utils/getApiErrorMessage';
import { emptyInlineStyles, errorNoticeStyles, eyebrowStyles, formControlStyles, iconButtonStyles, mutedStyles, outlineButtonStyles, panelStyles, primaryButtonStyles, smallButtonStyles, textButtonStyles, textLinkStyles } from '../../../shared/styles';

const localInputTime = (value: string) => {
  const date = new Date(value);
  date.setMinutes(date.getMinutes() - date.getTimezoneOffset());
  return date.toISOString().slice(0, 16);
};

const emptyEvent: EventRequest = {
  title: '', description: '', location: '', categoryId: 0,
  startTime: '', endTime: '',
};

const eventStatusStyles: Record<string, string> = {
  draft: 'bg-[#fff4dc] text-[#a37536]',
  published: 'bg-[#eaf5ee] text-[#32815d]',
  cancelled: 'bg-[#fff0ee] text-[#a84949]',
  completed: 'bg-[#f0edff] text-[#5e52a4]',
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
    onError: (error) => toast.error(getApiErrorMessage(error, 'Could not save this event. Check the details and try again.')),
  });

  const update = (field: keyof typeof values, value: string | number) => setValues((current) => ({ ...current, [field]: value }));
  const submit = (formEvent: FormEvent) => {
    formEvent.preventDefault();
    if (new Date(values.endTime) <= new Date(values.startTime)) return toast.error('The end time must be after the start time.');
    mutation.mutate();
  };

  return (
    <div className="fixed inset-0 z-50 grid place-items-center bg-[rgb(29_27_33_/_45%)] p-5 backdrop-blur" role="presentation" onMouseDown={(event) => { if (event.target === event.currentTarget) onClose(); }}>
      <section className="max-h-[92vh] w-[min(650px,100%)] overflow-y-auto rounded-2xl bg-white p-[25px] shadow-[0_25px_80px_rgb(0_0_0_/_20%)]" role="dialog" aria-modal="true" aria-labelledby="event-form-title">
        <div className="mb-[19px] flex items-center justify-between"><div><p className={eyebrowStyles}>EVENT DETAILS</p><h2 className="m-0 text-[22px] font-semibold tracking-[-.05em]" id="event-form-title">{event ? 'Edit event' : 'Create an event'}</h2></div><button className={iconButtonStyles} onClick={onClose} aria-label="Close"><X /></button></div>
        <form className="grid grid-cols-2 gap-[13px] max-[650px]:grid-cols-1" onSubmit={submit}>
          <label className="col-span-2 grid gap-1.5 text-[10px] font-bold text-[#625f59] max-[650px]:col-span-1">Event name<input className={formControlStyles} required maxLength={200} value={values.title} onChange={(e) => update('title', e.target.value)} placeholder="Give your event a name" /></label>
          <label className="col-span-2 grid gap-1.5 text-[10px] font-bold text-[#625f59] max-[650px]:col-span-1">Description<textarea className={`${formControlStyles} resize-y`} rows={4} value={values.description} onChange={(e) => update('description', e.target.value)} placeholder="What should guests know?" /></label>
          <label className="grid gap-1.5 text-[10px] font-bold text-[#625f59]">Category<select className={formControlStyles} required value={values.categoryId || ''} onChange={(e) => update('categoryId', Number(e.target.value))}><option value="" disabled>Choose a category</option>{categories.map((category) => <option value={category.id} key={category.id}>{category.name}</option>)}</select>{!categories.length && <small className="text-[10px] font-medium text-danger">A category is required. Ask an administrator to add one.</small>}</label>
          <label className="grid gap-1.5 text-[10px] font-bold text-[#625f59]">Location<input className={formControlStyles} required maxLength={255} value={values.location} onChange={(e) => update('location', e.target.value)} placeholder="Venue or address" /></label>
          <label className="grid gap-1.5 text-[10px] font-bold text-[#625f59]">Starts<input className={formControlStyles} required type="datetime-local" value={values.startTime} onChange={(e) => update('startTime', e.target.value)} /></label>
          <label className="grid gap-1.5 text-[10px] font-bold text-[#625f59]">Ends<input className={formControlStyles} required type="datetime-local" value={values.endTime} onChange={(e) => update('endTime', e.target.value)} /></label>
          <div className="col-span-2 mt-[5px] flex justify-end gap-2 max-[650px]:col-span-1 max-[650px]:flex-col-reverse"><button type="button" className={`${outlineButtonStyles} max-[650px]:w-full`} onClick={onClose}>Cancel</button><button type="submit" className={`${primaryButtonStyles} disabled:cursor-not-allowed disabled:opacity-60 max-[650px]:w-full`} disabled={mutation.isPending || !categories.length}>{mutation.isPending ? 'Saving…' : event ? 'Save changes' : 'Create draft'}</button></div>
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
    onError: (error) => toast.error(getApiErrorMessage(error, 'Could not save this ticket.')),
  });
  return (
    <form className="my-[9px] flex flex-wrap items-center gap-[7px]" onSubmit={(event) => { event.preventDefault(); mutation.mutate(); }}>
      <input className={`${formControlStyles} w-[125px] p-2 text-[10px] max-[650px]:flex-1`} required maxLength={100} aria-label="Ticket name" placeholder="Ticket name" value={values.name} onChange={(e) => setValues({ ...values, name: e.target.value })} />
      <input className={`${formControlStyles} w-[90px] p-2 text-[10px]`} required type="number" min="0" step="0.01" aria-label="Ticket price" placeholder="Price" value={values.price} onChange={(e) => setValues({ ...values, price: Number(e.target.value) })} />
      <input className={`${formControlStyles} w-[90px] p-2 text-[10px]`} required type="number" min="0" aria-label="Available quantity" placeholder="Quantity" value={values.quantityAvailable} onChange={(e) => setValues({ ...values, quantityAvailable: Number(e.target.value) })} />
      <input className={`${formControlStyles} w-[125px] p-2 text-[10px] max-[650px]:flex-1`} type="datetime-local" aria-label="Sales start time" title="Sales start (optional)" value={values.salesStartTime ?? ''} onChange={(e) => setValues({ ...values, salesStartTime: e.target.value })} />
      <input className={`${formControlStyles} w-[125px] p-2 text-[10px] max-[650px]:flex-1`} type="datetime-local" aria-label="Sales end time" title="Sales end (optional)" value={values.salesEndTime ?? ''} onChange={(e) => setValues({ ...values, salesEndTime: e.target.value })} />
      <button className={`${primaryButtonStyles} ${smallButtonStyles}`} disabled={mutation.isPending}>{mutation.isPending ? 'Saving…' : 'Save ticket'}</button>
      <button type="button" className={textButtonStyles} onClick={onClose}>Cancel</button>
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
    onError: (error) => toast.error(getApiErrorMessage(error, 'Could not delete the event.')),
  });
  const statusMutation = useMutation({
    mutationFn: ({ id, status }: { id: number; status: string }) => updateEventStatus(id, status),
    onSuccess: refresh,
    onError: (error) => toast.error(getApiErrorMessage(error, 'Could not change the event status.')),
  });
  const deleteTicketMutation = useMutation({
    mutationFn: ({ eventId, ticketId }: { eventId: number; ticketId: number }) => deleteTicket(eventId, ticketId),
    onSuccess: refresh,
    onError: (error) => toast.error(getApiErrorMessage(error, 'Could not remove the ticket tier.')),
  });

  return (
    <div className="pt-10 max-[650px]:pt-6">
      <section className="mb-[25px] flex min-h-[150px] items-center justify-between gap-[25px] rounded-[17px] bg-[linear-gradient(112deg,#282738,#45416f_63%,#715bd0)] px-[31px] py-[27px] text-white max-[650px]:mb-0 max-[650px]:flex-col max-[650px]:items-start max-[650px]:p-[22px]">
        <div><p className={`${eyebrowStyles} text-[#c9c1ef]`}>ORGANIZER STUDIO</p><h1 className="mb-2 mt-0 text-[clamp(27px,4vw,39px)] font-semibold tracking-[-.06em]">Your events, your way.</h1><p className="m-0 text-xs text-[#d1cfdd]">Create experiences and keep the details in one place.</p></div>
        {canCreate && <button className={`${primaryButtonStyles} max-[650px]:w-full`} onClick={() => setEditingEvent(null)}><CalendarPlus size={17} /> Create event</button>}
      </section>
      <section className={panelStyles}>
        <div className="mb-[18px] flex items-center justify-between gap-[14px]"><div><p className={`${eyebrowStyles} mb-[5px]`}>YOUR WORKSPACE</p><h2 className="m-0 flex items-center gap-2 text-[19px] font-semibold">Managed events <span className="grid size-[23px] min-w-[23px] place-items-center rounded-full bg-[#f0ecff] text-[10px] font-normal text-violet">{events.length}</span></h2></div></div>
        {isPending ? <div className="flex min-h-40 items-center justify-center gap-2.5 text-xs text-muted"><span className="size-[17px] animate-spin rounded-full border-2 border-[#e1dcf5] border-t-violet" /> Loading events…</div>
          : isError ? <div className={errorNoticeStyles}>Your events couldn’t be loaded. Check your permissions and try again.</div>
            : events.length ? <div className="grid gap-4">
              {events.map((event) => (
                <article className="rounded-xl border border-[#eeece7] p-[17px]" key={event.id}>
                  <div className="flex items-center gap-[13px] max-[650px]:flex-wrap">
                    <div className="grid h-[52px] w-12 shrink-0 content-center justify-items-center rounded-[9px] bg-[#f2efff] text-violet"><span className="text-[9px] font-extrabold uppercase">{new Date(event.startTime).toLocaleDateString(undefined, { month: 'short' })}</span><strong className="text-[17px]">{new Date(event.startTime).getDate()}</strong></div>
                    <div className="min-w-0 flex-1 max-[650px]:basis-[calc(100%-65px)]"><span className={`${eyebrowStyles} mb-[3px] block text-[9px]`}>{event.categoryName}</span><h3 className="mb-[5px] mt-0 overflow-hidden text-ellipsis whitespace-nowrap text-sm font-semibold">{event.title}</h3><p className="m-0 overflow-hidden text-ellipsis whitespace-nowrap text-[10px] text-muted">{event.location} · {new Date(event.startTime).toLocaleString()}</p></div>
                    <span className={`inline-flex w-max items-center gap-[5px] rounded-full px-2 py-1 text-[9px] font-bold capitalize ${eventStatusStyles[event.status.toLowerCase()] ?? 'bg-[#efeeeb] text-[#807c75]'} max-[650px]:ml-[60px]`}>{event.status}</span>
                    <div className="flex">
                      {canUpdate && <button className={iconButtonStyles} title="Edit event" aria-label="Edit event" onClick={() => setEditingEvent(event)}><Edit3 size={17} /></button>}
                      {canDelete && <button className={`${iconButtonStyles} text-danger`} title="Delete event" aria-label="Delete event" onClick={() => { if (window.confirm(`Delete "${event.title}"?`)) deleteMutation.mutate(event.id); }}><Trash2 size={17} /></button>}
                    </div>
                  </div>
                  {canUpdate && <div className="ml-[61px] mt-3 flex items-center gap-[9px] text-[10px] text-muted max-[650px]:ml-0"><span>Event status</span><select className="min-w-[120px] rounded-lg border border-[#e5e3dd] bg-white px-2 py-1.5 text-xs text-ink" value={event.status} onChange={(e) => statusMutation.mutate({ id: event.id, status: e.target.value })}><option>Draft</option><option>Published</option><option>Cancelled</option><option>Completed</option></select></div>}
                  <div className="ml-[61px] mt-[15px] border-t border-[#efede8] pt-[13px] max-[650px]:ml-0">
                    <div className="mb-[7px] flex items-center justify-between"><h4 className="m-0 text-[11px] font-semibold">Ticket tiers</h4>{canAddTicket && <button className={`${textLinkStyles} text-[10px]`} onClick={() => { setTicketEvent(event.id); setEditingTicket(undefined); }}><Plus size={15} /> Add tier</button>}</div>
                    {ticketEvent === event.id && !editingTicket && <TicketForm eventId={event.id} onClose={() => setTicketEvent(null)} onSaved={refresh} />}
                    {event.tickets?.length ? event.tickets.map((ticket) => (
                      <div className="grid grid-cols-[minmax(0,1fr)_auto_auto] items-center gap-2.5 border-b border-[#f2f0ec] py-2" key={ticket.id}>
                        <span className="grid gap-[3px]"><strong className="text-[10px]">{ticket.name}</strong><small className="text-[9px] text-muted">{ticket.quantityAvailable} available</small></span><strong className="text-[10px]">{ticket.price === 0 ? 'Free' : `$${ticket.price.toFixed(2)}`}</strong>
                        <div className="flex">
                          {canEditTicket && <button className={iconButtonStyles} title="Edit ticket" aria-label="Edit ticket" onClick={() => { setTicketEvent(event.id); setEditingTicket(ticket); }}><Edit3 size={15} /></button>}
                          {canDeleteTicket && <button className={`${iconButtonStyles} text-danger`} title="Delete ticket" aria-label="Delete ticket" onClick={() => { if (window.confirm(`Remove "${ticket.name}"?`)) deleteTicketMutation.mutate({ eventId: event.id, ticketId: ticket.id }); }}><Trash2 size={15} /></button>}
                        </div>
                        {ticketEvent === event.id && editingTicket?.id === ticket.id && <TicketForm eventId={event.id} ticket={ticket} onClose={() => { setTicketEvent(null); setEditingTicket(undefined); }} onSaved={refresh} />}
                      </div>
                    )) : <p className={mutedStyles}>No ticket tiers have been added.</p>}
                  </div>
                </article>
              ))}
            </div> : <div className={`${emptyInlineStyles} min-h-[175px]`}><CalendarPlus size={25} className="text-[#9c88e7]" /><strong className="text-[13px] text-[#45413c]">Your next great event starts here</strong><span className="max-w-[300px] text-[11px] leading-[1.5] text-muted">Set the details, add ticket tiers, and publish when you’re ready.</span>{canCreate && <button className={primaryButtonStyles} onClick={() => setEditingEvent(null)}>Create your first event</button>}</div>}
      </section>
      {editingEvent !== undefined && <EventForm event={editingEvent ?? undefined} categories={categories} onClose={() => setEditingEvent(undefined)} onSaved={refresh} />}
    </div>
  );
}
