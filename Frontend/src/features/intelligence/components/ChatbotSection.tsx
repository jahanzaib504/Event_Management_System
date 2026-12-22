import { useUser } from "@/shared/store/userStore";
import {
  ActivityIcon,
  AlertCircle,
  ArrowRightSquare,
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
  Square,
  Wrench,
  ChevronRight,
  X,
} from "lucide-react";
import { Activity, useEffect, useRef, useState, type FormEvent } from "react";
import { createPortal } from "react-dom";
import {
  getConversations,
  getMessages,
  streamAgentMessage,
  type AgentActivityEvent,
} from "@/services/intelligenceService";
import { useQuery } from "@tanstack/react-query";
import type { Conversation } from "@/shared/types/IntelligenceTypes";
import type { Message } from "./types/Message";
import { MarkdownRenderer } from "@/shared/components/MarkdownRenderer";

type ChatMessage = {
  id: number;
  role: "user" | "assistant";
  content: string,
  Text: string,
};
interface ChatbotInterface {
  setConversationId: (id: number | undefined) => void,
  conversationId?: number,
}
const ChatbotSidebar = ({ setConversationId, conversationId }: ChatbotInterface) => {
  // const conversations =
  const [open, setOpen] = useState(false);
  const page = 1;
  const [search, setSearch] = useState("");
  const pageSize = 10;

  const { data: conversations, isPending, isError } = useQuery<Conversation[]>({ queryFn: () => getConversations({ page, pageSize, search }), queryKey: ["conversations"] });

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
        <button onClick={() => setOpen(false)} className="rounded-full p-1 hover:bg-gray-300"><span><SidebarIcon size={18} /></span></button>
      </div>
      {/* Search Section */}
      <div className="mt-5 text-center">
        <input type="text" placeholder="Search" className="text-lg w-4/5 p-1 outline-none rounded-xl bg-zinc-200" />
      </div>


      {isPending &&
        <span className="p-2 rounded-full text-gray-400 text-center inline-flex items-center justify-center mt-3">
          <Loader2 size={18} className="animate-spin" />
        </span>}
      {isError && <div className="text-sm bg-red-500/70 w-fit p-2">Error</div>}


      {/* Conversation Section*/}
      {!isPending && !isError && <div className="flex flex-col">

        <button>New</button>
        {conversations && conversations?.map((c) => (
          <div key={c.id} className={`p-2 hover:bg-zinc-200 ${c.id == conversationId ? "bg-zinc-400" : ""}`}>
            <button onClick={() => setConversationId(c.id)}>{c.title}</button>
          </div>))}

      </div>}
    </div>
  )
}

export const ChatbotSection = () => {
  const user = useUser((state) => state.user);
  const userId = user?.id;
  const [conversationId, setConversationId] = useState<number | undefined>(undefined);
  const [isOpen, setIsOpen] = useState(false);
  const [draft, setDraft] = useState("");
  const [prompt, setPrompt] = useState("");
  const [isSending, setSending] = useState(false);
  const { data: messages, isPending, isError } = useQuery<Message[]>({ queryFn: () => getMessages(conversationId!), queryKey: ["messages", conversationId], enabled: !!conversationId });
  const controller = new AbortController();
  const [events, setEvents] = useState<AgentActivityEvent[]>([]);

  const onEvent = (event: AgentActivityEvent) => {
    // If the event is first the extract the conversationId
    if (events.length === 0) {
      setConversationId(event.conversationId);
    }
    console.log(event);
    // Push the new event to the array
    setEvents((prev) => [...prev, event]);
  }

  const startNewMessage = async () => {
    // messages.push({text:prompt, role: "user", content: ""});
    if (prompt.trim().length > 0) {
      setSending(true);
      await streamAgentMessage(prompt, conversationId, onEvent, controller.signal);
      setSending(false);
    }
  }
  // Ends the conversation
  const endMessage = () => {
    // Set the flag to false so user can input
    setSending(false);
    // Stop the asynchronous call
    controller.abort();
    // Put the conversations in message

  }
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
          className="fixed inset-y-0 right-0 z-50 flex flex-col border-l border-[#e7e4ef] bg-[#fbfaff] shadow-[-18px_0_60px_rgba(30,25,60,.13)] w-full sm:w-[420px]"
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


          {!conversationId &&
            <div className="mt-12 flex flex-col items-center">
              <h2 className="text-2xl ">Whats on your mind today?</h2>
              <PromptSection prompt={prompt} setPrompt={setPrompt} isSending={isSending} startNewMessage={startNewMessage} endMessage={endMessage} />
            </div>}
          {conversationId &&
          <>
            <div className="absolute bottom-4 left-[50%] translate-x-[-50%]">
              <PromptSection prompt={prompt} setPrompt={setPrompt} isSending={isSending} startNewMessage={startNewMessage} endMessage={endMessage} />
            </div>
           
            <DisplayMessages messages={messages} />
</>
          }

          <ChatbotSidebar setConversationId={setConversationId} conversationId={conversationId} />
        </section>
      )}
    </>,
    document.body,
  );
};
interface PromptSectionProps {
  prompt: string,
  isSending: boolean,
  startNewMessage: () => void,
  endMessage: () => void,
  setPrompt: (v: string) => void
}
const PromptSection = ({ prompt, isSending, startNewMessage, endMessage, setPrompt }: PromptSectionProps) => {
  return (
    <div className="flex flex-row mt-8 p-2 rounded-2xl bg-zinc-200 gap-2 items-center">
      <span className="hover:bg-zinc-400 rounded-full p-2"><Plus size={20} /></span>
      <input type="text" onChange={(e) => setPrompt(e.target.value)} placeholder="Search" value={prompt} className="outline-none w-70" />
      {!isSending && <span className="p-2 rounded-full bg-blue-500 text-white" onClick={startNewMessage}><ArrowUp size={18} /></span>}
      {isSending && (
        <button onClick={endMessage}>
          <span className="relative inline-flex items-center justify-center p-2 rounded-full bg-gray-500 text-white">
            <Loader2 size={24} className="animate-spin" />
            <Square
              size={10}
              className="absolute fill-white text-white"
            />
          </span>
        </button>
      )}
    </div>
  )
}

