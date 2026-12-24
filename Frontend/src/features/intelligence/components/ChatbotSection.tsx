
import {
  Activity as ActivityIcon,
  ArrowRightSquare,
  ArrowUp,
  CheckCircle2,
  ChevronDown,
  ChevronRight,
  Loader2,
  Plus,
  ShieldCheck,
  SidebarIcon,
  Sparkles,
  Square,
  X,
  AlertCircle,
} from "lucide-react";

import {
  useCallback,
  useRef,
  useState,
  type FormEvent,
} from "react";

import { createPortal } from "react-dom";
import {
  getConversations,
  getMessages,
  streamAgentMessage,
  type AgentActivityEvent,
} from "@/services/intelligenceService";

import {
  useQuery,
  useQueryClient,
} from "@tanstack/react-query";

import type { Conversation } from "@/shared/types/IntelligenceTypes";
import type { Message } from "./types/Message";
import { MarkdownRenderer } from "@/shared/components/MarkdownRenderer";

// --------------------------------------------------
// Sidebar
// --------------------------------------------------

interface ChatbotSidebarProps {
  setConversationId: (id: number | undefined) => void;
  conversationId?: number;
}

const ChatbotSidebar = ({
  setConversationId,
  conversationId,
}: ChatbotSidebarProps) => {
  const [open, setOpen] = useState(false);

  const { data: conversations, isPending, isError } =
    useQuery<Conversation[]>({
      queryFn: () =>
        getConversations({
          page: 1,
          pageSize: 10,
          search: "",
        }),
      queryKey: ["conversations"],
    });

  if (!open) {
    return (
      <button
        type="button"
        className="absolute left-3 top-3 z-20 rounded-full p-1 hover:bg-gray-300"
        onClick={() => setOpen(true)}
      >
        <SidebarIcon size={18} />
      </button>
    );
  }

  return (
    <div className="absolute inset-y-0 left-0 z-30 w-56 bg-white shadow-lg">
      <div className="mt-5 flex items-center justify-around">
        <h2 className="text-lg font-bold">Gatherly</h2>

        <button onClick={() => setOpen(false)}>
          <SidebarIcon size={18} />
        </button>
      </div>

      <div className="mt-5 text-center">
        <button
          className="w-4/5 rounded-lg bg-zinc-200 p-2 text-sm"
          onClick={() => setConversationId(undefined)}
        >
          + New conversation
        </button>
      </div>

      <div className="mt-5 flex flex-col">
        {isPending && (
          <Loader2 className="mx-auto animate-spin" size={18} />
        )}

        {isError && (
          <p className="p-3 text-sm text-red-500">
            Failed to load conversations.
          </p>
        )}

        {conversations?.map((conversation) => (
          <button
            key={conversation.id}
            onClick={() => setConversationId(conversation.id)}
            className={`truncate p-3 text-left text-sm hover:bg-zinc-200 ${
              conversation.id === conversationId
                ? "bg-zinc-200"
                : ""
            }`}
          >
            {conversation.title}
          </button>
        ))}
      </div>
    </div>
  );
};

// --------------------------------------------------
// Main Chatbot
// --------------------------------------------------

