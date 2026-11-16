import { useState } from 'react';
import { Link } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { ArrowRight, CalendarDays, MapPin, Search, Sparkles } from 'lucide-react';
import { browseEvents } from '../../../services/eventService';
import type { EventItem } from '../../../shared/types/EventTypes';
import { errorNoticeStyles, eyebrowStyles, outlineButtonStyles, primaryButtonStyles, smallButtonStyles, textLinkStyles } from '../../../shared/styles';

const formatDate = (value: string) =>
  new Intl.DateTimeFormat(undefined, { weekday: 'short', month: 'short', day: 'numeric' }).format(new Date(value));

function EventCard({ event, index }: { event: EventItem; index: number }) {
  const price = event.tickets?.length ? Math.min(...event.tickets.map((ticket) => ticket.price)) : null;
  const artStyles = [
    'bg-[linear-gradient(135deg,#edc2a9,#ea8e79_46%,#784e79)]',
    'bg-[linear-gradient(135deg,#b6d2c2,#6c9e8a_48%,#385b60)]',
    'bg-[linear-gradient(135deg,#f5d894,#e99f70_48%,#a34a62)]',
  ];
  return (
    <article className="overflow-hidden rounded-[15px] border border-[#eae8e2] bg-white transition duration-200 hover:-translate-y-[3px] hover:shadow-card">
      <div className={`relative flex h-[165px] items-center justify-center overflow-hidden ${artStyles[index % artStyles.length]} max-[650px]:h-[185px]`}>
        <span className="absolute left-[14px] top-[13px] z-[2] rounded-full bg-white/90 px-2.5 py-1.5 text-[10px] font-bold text-[#38322f]">{event.categoryName}</span>
        <div className="rotate-[-10deg] text-white/35"><Sparkles size={35} /></div>
        <span className="absolute bottom-9 right-[14px] text-[10px] font-extrabold uppercase tracking-[.12em] text-white/80">{new Date(event.startTime).toLocaleDateString(undefined, { month: 'short' })}</span>
        <span className="absolute -bottom-[7px] right-[13px] text-[57px] font-extrabold leading-none tracking-[-.1em] text-white">{new Date(event.startTime).getDate()}</span>
      </div>
      <div className="px-[17px] pb-[14px] pt-4">
        <p className="mb-2 flex items-center gap-1.5 text-[11px] font-bold text-violet"><CalendarDays size={15} /> {formatDate(event.startTime)}</p>
        <h3 className="m-0 text-[17px] font-semibold tracking-[-.035em]">{event.title}</h3>
        <p className="mt-2 mb-3 line-clamp-2 min-h-[38px] text-xs leading-[1.55] text-[#77736d]">{event.description || 'A gathering worth making time for.'}</p>
        <div className="flex items-center gap-1.5 overflow-hidden text-[11px] text-[#77736d]"><MapPin size={15} /><span className="overflow-hidden text-ellipsis whitespace-nowrap">{event.location}</span></div>
        <div className="mt-[13px] flex items-center justify-between border-t border-[#f0efec] pt-3 text-xs font-bold">
          <span>{price === null ? 'See tickets' : price === 0 ? 'Free' : `From $${price.toFixed(2)}`}</span>
          <Link className="grid size-[30px] place-items-center rounded-full bg-[#f1edff] text-violet" to={`/events/${event.id}`} aria-label={`View ${event.title}`}><ArrowRight size={18} /></Link>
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
      <section className="grid min-h-[490px] grid-cols-[1.05fr_.95fr] items-center gap-[55px] py-[52px] pb-[46px] max-[900px]:gap-7 max-[650px]:grid-cols-1 max-[650px]:gap-[27px] max-[650px]:py-[39px] max-[650px]:pb-8">
        <div className="relative z-[1]">
          <p className={`${eyebrowStyles} mb-2.5`}><span className="mr-[7px] inline-block size-[7px] rounded-full bg-[#8d72eb] align-[1px]" /> FIND YOUR PEOPLE</p>
          <h1 className="m-0 text-[clamp(44px,5.5vw,72px)] font-bold leading-[1.04] tracking-[-.075em] text-ink max-[650px]:text-[47px]">Good things happen<br /><span className="text-violet">when we gather.</span></h1>
          <p className="mt-5 mb-[27px] max-w-[490px] text-[15px] leading-[1.75] text-[#77736d]">Discover experiences, meet your people, and make the kind of memories that stay with you.</p>
          <form className="flex max-w-[535px] items-center gap-3 rounded-[13px] border border-[#e6e3dc] bg-white py-[7px] pl-4 pr-2 text-[#99958d] shadow-[0_10px_24px_rgb(44_41_35_/_5%)]" onSubmit={submitSearch}>
            <Search size={19} className="shrink-0" />
            <input className="h-[38px] min-w-0 flex-1 border-0 bg-transparent text-[13px] text-ink outline-none placeholder:text-[#99958d]" aria-label="Search events" placeholder="Search events, places, or interests" value={searchText} onChange={(event) => setSearchText(event.target.value)} />
            <button type="submit" className={`${primaryButtonStyles} min-h-[39px]`}>Search</button>
          </form>
          <div className="mt-[17px] text-[11px] text-[#89857f]"><span className="mr-[7px] inline-block size-1.5 rounded-full bg-[#67a98a] align-[1px]" /> Curated experiences for your city and beyond</div>
        </div>
        <div className="relative grid min-h-[380px] place-items-center overflow-hidden rounded-[26px] bg-[linear-gradient(145deg,#f3edff_0%,#e5dcff_46%,#cbbcf7_100%)] max-[900px]:min-h-[340px] max-[650px]:min-h-[295px]" aria-hidden="true">
          <div className="absolute right-[12%] -top-[50px] size-[235px] rounded-full bg-[#ffe6a3]" />
          <div className="absolute left-[18%] top-12 z-[1] flex h-[285px] w-[220px] flex-col justify-end rounded-lg bg-[linear-gradient(152deg,#f19273_0_40%,#d85766_40%_72%,#772f5c_72%)] p-[22px] text-white shadow-[0_26px_45px_rgb(60_46_118_/_18%)] [transform:rotate(-12deg)] max-[900px]:h-[245px] max-[900px]:w-[175px] max-[650px]:left-[17%] max-[650px]:top-[34px] max-[650px]:h-[220px] max-[650px]:w-40"><span className="text-[11px] font-extrabold tracking-[.2em]">MAKE</span><strong className="text-[37px] leading-[.96] tracking-[-.07em] max-[900px]:text-[31px]">MEMORIES</strong></div>
          <div className="absolute right-[17%] bottom-7 z-[2] flex h-[285px] w-[220px] flex-col justify-end rounded-lg bg-[linear-gradient(154deg,#313d6d_0_35%,#5765a0_35%_58%,#e38968_58%)] p-[22px] text-white shadow-[0_26px_45px_rgb(60_46_118_/_18%)] [transform:rotate(9deg)] max-[900px]:h-[245px] max-[900px]:w-[175px] max-[650px]:right-[16%] max-[650px]:bottom-[18px] max-[650px]:h-[220px] max-[650px]:w-40"><span className="text-[11px] font-extrabold tracking-[.2em]">YOUR NEXT</span><strong className="text-[37px] leading-[.96] tracking-[-.07em] max-[900px]:text-[31px]">STORY</strong><small className="mt-1.5 font-serif text-base italic">starts here</small></div>
          <div className="absolute -left-[85px] bottom-[10px] h-[180px] w-[360px] rotate-[-33deg] rounded-[50%] border border-white/65" /><div className="absolute -right-[120px] top-[15px] h-[180px] w-[360px] [transform:rotate(40deg)] rounded-[50%] border border-white/65" />
          <span className="absolute left-[52%] top-12 z-[3] text-[27px] text-white">✳</span><span className="absolute bottom-[53px] left-[12%] z-[3] text-[21px] text-[#fff0bc]">✦</span>
        </div>
      </section>

      <section className="border-t border-line pb-[15px] pt-[50px] max-[650px]:pt-8">
        <div className="mb-6 flex items-end justify-between gap-5 max-[650px]:flex-col max-[650px]:items-start max-[650px]:gap-[7px]">
          <div><p className={eyebrowStyles}>THE GOOD STUFF</p><h2 className="m-0 text-[27px] font-semibold tracking-[-.05em]">{search ? 'Search results' : 'Find your next thing'}</h2></div>
          <p className="mb-1 text-xs text-muted">Experiences made for sharing.</p>
        </div>
        {isPending ? <div className="grid grid-cols-3 gap-[19px] max-[650px]:grid-cols-1">{[1, 2, 3].map((item) => <div className="h-[350px] animate-shimmer rounded-[15px] bg-[linear-gradient(100deg,#eeece7_20%,#f8f7f4_40%,#eeece7_60%)] bg-[length:200%_100%]" key={item} />)}</div>
          : isError ? <div className={`${errorNoticeStyles} flex items-center justify-between`}><span>We couldn’t load events right now.</span><button className={textLinkStyles} onClick={() => void refetch()}>Try again</button></div>
            : events.length ? <div className="grid grid-cols-3 gap-[19px] max-[900px]:grid-cols-2 max-[650px]:grid-cols-1">{events.map((event, index) => <EventCard key={event.id} event={event} index={index} />)}</div>
              : <div className="flex min-h-[250px] flex-col items-center justify-center gap-2.5 text-center text-muted"><div className="mb-[3px] grid size-[52px] place-items-center rounded-full bg-[#eeeaff] text-violet"><CalendarDays /></div><h3 className="m-0 text-ink">No events found</h3><p className="mb-1 text-xs">Try a different search, or check back soon for something new.</p>{search && <button className={`${outlineButtonStyles} ${smallButtonStyles}`} onClick={() => { setSearch(''); setSearchText(''); }}>Clear search</button>}</div>}
      </section>
    </div>
  );
}
