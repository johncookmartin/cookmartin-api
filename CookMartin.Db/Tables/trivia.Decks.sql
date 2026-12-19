CREATE TABLE [trivia].[Decks]
(
    [DeckId]      INT           IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [Title]       NVARCHAR(200) NOT NULL,
    [CreatedDate] DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);
