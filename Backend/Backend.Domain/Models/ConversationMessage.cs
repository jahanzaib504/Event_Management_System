using System;
using System.Collections.Generic;

namespace Backend.Domain.Models;

public partial class ConversationMessage
{
    public long Id { get; set; }

    public int ConversationId { get; set; }

    public string Role { get; set; } = null!;

    public int Seq { get; set; }

    public string Content { get; set; } = null!;

    public string? Text { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Conversation Conversation { get; set; } = null!;
}
