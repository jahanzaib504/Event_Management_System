import { useUser } from "@/shared/store/userStore";
import {
  AlertCircle,
  Check,
  ChevronDown,
  Circle,
  LoaderCircle,
  MessageSquareText,
  Plus,
  Send,
  ShieldCheck,
  Sparkles,
  Wrench,
  X,
} from "lucide-react";
import { useEffect, useRef, useState, type FormEvent } from "react";
import { createPortal } from "react-dom";
import {
  streamAgentMessage,
  type AgentActivityEvent,
} from "@/services/intelligenceService";

type ChatMessage = {
  id: string;
  role: "user" | "assistant";
  content: string;
  activities: AgentActivityEvent[];
  status: "idle" | "running" | "waiting" | "completed" | "failed";
};

type StoredConversation = {
  conversationId: string;
  messages: ChatMessage[];
};

function newConversationId() {
  return crypto.randomUUID();
}

function storageKey(userId: number) {
  return `gatherly-agent-conversation:${userId}`;
}

function isStoredActivity(value: unknown): value is AgentActivityEvent {
  if (typeof value !== "object" || value === null) return false;
  const activity = value as Record<string, unknown>;
  return typeof activity.conversationId === "string" &&
    (activity.type === "thinking" ||
      activity.type === "tool_started" ||
      activity.type === "tool_completed" ||
      activity.type === "tool_failed" ||
      activity.type === "awaiting_input" ||
      activity.type === "awaiting_confirmation" ||
      activity.type === "response" ||
      activity.type === "error" ||
      activity.type === "completed") &&
    typeof activity.message === "string" &&
    (activity.status === "running" ||
      activity.status === "streaming" ||
      activity.status === "waiting" ||
      activity.status === "completed" ||
      activity.status === "failed") &&
    typeof activity.timestamp === "string";
}

function isStoredMessage(value: unknown): value is ChatMessage {
  if (typeof value !== "object" || value === null) return false;
  const message = value as Record<string, unknown>;
  return typeof message.id === "string" &&
    (message.role === "user" || message.role === "assistant") &&
    typeof message.content === "string" &&
    (message.status === "idle" ||
      message.status === "running" ||
      message.status === "waiting" ||
      message.status === "completed" ||
      message.status === "failed") &&
    Array.isArray(message.activities) &&
    message.activities.every(isStoredActivity);
}

function readStoredConversation(userId: number): StoredConversation {
  const fallback = { conversationId: newConversationId(), messages: [] };
  try {
    const stored = sessionStorage.getItem(storageKey(userId));
    if (!stored) return fallback;

    const parsed: unknown = JSON.parse(stored);
    if (typeof parsed !== "object" || parsed === null) return fallback;
    const conversation = parsed as Record<string, unknown>;
    const storedConversationId = conversation.conversationId;
    if (typeof storedConversationId !== "string" || !Array.isArray(conversation.messages)) {
      return fallback;
    }

    const messages = conversation.messages.filter(isStoredMessage).map((message) => {
      if (message.status !== "running") return message;
      const interruption =
        "The connection was interrupted while the assistant was working. Check the result before retrying.";
      return {
        ...message,
        content: message.content ? `${message.content}\n\n${interruption}` : interruption,
        status: "failed" as const,
        activities: [
          ...message.activities,
          {
            conversationId: storedConversationId,
            type: "error" as const,
            message: interruption,
            status: "failed" as const,
            timestamp: new Date().toISOString(),
          },
        ],
      };
    });

    return {
      conversationId: storedConversationId,
      messages,
    };
  } catch (error) {
    console.warn("Could not restore the assistant conversation from this tab.", error);
    return fallback;
  }
}

function writeStoredConversation(userId: number, conversation: StoredConversation) {
  try {
    sessionStorage.setItem(storageKey(userId), JSON.stringify(conversation));
  } catch (error) {
    console.warn("Could not save the assistant conversation in this tab.", error);
  }
}

function activityIcon(activity: AgentActivityEvent) {
  if (activity.status === "running") return <LoaderCircle className="animate-spin" size={14} />;
  if (activity.status === "failed") return <AlertCircle size={14} />;
  if (activity.status === "completed") return <Check size={14} />;
  return <Circle size={14} />;
}

