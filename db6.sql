
BEGIN TRY
    BEGIN TRANSACTION;

    DROP TABLE IF EXISTS AgentActionAudits;
    DROP TABLE IF EXISTS AgentConversations;

    DROP TABLE IF EXISTS ConversationMessages;
    DROP TABLE IF EXISTS Conversations;

    CREATE TABLE Conversations
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        UserId INT NOT NULL,
        Title VARCHAR(100) NOT NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        IsDeleted BIT NOT NULL DEFAULT 0,
        DeletedAt DATETIME2 NULL,

        CONSTRAINT FK_Conversation_User
            FOREIGN KEY (UserId) REFERENCES Users(Id)
    );

    CREATE TABLE ConversationMessages
    (
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        ConversationId INT NOT NULL,
        Role VARCHAR(50) NOT NULL,
        Seq INT NOT NULL,
        Content NVARCHAR(MAX) NOT NULL,
        Text NVARCHAR(MAX) NULL,
        CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),

        CONSTRAINT FK_ConversationMessage_Conversation
            FOREIGN KEY (ConversationId)
            REFERENCES Conversations(Id),

        CONSTRAINT UQ_ConversationMessage_Seq
            UNIQUE (ConversationId, Seq)
    );

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
