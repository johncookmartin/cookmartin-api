CREATE TABLE [trivia].[ShownSlides]
(
    [GameId]   INT NOT NULL,
    [Position] INT NOT NULL,
    CONSTRAINT [PK_ShownSlides] PRIMARY KEY ([GameId], [Position]),
    CONSTRAINT [FK_ShownSlides_Games] FOREIGN KEY ([GameId]) REFERENCES [trivia].[Games]([GameId])
);
