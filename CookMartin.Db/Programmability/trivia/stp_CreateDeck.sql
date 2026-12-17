CREATE PROCEDURE [trivia].[stp_CreateDeck]
    @Title  NVARCHAR(200),
    @DeckId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [trivia].[Decks] ([Title]) VALUES (@Title);
    SET @DeckId = SCOPE_IDENTITY();
END