function ActivityDetails({ message }: { message: ChatMessage }) {
  const [isOpen, setIsOpen] = useState(message.status !== "completed");

  return (
    <details
      className="w-full overflow-hidden rounded-2xl border border-[#e9e5f1] bg-white shadow-[0_3px_10px_rgba(44,37,77,.04)]"
      open={isOpen}
      onToggle={(event) => setIsOpen(event.currentTarget.open)}
    >
      <summary className="flex cursor-pointer list-none items-center gap-2 px-3.5 py-2.5 text-[11px] font-semibold text-[#615a7c]">
        {message.status === "running"
          ? <LoaderCircle size={14} className="animate-spin text-[#7565c8]" />
          : message.status === "failed"
            ? <AlertCircle size={14} className="text-[#c34c5b]" />
            : <Wrench size={14} className="text-[#7565c8]" />}
        <span className="flex-1">
          {message.status === "running" ? "Working on your request" :
            message.status === "waiting" ? "Waiting for your input" :
              message.status === "failed" ? "Task needs attention" : "Task activity"}
        </span>
        <ChevronDown size={14} />
      </summary>
      <div className="space-y-2 border-t border-[#f0edf5] px-3.5 py-3">
        {message.activities
          .filter((activity) => activity.type !== "response" && activity.type !== "completed")
          .map((activity, index) => (
            <div
              className={`flex items-start gap-2 text-[11px] leading-4 ${
                activity.status === "failed" ? "text-[#b04452]" : "text-[#77738a]"
              }`}
              key={`${message.id}-${index}`}
            >
              <span className="mt-0.5 shrink-0">{activityIcon(activity)}</span>
              <span>{activity.message}</span>
            </div>
          ))}
      </div>
    </details>
  );
}

