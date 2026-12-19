CREATE TABLE [trivia].[Answers]
(
    [PlayerId]       UNIQUEIDENTIFIER NOT NULL,
    [SlideId]        INT              NOT NULL,
    [GameId]         INT              NOT NULL,
    [Value]          NVARCHAR(500)    NOT NULL,
    [AutoPoints]     DECIMAL(6,2)     NULL,
    [IsMatched]      BIT              NULL,
    [OverridePoints] DECIMAL(6,2)     NULL,
    [UpdatedDate]    DATETIME2        NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT [PK_Answers] PRIMARY KEY ([PlayerId], [GameId], [SlideId]),
    CONSTRAINT [FK_Answers_Players] FOREIGN KEY ([PlayerId]) REFERENCES [trivia].[Players]([PlayerId]),
    CONSTRAINT [FK_Answers_Slides]  FOREIGN KEY ([SlideId])  REFERENCES [trivia].[Slides]([SlideId]),
    CONSTRAINT [FK_Answers_Games]   FOREIGN KEY ([GameId])   REFERENCES [trivia].[Games]([GameId])
);

GO

CREATE NONCLUSTERED INDEX [IX_Answers_GameId] ON [trivia].[Answers] ([GameId]);
