CREATE TABLE [trivia].[RoundLocks]
(
    [GameId]      INT       NOT NULL,
    [RoundNumber] INT       NOT NULL,
    [LockedDate]  DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT [PK_RoundLocks] PRIMARY KEY ([GameId], [RoundNumber]),
    CONSTRAINT [FK_RoundLocks_Games] FOREIGN KEY ([GameId]) REFERENCES [trivia].[Games]([GameId])
);
