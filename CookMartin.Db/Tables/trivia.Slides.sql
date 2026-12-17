CREATE TABLE [trivia].[Slides]
(
    [SlideId]      INT            IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [DeckId]       INT            NOT NULL,
    [Position]     INT            NOT NULL,
    [RoundNumber]  INT            NOT NULL,
    [Kind]         NVARCHAR(20)   NOT NULL,
    [Title]        NVARCHAR(300)  NULL,
    [Text]         NVARCHAR(2000) NULL,
    [PhotoUrl]     NVARCHAR(1000) NULL,
    [VideoUrl]     NVARCHAR(1000) NULL,
    [AudioUrl]     NVARCHAR(1000) NULL,
    [QuestionType] NVARCHAR(20)   NULL,
    [OptionsJson]  NVARCHAR(MAX)  NULL,
    [Answer]       NVARCHAR(500)  NULL,
    [AcceptJson]   NVARCHAR(MAX)  NULL,
    [Points]       DECIMAL(6,2)   NULL,
    CONSTRAINT [FK_Slides_Decks] FOREIGN KEY ([DeckId]) REFERENCES [trivia].[Decks]([DeckId]),
    CONSTRAINT [UQ_Slides_DeckPosition] UNIQUE ([DeckId], [Position])
);