export const ChatbotSection = () => {
  const queryClient = useQueryClient();

  const [conversationId, setConversationId] =
    useState<number | undefined>();

  const [isOpen, setIsOpen] = useState(false);
  const [prompt, setPrompt] = useState("");
  const [isSending, setSending] = useState(false);

  // Current interaction state
  const [currentUserMessage, setCurrentUserMessage] =
    useState("");

  const [events, setEvents] =
    useState<AgentActivityEvent[]>([]);

  const [assistantDraft, setAssistantDraft] =
    useState("");

  // Keep the active request controller between renders.
  const controllerRef = useRef<AbortController | null>(null);

  // Keep the latest conversation ID available to async callbacks.
  const conversationIdRef = useRef<number | undefined>(undefined);

  const handleConversationChange = (id: number | undefined) => {
    if (isSending) return;

    setConversationId(id);
    conversationIdRef.current = id;

    setCurrentUserMessage("");
    setEvents([]);
    setAssistantDraft("");
  };

  // Process every event received from the streaming API.
  const onEvent = useCallback((event: AgentActivityEvent) => {
    setConversationId(event.conversationId);
    conversationIdRef.current = event.conversationId;

    const metadata = event.metadata;

    // Assistant response streaming
    if (
      metadata?.append ||
      metadata?.replace ||
      metadata?.resetDraft
    ) {
      setAssistantDraft((previous) => {
        let next = previous;

        if (metadata.resetDraft) {
          next = "";
        }

        if (metadata.replace) {
          next = event.message;
        } else if (metadata.append) {
          next += event.message;
        }

        return next;
      });

      return;
    }

    // Regular agent activity
    setEvents((previous) => [...previous, event]);
  }, []);

  const startNewMessage = async () => {
    const message = prompt.trim();

    if (!message || isSending) return;

    const controller = new AbortController();
    controllerRef.current = controller;

    // Show the user message immediately.
    setCurrentUserMessage(message);

    // Reset the previous live interaction.
    setEvents([]);
    setAssistantDraft("");
    setPrompt("");
    setSending(true);

    try {
      await streamAgentMessage(
        message,
        conversationIdRef.current,
        onEvent,
        controller.signal
      );
    } catch (error) {
      if (
        !(error instanceof DOMException &&
          error.name === "AbortError")
      ) {
        console.error("Agent streaming failed:", error);
      }
    } finally {
      setSending(false);
      controllerRef.current = null;

      // Refresh persisted messages after the stream ends.
      const activeId = conversationIdRef.current;

      if (activeId !== undefined) {
        await queryClient.invalidateQueries({
          queryKey: ["messages", activeId],
        });
      }

      // The database now owns the completed conversation.
      setCurrentUserMessage("");
      setEvents([]);
      setAssistantDraft("");
    }
  };

  const endMessage = () => {
    controllerRef.current?.abort();
  };

  const handleNewConversation = () => {
    if (isSending) return;

    setConversationId(undefined);
    conversationIdRef.current = undefined;

    setCurrentUserMessage("");
    setEvents([]);
    setAssistantDraft("");
    setPrompt("");
  };

  const hasConversation =
    conversationId !== undefined || currentUserMessage !== "";

  return createPortal(
    <>
      {!isOpen && (
        <button
          type="button"
          onClick={() => setIsOpen(true)}
          className="fixed bottom-6 right-6 z-40 flex size-14 items-center justify-center rounded-full bg-[#362d72] text-white shadow-lg"
          aria-label="Open Gatherly assistant"
        >
          <Sparkles size={21} />
        </button>
      )}

      {isOpen && (
        <section
          className="fixed inset-y-0 right-0 z-50 flex w-full flex-col border-l bg-[#fbfaff] shadow-xl sm:w-[420px]"
          aria-label="Gatherly AI assistant"
        >
          {/* Header */}
          <header className="flex items-center justify-between border-b bg-white px-5 py-4">
            <div className="flex items-center gap-3">
              <span className="grid size-10 place-items-center rounded-xl bg-[#eeeaff] text-[#6253b6]">
                <Sparkles size={19} />
              </span>

              <div>
                <h2 className="text-[15px] font-bold">
                  Gatherly assistant
                </h2>
                <p className="text-[11px] text-gray-500">
                  Ready to help with your events
                </p>
              </div>
            </div>

            <div className="flex items-center gap-2">
              <button
                disabled={isSending}
                onClick={handleNewConversation}
                title="New conversation"
                className="rounded-lg p-2 hover:bg-zinc-100 disabled:opacity-40"
              >
                <Plus size={18} />
              </button>

              <button
                onClick={() => setIsOpen(false)}
                className="rounded-lg p-2 hover:bg-zinc-100"
              >
                <X size={18} />
              </button>
            </div>
          </header>

          <div className="flex items-center gap-2 border-b bg-[#f7f5fc] px-5 py-2.5 text-[11px] text-gray-500">
            <ShieldCheck size={14} />
            Actions follow your account permissions
          </div>

          {/* Conversation */}
          {!hasConversation && (
            <div className="flex flex-1 flex-col items-center justify-center">
              <h2 className="text-xl font-semibold">
                What's on your mind today?
              </h2>
            </div>
          )}

          {hasConversation && (
            <DisplayMessages
              conversationId={conversationId}
              currentUserMessage={currentUserMessage}
              events={events}
              assistantDraft={assistantDraft}
              isSending={isSending}
            />
          )}

          {/* Prompt stays at the bottom */}
          <div className="border-t bg-white p-3">
            <PromptSection
              prompt={prompt}
              setPrompt={setPrompt}
              isSending={isSending}
              startNewMessage={startNewMessage}
              endMessage={endMessage}
            />
          </div>

          <ChatbotSidebar
            setConversationId={handleConversationChange}
            conversationId={conversationId}
          />
        </section>
      )}
    </>,
    document.body
  );
};

