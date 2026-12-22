import api from "@/api";
import type { Message } from "@/features/intelligence/components/types/Message";
import type { ApiResponse } from "@/shared/types/ApiResponse";
import type { Conversation } from "@/shared/types/IntelligenceTypes";

export type AgentActivityType =
  | "thinking"
  | "tool_started"
  | "tool_completed"
  | "tool_failed"
  | "awaiting_input"
  | "awaiting_confirmation"
  | "response"
  | "error"
  | "completed";

export interface AgentActivityEvent {
  conversationId: number;
  type: AgentActivityType;
  message: string;
  status: "running" | "streaming" | "waiting" | "completed" | "failed";
  timestamp: string;
  toolName?: string | null;
  metadata?: {
    append?: boolean;
    replace?: boolean;
    resetDraft?: boolean;
  } | null;
}

interface AgentChatRequest {
  message: string;
  conversationId?: number;
}

function getErrorMessage(data: unknown, fallback: string): string {
  if (typeof data === "object" && data !== null && "message" in data) {
    const message = (data as { message?: unknown }).message;
    if (typeof message === "string" && message.trim()) return message;
  }
  return fallback;
}

function parseEvent(payload: string): AgentActivityEvent {
  const parsed: unknown = JSON.parse(payload);
  if (
    typeof parsed !== "object" ||
    parsed === null ||
    !("type" in parsed) ||
    !("message" in parsed) ||
    !("status" in parsed) ||
    !("conversationId" in parsed)
  ) {
    throw new Error("The agent returned an invalid activity event.");
  }
  return parsed as AgentActivityEvent;
}

export async function streamAgentMessage(
  message: string,
  conversationId: number | undefined,
  onEvent: (event: AgentActivityEvent) => void,
  signal?: AbortSignal,
): Promise<void> {
  const baseUrl = api.defaults.baseURL ?? "http://localhost:5330/api";
  const token = localStorage.getItem("token");
  if (!token) throw new Error("Please sign in again to use the assistant.");

  const response = await fetch(`${baseUrl.replace(/\/$/, "")}/intelligence/response`, {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
      Authorization: `Bearer ${token}`,
    },
    body: JSON.stringify({ message, conversationId } satisfies AgentChatRequest),
    signal,
  });

  if (!response.ok) {
    if (response.status === 401) { // If you user is unauthorized then remove user data
      localStorage.removeItem("token");
      localStorage.removeItem("expiresAt");
      localStorage.removeItem("permissions");
      window.dispatchEvent(new Event("auth:expired"));
    }

    let data: unknown;
    try {
      data = await response.json();
    } catch {
      data = null;
    }
    throw new Error(getErrorMessage(data, "The assistant request could not be completed."));
  }

  if (!response.body) throw new Error("The assistant stream is unavailable.");

  const reader = response.body.getReader();
  const decoder = new TextDecoder("utf-8");
  let buffer = "";
  let terminalEvent = false;

  const dispatchFrame = (frame: string) => {
    const data = frame
      .split(/\r?\n/)
      .filter((line) => line.startsWith("data:"))
      .map((line) => line.slice(5).trimStart())
      .join("\n");
    if (!data) return;
    const event = parseEvent(data);
    onEvent(event);
    if (
      event.type === "completed" ||
      event.type === "awaiting_input" ||
      event.type === "awaiting_confirmation"
    ) terminalEvent = true;
  };

  try {
    while (true) {
      const { done, value } = await reader.read();
      buffer += decoder.decode(value, { stream: !done });

      let frameEnd = buffer.search(/\r?\n\r?\n/);
      while (frameEnd >= 0) {
        const frame = buffer.slice(0, frameEnd);
        const separator = buffer.slice(frameEnd).match(/^\r?\n\r?\n/)?.[0].length ?? 2;
        buffer = buffer.slice(frameEnd + separator);
        dispatchFrame(frame);
        frameEnd = buffer.search(/\r?\n\r?\n/);
      }

      if (done) break;
    }

    if (buffer.trim()) dispatchFrame(buffer);
    if (!terminalEvent && !signal?.aborted) {
      throw new Error("The connection ended before the assistant finished. Your conversation is saved; please try again.");
    }
  } finally {
    reader.releaseLock();
  }
}

export interface PagedConversationRequest{
  search: string,
  page: number,
  pageSize: number
}

export const getConversations = async (payload: PagedConversationRequest): Promise<Conversation[]>=>{
  return (await api.get<ApiResponse<Conversation[]>>("/intelligence/conversations", {params: payload})).data.data;
}

export const getMessages = async (id:number): Promise<Message[]>=>{
  return (await api.get<ApiResponse<Message[]>>(`/intelligence/conversations/${id}/messages`)).data.data;
}