import { useState } from 'react';
import { Link } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { ArrowRight, CalendarDays, MapPin, Search, Sparkles } from 'lucide-react';
import { browseEvents } from '../../../services/eventService';
import type { EventItem } from '../../../shared/types/EventTypes';

const formatDate = (value: string) =>
  new Intl.DateTimeFormat(undefined, { weekday: 'short', month: 'short', day: 'numeric' }).format(new Date(value));

function EventCard({ event }: { event: EventItem }) {
  const price = event.tickets?.length ? Math.min(...event.tickets.map((ticket) => ticket.price)) : null;
  return (
    <article className="event-card">
      <div className="event-card-art">
        <span className="event-category">{event.categoryName}</span>
        <div className="event-card-symbol"><Sparkles size={35} /></div>
        <span className="event-card-month">{new Date(event.startTime).toLocaleDateString(undefined, { month: 'short' })}</span>
        <span className="event-card-day">{new Date(event.startTime).getDate()}</span>
      </div>
      <div className="event-card-content">
        <p className="event-card-date"><CalendarDays size={15} /> {formatDate(event.startTime)}</p>
        <h3>{event.title}</h3>
        <p className="event-card-description">{event.description || 'A gathering worth making time for.'}</p>
        <div className="event-card-meta"><MapPin size={15} /><span>{event.location}</span></div>
        <div className="event-card-bottom">
          <span>{price === null ? 'See tickets' : price === 0 ? 'Free' : `From $${price.toFixed(2)}`}</span>
          <Link to={`/events/${event.id}`} aria-label={`View ${event.title}`}><ArrowRight size={18} /></Link>
        </div>
      </div>
    </article>
  );
}

export default function EventsPage() {
  const [searchText, setSearchText] = useState('');
  const [search, setSearch] = useState('');
  const { data: events = [], isPending, isError, refetch } = useQuery({
    queryKey: ['events', search],
    queryFn: () => browseEvents({ search: search || undefined, page: 1, pageSize: 24 }),
  });

  const submitSearch = (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setSearch(searchText.trim());
  };

  return (
    <div>
      <section className="hero-section">
        <div className="hero-copy">
          <p className="eyebrow"><span className="eyebrow-dot" /> FIND YOUR PEOPLE</p>
          <h1>Good things happen<br /><span>when we gather.</span></h1>
          <p className="hero-description">Discover experiences, meet your people, and make the kind of memories that stay with you.</p>
          <form className="event-search" onSubmit={submitSearch}>
            <Search size={19} />
            <input aria-label="Search events" placeholder="Search events, places, or interests" value={searchText} onChange={(event) => setSearchText(event.target.value)} />
            <button type="submit" className="button button-primary">Search</button>
          </form>
          <div className="hero-note"><span className="note-dot" /> Curated experiences for your city and beyond</div>
        </div>
        <div className="hero-visual" aria-hidden="true">
          <div className="hero-sun" />
          <div className="hero-poster poster-back"><span>MAKE</span><strong>MEMORIES</strong></div>
          <div className="hero-poster poster-front"><span>YOUR NEXT</span><strong>STORY</strong><small>starts here</small></div>
          <div className="hero-orbit orbit-one" /><div className="hero-orbit orbit-two" />
          <span className="visual-spark spark-one">✳</span><span className="visual-spark spark-two">✦</span>
        </div>
      </section>

      <section className="events-section">
        <div className="section-heading">
          <div><p className="eyebrow">THE GOOD STUFF</p><h2>{search ? 'Search results' : 'Find your next thing'}</h2></div>
          <p>Experiences made for sharing.</p>
        </div>
        {isPending ? <div className="loading-grid">{[1, 2, 3].map((item) => <div className="skeleton-card" key={item} />)}</div>
          : isError ? <div className="notice notice-error"><span>We couldn’t load events right now.</span><button className="text-link" onClick={() => void refetch()}>Try again</button></div>
            : events.length ? <div className="event-grid">{events.map((event) => <EventCard key={event.id} event={event} />)}</div>
              : <div className="empty-state"><div className="empty-icon"><CalendarDays /></div><h3>No events found</h3><p>Try a different search, or check back soon for something new.</p>{search && <button className="button button-outline" onClick={() => { setSearch(''); setSearchText(''); }}>Clear search</button>}</div>}
      </section>
    </div>
  );
}
