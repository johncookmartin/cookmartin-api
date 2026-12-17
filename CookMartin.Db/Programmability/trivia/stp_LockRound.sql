CREATE PROCEDURE [trivia].[stp_LockRound]
    @GameId      INT,
    @RoundNumber INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    IF EXISTS (SELECT 1 FROM [trivia].[RoundLocks] WITH (UPDLOCK, HOLDLOCK) WHERE [GameId] = @GameId AND [RoundNumber] = @RoundNumber)
        THROW 50002, 'Round already locked', 1;

    INSERT INTO [trivia].[RoundLocks] ([GameId], [RoundNumber]) VALUES (@GameId, @RoundNumber);

    COMMIT;
END
