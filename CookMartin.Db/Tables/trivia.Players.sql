CREATE TABLE [trivia].[Players]
(
    [PlayerId]    UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    [GameId]      INT              NOT NULL,
    [Name]        NVARCHAR(40)     NOT NULL,
    [Avatar]      NVARCHAR(40)     NOT NULL,
    [DeviceToken] UNIQUEIDENTIFIER NOT NULL,
    [IsRemoved]   BIT              NOT NULL DEFAULT 0,
    [JoinedDate]  DATETIME2        NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT [FK_Players_Games] FOREIGN KEY ([GameId]) REFERENCES [trivia].[Games]([GameId])
);

GO

CREATE UNIQUE NONCLUSTERED INDEX [UX_Players_GameName] ON [trivia].[Players] ([GameId], [Name]) WHERE [IsRemoved] = 0;
