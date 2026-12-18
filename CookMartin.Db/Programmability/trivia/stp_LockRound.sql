CREATE PROCEDURE [trivia].[stp_LockRound]
    @GameId           INT,
    @RoundNumber      INT,
    @ExpectedPosition INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    IF NOT EXISTS (SELECT 1 FROM [trivia].[Games] WITH (UPDLOCK, HOLDLOCK)
                   WHERE [GameId] = @GameId AND [IsActive] = 1 AND [Phase] = 'Slides' AND [CurrentPosition] = @ExpectedPosition)
        THROW 50020, 'The game moved on, try again', 1;

    IF EXISTS (SELECT 1 FROM [trivia].[RoundLocks] WITH (UPDLOCK, HOLDLOCK) WHERE [GameId] = @GameId AND [RoundNumber] = @RoundNumber)
        THROW 50002, 'Round already locked', 1;

    INSERT INTO [trivia].[RoundLocks] ([GameId], [RoundNumber]) VALUES (@GameId, @RoundNumber);

    COMMIT;
END
