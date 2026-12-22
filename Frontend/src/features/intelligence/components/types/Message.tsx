export interface Message{
    id?: number,
    conversationId?: number,
    text: string,
    content: string,
    role: string,
    seq?: number
}