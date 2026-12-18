import { useUser } from "@/shared/store/userStore";
import {
  AlertCircle,
  ArrowUp,
  Check,
  ChevronDown,
  Circle,
  Loader2,
  LoaderCircle,
  MessageSquareText,
  Plus,
  Send,
  ShieldCheck,
  SidebarIcon,
  Sparkles,
  Wrench,
  X,
} from "lucide-react";
import { useEffect, useRef, useState, type FormEvent } from "react";
import { createPortal } from "react-dom";
import {
  getConversations,
  streamAgentMessage,
  type AgentActivityEvent,
} from "@/services/intelligenceService";
import { useQuery } from "@tanstack/react-query";
import type { Conversation } from "@/shared/types/IntelligenceTypes";

type ChatMessage = {
  id: number;
  role: "user" | "assistant";
  content: string,
  Text: string,
};
const ChatbotSidebar = (setConversationId: any) => {
  // const conversations =
  const [open, setOpen] = useState(false);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const pageSize = 10;
  
  const {data: conversations, isPending, isError} = useQuery<Conversation[]>({queryFn: ()=>getConversations({page, pageSize, search}), queryKey: []});

  if (!open) {
    return (
      <div className="absolute top-3 left-3 rounded-full hover:bg-gray-300 p-1" onClick={() => setOpen(true)}>
        <SidebarIcon size={18} />
      </div>
    )
  }

  return (
    <div className="w-50 absolute top-0 left-0 bg-white h-screen">
      <div className="flex justify-around items-center mt-5">
        <h2 className="text-lg font-bold">Gatherly</h2>
        <span><SidebarIcon size={18} /></span>
      </div>
      {/* Search Section */}
      <div className="mt-5">

      </div>
      {/* Conversation Section*/}
      <div>
        {isPending &&            
        <span className="p-2 rounded-full bg-gray-500 text-white inline-flex items-center justify-center mt-3">
                      <Loader2 size={18} className="animate-spin" />
                    </span>}
        {isError && <div>Error while loading conversations</div>}
        
        <button>New</button>
        {conversations && conversations?.map((c)=>(
        <div key={c.id}>
          <button onClick={()=>setConversationId(c.id)}>{c.title}</button>
        </div>))}
        
      </div>
    </div>
  )
}
export const ChatbotSection = () => {
  const user = useUser((state) => state.user);
  const userId = user?.id;
  const [conversationId, setConversationId] = useState(null);
  const [isOpen, setIsOpen] = useState(false);
  const [draft, setDraft] = useState("");
  const [prompt, setPrompt] = useState("");
  const [isSending, setSending] = useState(false);
  const [messages, setMessages] = useState([]);

  const startNewConversation = () => { }
  return createPortal(
    <>
      {!isOpen && (
        <button
          type="button"
          onClick={() => setIsOpen(true)}
          className="fixed bottom-6 right-6 z-40 inline-flex size-14 items-center justify-center rounded-full bg-[#362d72] text-white shadow-[0_12px_35px_rgba(54,45,114,.3)] transition hover:-translate-y-0.5 hover:bg-[#29225c]"
          aria-label="Open Gatherly assistant"
          title="Ask Gatherly"
        >
          <Sparkles size={21} />
        </button>
      )}

      {isOpen && (
        <section
          className="fixed inset-y-0 right-0 z-50 flex w-full flex-col border-l border-[#e7e4ef] bg-[#fbfaff] shadow-[-18px_0_60px_rgba(30,25,60,.13)] sm:w-[420px]"
          aria-label="Gatherly AI assistant"
          aria-live="polite"
        >
          <header className="flex items-center justify-between border-b border-[#ebe8f1] bg-white px-5 py-4">
            <div className="flex items-center gap-3">
              <span className="grid size-10 place-items-center rounded-[14px] bg-[#eeeaff] text-[#6253b6]">
                <Sparkles size={19} />
              </span>
              <div>
                <h2 className="m-0 text-[15px] font-bold text-[#26233b]">Gatherly assistant</h2>
                <p className="m-0 mt-0.5 text-[11px] text-[#817d91]">Ready to help with your events</p>
              </div>
            </div>
            <div className="flex items-center gap-1">
              <button
                type="button"
                onClick={startNewConversation}
                disabled={isSending}
                className="grid size-9 place-items-center rounded-xl text-[#77738a] transition hover:bg-[#f3f1f8] hover:text-[#352d71] disabled:cursor-not-allowed disabled:opacity-40"
                aria-label="Start a new conversation"
                title="New conversation"
              >
                <Plus size={18} />
              </button>
              <button
                type="button"
                onClick={() => setIsOpen(false)}
                className="grid size-9 place-items-center rounded-xl text-[#77738a] transition hover:bg-[#f3f1f8] hover:text-[#352d71]"
                aria-label="Close assistant"
              >
                <X size={18} />
              </button>
            </div>
          </header>

          <div className="flex items-center gap-2 border-b border-[#eeebf4] bg-[#f7f5fc] px-5 py-2.5 text-[11px] text-[#77738c]">
            <ShieldCheck size={14} className="text-[#7565c8]" />
            <span>Actions follow your account permissions</span>
          </div>


            {conversationId === null &&
              <div className="mt-12 flex flex-col items-center">
                <h2 className="text-2xl ">Whats on your mind today?</h2>
                <div className="flex flex-row mt-8 p-2 rounded-2xl bg-zinc-200 gap-2 items-center">
                  <span className="hover:bg-zinc-400 rounded-full p-2"><Plus size={20} /></span>
                  <input type="text" onChange={(e) => setPrompt(e.target.value)} placeholder="Search" value={prompt} className="outline-none w-70" />
                  {!isSending && <span className="p-2 rounded-full bg-blue-500 text-white"><ArrowUp size={18} /></span>}
                  {isSending && (
                    <span className="p-2 rounded-full bg-blue-500 text-white inline-flex items-center justify-center">
                      <Loader2 size={18} className="animate-spin" />
                    </span>
                  )}
                </div>
              </div>}
            <div className="flex-1 space-y-4 overflow-y-auto px-4 py-5">


            </div>

            <ChatbotSidebar />
        </section>
      )}
    </>,
    document.body,
  );
};