export const ChatbotSection = () => {
  const user = useUser((state) => state.user);
  const userId = user?.id;
  const [isOpen, setIsOpen] = useState(false);
  const [draft, setDraft] = useState("");
  const [isSending, setIsSending] = useState(false);
  const [initialConversation] = useState(() => user
    ? readStoredConversation(user.id)
    : { conversationId: newConversationId(), messages: [] });
  const [conversationId, setConversationId] = useState(initialConversation.conversationId);
  const [messages, setMessages] = useState(initialConversation.messages);
  const bottomRef = useRef<HTMLDivElement>(null);
  const inputRef = useRef<HTMLTextAreaElement>(null);
  const activeRequestRef = useRef<AbortController | null>(null);

  useEffect(() => {
    return () => activeRequestRef.current?.abort();
  }, []);

  useEffect(() => {
    if (userId === undefined) return;
    writeStoredConversation(userId, { conversationId, messages });
  }, [conversationId, messages, userId]);

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: "smooth" });
  }, [messages]);

  useEffect(() => {
    if (isOpen) inputRef.current?.focus();
  }, [isOpen]);

  if (!user) return null;

  const updateAssistantMessage = (
    messageId: string,
    update: (message: ChatMessage) => ChatMessage,
  ) => {
    setMessages((current) =>
      current.map((message) => message.id === messageId ? update(message) : message),
    );
  };

  const submitMessage = async (text = draft) => {
    const message = text.trim();
    if (!message || isSending) return;
    const activeConversationId = conversationId;
    const controller = new AbortController();
    activeRequestRef.current = controller;

    const userMessage: ChatMessage = {
      id: crypto.randomUUID(),
      role: "user",
      content: message,
      activities: [],
      status: "completed",
    };
    const assistantId = crypto.randomUUID();
    setMessages((current) => [
      ...current,
      userMessage,
      { id: assistantId, role: "assistant", content: "", activities: [], status: "running" },
    ]);
    setDraft("");
    setIsSending(true);

    try {
      await streamAgentMessage(message, activeConversationId, (event) => {
        if (event.conversationId !== activeConversationId) {
          setConversationId(event.conversationId);
        }

        updateAssistantMessage(assistantId, (assistant) => {
          const activities = event.type === "response" && event.metadata?.append
            ? assistant.activities
            : [...assistant.activities, event];
          let content = assistant.content;
          let status = assistant.status;

          if (event.type === "tool_started" || event.type === "tool_failed") {
            content = "";
            status = "running";
          } else if (event.type === "response" && event.metadata?.append) {
            content += event.message;
            status = "running";
          } else if (
            event.type === "response" ||
            event.type === "awaiting_input" ||
            event.type === "awaiting_confirmation" ||
            event.type === "error"
          ) {
            content = event.message;
            status = event.status === "failed" ? "failed" :
              event.status === "waiting" ? "waiting" : "completed";
          } else if (event.type === "completed") {
            status = event.status === "failed" ? "failed" : "completed";
          }

          return { ...assistant, activities, content, status };
        });
      }, controller.signal);
    } catch (error) {
      if (controller.signal.aborted) return;
      const message = error instanceof Error
        ? error.message
        : "The assistant connection was interrupted. Please try again.";
      updateAssistantMessage(assistantId, (assistant) => ({
        ...assistant,
        content: message,
        status: "failed",
        activities: [
          ...assistant.activities,
          {
            conversationId,
            type: "error",
            message,
            status: "failed",
            timestamp: new Date().toISOString(),
          },
        ],
      }));
    } finally {
      if (activeRequestRef.current === controller) {
        activeRequestRef.current = null;
        setIsSending(false);
      }
    }
  };

  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    void submitMessage();
  };

  const startNewConversation = () => {
    if (isSending) return;
    const id = newConversationId();
    setConversationId(id);
    setMessages([]);
    setDraft("");
  };

  const confirmationPending = messages.at(-1)?.status === "waiting" &&
    messages.at(-1)?.activities.some((activity) => activity.type === "awaiting_confirmation");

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

          <div className="flex-1 space-y-4 overflow-y-auto px-4 py-5">
            {messages.length === 0 ? (
              <div className="flex min-h-full flex-col items-center justify-center px-5 pb-12 text-center">
                <span className="mb-4 grid size-14 place-items-center rounded-[20px] bg-[#eeeaff] text-[#695ab9]">
                  <MessageSquareText size={23} />
                </span>
                <h3 className="m-0 text-[16px] font-bold text-[#29263d]">What can I help you with?</h3>
                <p className="mb-5 mt-2 max-w-[270px] text-[12px] leading-5 text-[#817d91]">
                  Ask about your events, tickets, or registrations. I can take actions you’re allowed to perform.
                </p>
                <div className="flex flex-wrap justify-center gap-2">
                  {["Show my events", "Create an event", "My registrations"].map((suggestion) => (
                    <button
                      type="button"
                      key={suggestion}
                      onClick={() => void submitMessage(suggestion)}
                      className="rounded-full border border-[#e6e2f0] bg-white px-3 py-2 text-[11px] font-medium text-[#5e567e] transition hover:border-[#c9c1e8] hover:bg-[#f7f5fc]"
                    >
                      {suggestion}
                    </button>
                  ))}
                </div>
              </div>
            ) : messages.map((message) => (
              <article
                key={message.id}
                className={`flex ${message.role === "user" ? "justify-end" : "justify-start"}`}
              >
                <div className={`max-w-[92%] ${message.role === "user" ? "items-end" : "items-start"} flex flex-col gap-2`}>
                  {message.role === "assistant" && message.activities.length > 0 && (
                    <ActivityDetails message={message} />
                  )}

                  {message.content && (
                    <div className={`whitespace-pre-wrap rounded-[18px] px-4 py-3 text-[13px] leading-[1.55] ${
                      message.role === "user"
                        ? "rounded-br-md bg-[#41377f] text-white"
                        : message.status === "failed"
                          ? "rounded-bl-md border border-[#f0d7db] bg-[#fff8f8] text-[#812f3b]"
                          : "rounded-bl-md border border-[#ebe8f1] bg-white text-[#353247] shadow-[0_3px_10px_rgba(44,37,77,.04)]"
                    }`}>
                      {message.content}
                    </div>
                  )}

                  {message.role === "assistant" && message.status === "running" && !message.content && (
                    <div className="flex items-center gap-2 rounded-[18px] rounded-bl-md border border-[#ebe8f1] bg-white px-4 py-3 text-[12px] text-[#77738a]">
                      <LoaderCircle size={14} className="animate-spin text-[#7565c8]" />
                      Gathering the details…
                    </div>
                  )}
                  {message.role === "assistant" && message.status === "waiting" && confirmationPending && (
                    <div className="flex gap-2">
                      <button
                        type="button"
                        onClick={() => void submitMessage("yes")}
                        disabled={isSending}
                        className="rounded-full bg-[#41377f] px-4 py-2 text-[11px] font-semibold text-white transition hover:bg-[#302866] disabled:opacity-50"
                      >
                        Confirm
                      </button>
                      <button
                        type="button"
                        onClick={() => void submitMessage("no")}
                        disabled={isSending}
                        className="rounded-full border border-[#e5e1ed] bg-white px-4 py-2 text-[11px] font-semibold text-[#615a7c] transition hover:bg-[#f6f4fa] disabled:opacity-50"
                      >
                        Cancel
                      </button>
                    </div>
                  )}
                </div>
              </article>
            ))}
            <div ref={bottomRef} />
          </div>

          <form onSubmit={handleSubmit} className="border-t border-[#ebe8f1] bg-white p-4">
            <div className="flex items-end gap-2 rounded-[18px] border border-[#e5e1ed] bg-[#fbfaff] p-2 transition focus-within:border-[#a89ed9] focus-within:ring-2 focus-within:ring-[#8c7bdd]/10">
              <textarea
                ref={inputRef}
                value={draft}
                onChange={(event) => setDraft(event.target.value)}
                onKeyDown={(event) => {
                  if (event.key === "Enter" && !event.shiftKey) {
                    event.preventDefault();
                    void submitMessage();
                  }
                }}
                placeholder={confirmationPending ? "Reply yes or no…" : "Message Gatherly…"}
                rows={1}
                maxLength={4000}
                disabled={isSending}
                aria-label="Message the assistant"
                className="max-h-28 min-h-9 flex-1 resize-y bg-transparent px-2 py-2 text-[13px] leading-5 text-[#343147] outline-none placeholder:text-[#aaa6b5] disabled:opacity-60"
              />
              <button
                type="submit"
                disabled={!draft.trim() || isSending}
                aria-label="Send message"
                className="grid size-9 shrink-0 place-items-center rounded-xl bg-[#41377f] text-white transition hover:bg-[#302866] disabled:cursor-not-allowed disabled:opacity-40"
              >
                {isSending
                  ? <LoaderCircle size={16} className="animate-spin" />
                  : <Send size={15} />}
              </button>
            </div>
            <p className="mb-0 mt-2 text-center text-[10px] text-[#aaa6b5]">
              The assistant may make mistakes. Review important changes before confirming.
            </p>
          </form>
        </section>
      )}
    </>,
    document.body,
  );
};
