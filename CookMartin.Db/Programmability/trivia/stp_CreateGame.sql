CREATE PROCEDURE [trivia].[stp_CreateGame]
    @DeckId INT,
    @GameId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM [trivia].[Games] WITH (UPDLOCK, HOLDLOCK) WHERE [IsActive] = 1)
        THROW 50010, 'A game is already active', 1;

    INSERT INTO [trivia].[Games] ([DeckId], [Phase]) VALUES (@DeckId, 'Lobby');
    SET @GameId = SCOPE_IDENTITY();
END
