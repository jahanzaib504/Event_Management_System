-- SQL Server schema for persisted AI agent conversations and action audit records.
CREATE TABLE dbo.AgentConversations
(
    Id uniqueidentifier NOT NULL CONSTRAINT PK_AgentConversations PRIMARY KEY,
    UserId int NOT NULL,
    HistoryJson nvarchar(max) NOT NULL CONSTRAINT DF_AgentConversations_HistoryJson DEFAULT N'[]',
    ToolHistoryJson nvarchar(max) NOT NULL CONSTRAINT DF_AgentConversations_ToolHistoryJson DEFAULT N'[]',
    PendingActionJson nvarchar(max) NULL,
    CreatedAt datetime2 NOT NULL CONSTRAINT DF_AgentConversations_CreatedAt DEFAULT GETUTCDATE(),
    UpdatedAt datetime2 NOT NULL CONSTRAINT DF_AgentConversations_UpdatedAt DEFAULT GETUTCDATE(),
    CONSTRAINT FK_AgentConversations_Users FOREIGN KEY (UserId)
        REFERENCES dbo.Users(Id) ON DELETE CASCADE
);
GO

CREATE INDEX IX_AgentConversations_UserId_UpdatedAt
    ON dbo.AgentConversations(UserId, UpdatedAt);
GO

CREATE TABLE dbo.AgentActionAudits
(
    Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_AgentActionAudits PRIMARY KEY,
    ConversationId uniqueidentifier NOT NULL,
    UserId int NOT NULL,
    ToolName nvarchar(100) NOT NULL,
    Status nvarchar(32) NOT NULL,
    CreatedAt datetime2 NOT NULL CONSTRAINT DF_AgentActionAudits_CreatedAt DEFAULT GETUTCDATE(),
    CONSTRAINT FK_AgentActionAudits_AgentConversations FOREIGN KEY (ConversationId)
        REFERENCES dbo.AgentConversations(Id) ON DELETE CASCADE
);
GO

CREATE INDEX IX_AgentActionAudits_UserId_CreatedAt
    ON dbo.AgentActionAudits(UserId, CreatedAt);
GO