// --------------------------------------------------
// Prompt
// --------------------------------------------------

interface PromptSectionProps {
  prompt: string;
  isSending: boolean;
  startNewMessage: () => void;
  endMessage: () => void;
  setPrompt: (value: string) => void;
}

const PromptSection = ({
  prompt,
  isSending,
  startNewMessage,
  endMessage,
  setPrompt,
}: PromptSectionProps) => {
  const handleSubmit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();

    if (!isSending) {
      startNewMessage();
    }
  };

  return (
    <form
      onSubmit={handleSubmit}
      className="flex items-center gap-2 rounded-2xl bg-zinc-100 p-2"
    >
      <input
        type="text"
        value={prompt}
        onChange={(e) => setPrompt(e.target.value)}
        placeholder="Ask Gatherly..."
        disabled={isSending}
        className="min-w-0 flex-1 bg-transparent p-2 text-sm outline-none"
      />

      {isSending ? (
        <button
          type="button"
          onClick={endMessage}
          className="relative rounded-full bg-gray-500 p-2 text-white"
          title="Stop generating"
        >
          <Loader2 size={22} className="animate-spin" />
          <Square
            size={9}
            className="absolute left-[15px] top-[15px] fill-white"
          />
        </button>
      ) : (
        <button
          type="submit"
          disabled={!prompt.trim()}
          className="rounded-full bg-blue-600 p-2 text-white disabled:opacity-40"
        >
          <ArrowUp size={20} />
        </button>
      )}
    </form>
  );
};

// --------------------------------------------------
// Display Messages
// --------------------------------------------------

interface DisplayMessageProps {
  conversationId?: number;
  currentUserMessage: string;
  events: AgentActivityEvent[];
  assistantDraft: string;
  isSending: boolean;
}

interface GroupMessage {
  messageType: "user" | "assistant" | "agent";
  messages: Message[];
}

const DisplayMessages = ({
  conversationId,
  currentUserMessage,
  events,
  assistantDraft,
  isSending,
}: DisplayMessageProps) => {
  const {
    data: messages,
    isPending,
    isError,
  } = useQuery<Message[]>({
    queryFn: () => getMessages(conversationId!),
    queryKey: ["messages", conversationId],
    enabled: conversationId !== undefined,
  });

  const groupMessages: GroupMessage[] = [];

  // Group historical messages.
  messages?.forEach((message) => {
    if (
      message.text &&
      (message.role === "user" ||
        message.role === "assistant")
    ) {
      groupMessages.push({
        messageType: message.role,
        messages: [message],
      });
    } else if (message.content) {
      const last = groupMessages[groupMessages.length - 1];

      if (last?.messageType === "agent") {
        last.messages.push(message);
      } else {
        groupMessages.push({
          messageType: "agent",
          messages: [message],
        });
      }
    }
  });

  if (isPending && conversationId !== undefined) {
    // Keep the live turn visible even while history loads.
  }

  return (
    <div className="min-h-0 flex-1 space-y-6 overflow-y-auto px-4 py-6">
      {isError && (
        <p className="text-sm text-red-500">
          Could not load conversation history.
        </p>
      )}

      {/* Historical conversation */}
      {groupMessages.map((group, index) => {
        if (group.messageType === "user") {
          return (
            <UserMessage
              key={index}
              text={group.messages[0].text}
            />
          );
        }

        if (group.messageType === "assistant") {
          return (
            <AssistantMessage
              key={index}
              text={group.messages[0].text}
            />
          );
        }

        return (
          <AgentActivity
            key={index}
            events={group.messages.map((message) => ({
              message: message.content ?? "",
            }))}
            defaultExpanded={false}
          />
        );
      })}

      {/* Current live interaction */}
      {currentUserMessage && (
        <div className="space-y-5">
          <UserMessage text={currentUserMessage} />

          {events.length > 0 && (
            <AgentActivity
              events={events}
              defaultExpanded={true}
              isSending={isSending}
            />
          )}

          {assistantDraft && (
            <AssistantMessage text={assistantDraft} />
          )}

          {isSending &&
            events.length === 0 &&
            !assistantDraft && (
              <div className="flex items-center gap-2 text-sm text-gray-500">
                <Loader2 size={16} className="animate-spin" />
                Gatherly is thinking...
              </div>
            )}
        </div>
      )}
    </div>
  );
};

