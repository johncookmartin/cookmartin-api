CREATE TABLE [trivia].[Games]
(
    [GameId]              INT          IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [DeckId]              INT          NOT NULL,
    [Phase]               NVARCHAR(20) NOT NULL,
    [CurrentPosition]     INT          NOT NULL DEFAULT 0,
    [RecapPosition]       INT          NULL,
    [ShowWinners]         BIT          NOT NULL DEFAULT 0,
    [IsActive]            BIT          NOT NULL DEFAULT 1,
    [MediaCommand]        NVARCHAR(10) NULL,
    [MediaCommandSeq]     INT          NOT NULL DEFAULT 0,
    [MediaStatus]         NVARCHAR(10) NULL,
    [MediaStatusPosition] INT          NULL,
    [StartedDate]         DATETIME2    NOT NULL DEFAULT GETUTCDATE(),
    [EndedDate]           DATETIME2    NULL,
    [DismissedDate]       DATETIME2    NULL,
    CONSTRAINT [FK_Games_Decks] FOREIGN KEY ([DeckId]) REFERENCES [trivia].[Decks]([DeckId])
);

GO

CREATE UNIQUE NONCLUSTERED INDEX [UX_Games_OneActive] ON [trivia].[Games] ([IsActive]) WHERE [IsActive] = 1;