interface DisplayMessageProps {
  messages: Message[] | undefined;
}

interface GroupMessage {
  messageType: "user" | "assistant" | "agent";
  messages: Message[];
}

const DisplayMessages = ({ messages }: DisplayMessageProps) => {
  const [expandedGroups, setExpandedGroups] = useState<number[]>([]);
  const [expandedEvents, setExpandedEvents] = useState<string[]>([]);

  const toggleGroup = (index: number) => {
    setExpandedGroups((prev) =>
      prev.includes(index)
        ? prev.filter((i) => i !== index)
        : [...prev, index]
    );
  };

  const toggleEvent = (id: string) => {
    setExpandedEvents((prev) =>
      prev.includes(id)
        ? prev.filter((item) => item !== id)
        : [...prev, id]
    );
  };

  const groupMessages: GroupMessage[] = [];

  if (!messages || messages.length === 0) return null;

  messages.forEach((message) => {
    if (message.text && message.role === "user") {
      groupMessages.push({
        messageType: "user",
        messages: [message],
      });
    } else if (message.text && message.role === "assistant") {
      groupMessages.push({
        messageType: "assistant",
        messages: [message],
      });
    } else if (message.content) {
      const lastElement = groupMessages[groupMessages.length - 1];

      if (lastElement?.messageType === "agent") {
        lastElement.messages.push(message);
      } else {
        groupMessages.push({
          messageType: "agent",
          messages: [message],
        });
      }
    }
  });

  return (
    <div className="flex-1 space-y-6 overflow-y-auto px-4 py-6">
      {groupMessages.map((gM, index) => {
        if (gM.messageType === "user") {
          return (
            <div key={index} className="flex justify-end">
              <div className="max-w-[75%] rounded-2xl rounded-br-sm bg-blue-600 px-4 py-3 text-sm leading-relaxed text-white shadow-sm">
                {gM.messages[0].text}
              </div>
            </div>
          );
        }

        if (gM.messageType === "assistant") {
          return (
            <div key={index} className="flex justify-start">
              <div className="max-w-[85%] min-w-0 text-sm leading-7 text-zinc-800 dark:text-zinc-200">
                <MarkdownRenderer content={gM.messages[0].text} />
              </div>
            </div>
          );
        }

        if (gM.messageType === "agent") {
          const isExpanded = expandedGroups.includes(index);

          return (
            <div
              key={index}
              className="max-w-[85%] overflow-hidden rounded-xl border border-zinc-200 bg-zinc-50 dark:border-zinc-800 dark:bg-zinc-900"
            >
              {/* Group header */}
              <button
                onClick={() => toggleGroup(index)}
                className="flex w-full items-center gap-2 px-3 py-3 text-left transition-colors hover:bg-zinc-100 dark:hover:bg-zinc-800"
              >
                {isExpanded ? (
                  <ChevronDown size={16} className="text-zinc-500" />
                ) : (
                  <ChevronRight size={16} className="text-zinc-500" />
                )}

                <ActivityIcon size={15} className="text-blue-500" />

                <span className="text-xs font-medium text-zinc-700 dark:text-zinc-300">
                  Agent activity
                </span>

                <span className="ml-auto text-xs text-zinc-400">
                  {gM.messages.length} events
                </span>
              </button>

              {/* Activity messages */}
              {isExpanded && (
                <div className="space-y-1 border-t border-zinc-200 px-3 py-2 dark:border-zinc-800">
                  {gM.messages.map((message, i) => {
                    const eventId = `${index}-${i}`;
                    const isEventExpanded = expandedEvents.includes(eventId);

                    return (
                      <div key={eventId}>
                        <button
                          onClick={() => toggleEvent(eventId)}
                          className="flex w-full items-start gap-2 rounded-lg px-2 py-2 text-left text-sm text-zinc-600 transition-colors hover:bg-zinc-100 dark:text-zinc-400 dark:hover:bg-zinc-800"
                        >
                          {isEventExpanded ? (
                            <ChevronDown
                              size={15}
                              className="mt-0.5 shrink-0 text-zinc-400"
                            />
                          ) : (
                            <ChevronRight
                              size={15}
                              className="mt-0.5 shrink-0 text-zinc-400"
                            />
                          )}

                          <ArrowRightSquare
                            size={15}
                            className="mt-0.5 shrink-0 text-blue-500"
                          />

                          <span className="min-w-0 flex-1 truncate">
                            {message.content}
                          </span>
                        </button>

                        {isEventExpanded && (
                          <div className="ml-9 mb-2 whitespace-pre-wrap break-words rounded-lg bg-white p-3 text-xs leading-relaxed text-zinc-600 dark:bg-zinc-950 dark:text-zinc-400">
                            {message.content}
                          </div>
                        )}
                      </div>
                    );
                  })}
                </div>
              )}
            </div>
          );
        }

        return null;
      })}
    </div>
  );
};