// --------------------------------------------------
// Individual Message Components
// --------------------------------------------------

const UserMessage = ({ text }: { text: string }) => (
  <div className="flex justify-end">
    <div className="max-w-[85%] rounded-2xl rounded-br-sm bg-blue-600 px-4 py-3 text-sm leading-relaxed text-white">
      {text}
    </div>
  </div>
);

const AssistantMessage = ({ text }: { text: string }) => (
  <div className="flex justify-start">
    <div className="max-w-[90%] min-w-0 text-sm leading-7 text-zinc-800 dark:text-zinc-200">
      <MarkdownRenderer content={text} />
    </div>
  </div>
);

// --------------------------------------------------
// Agent Activity
// --------------------------------------------------

interface ActivityItem {
  message: string;
  status?: string;
}

interface AgentActivityProps {
  events: ActivityItem[];
  defaultExpanded?: boolean;
  isSending?: boolean;
}

const AgentActivity = ({
  events,
  defaultExpanded = false,
  isSending = false,
}: AgentActivityProps) => {
  const [expanded, setExpanded] = useState(defaultExpanded);
  const [expandedEvents, setExpandedEvents] = useState<number[]>([]);

  const toggleEvent = (index: number) => {
    setExpandedEvents((previous) =>
      previous.includes(index)
        ? previous.filter((i) => i !== index)
        : [...previous, index]
    );
  };

  return (
    <div className="max-w-[90%] overflow-hidden rounded-xl border border-zinc-200 bg-zinc-50 dark:border-zinc-800 dark:bg-zinc-900">
      <button
        onClick={() => setExpanded((previous) => !previous)}
        className="flex w-full items-center gap-2 px-3 py-3 text-left hover:bg-zinc-100 dark:hover:bg-zinc-800"
      >
        {expanded ? (
          <ChevronDown size={16} />
        ) : (
          <ChevronRight size={16} />
        )}

        <ActivityIcon size={15} className="text-blue-500" />

        <span className="text-xs font-medium">
          Agent activity
        </span>

        <span className="ml-auto text-xs text-zinc-400">
          {events.length} events
        </span>
      </button>

      {expanded && (
        <div className="space-y-1 border-t border-zinc-200 px-3 py-2 dark:border-zinc-800">
          {events.map((event, index) => {
            const isEventExpanded =
              expandedEvents.includes(index);

            return (
              <div key={index}>
                <button
                  onClick={() => toggleEvent(index)}
                  className="flex w-full items-start gap-2 rounded-lg px-2 py-2 text-left text-sm text-zinc-600 hover:bg-zinc-100 dark:text-zinc-400 dark:hover:bg-zinc-800"
                >
                  {isEventExpanded ? (
                    <ChevronDown size={15} className="mt-0.5 shrink-0" />
                  ) : (
                    <ChevronRight size={15} className="mt-0.5 shrink-0" />
                  )}

                  <ArrowRightSquare
                    size={15}
                    className="mt-0.5 shrink-0 text-blue-500"
                  />

                  <span className="min-w-0 flex-1 break-words">
                    {event.message}
                  </span>
                </button>

                {isEventExpanded && (
                  <div className="ml-9 mb-2 whitespace-pre-wrap break-words rounded-lg bg-white p-3 text-xs dark:bg-zinc-950">
                    {event.message}
                  </div>
                )}
              </div>
            );
          })}
        </div>
      )}

      {isSending && (
        <div className="flex items-center gap-2 border-t px-3 py-2 text-xs text-gray-500">
          <Loader2 size={13} className="animate-spin" />
          Working...
        </div>
      )}
    </div>
  );
};
