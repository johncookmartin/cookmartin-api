CREATE PROCEDURE [trivia].[stp_CreateSlide]
    @DeckId       INT,
    @Position     INT,
    @RoundNumber  INT,
    @Kind         NVARCHAR(20),
    @Title        NVARCHAR(300)  = NULL,
    @Text         NVARCHAR(2000) = NULL,
    @PhotoUrl     NVARCHAR(1000) = NULL,
    @VideoUrl     NVARCHAR(1000) = NULL,
    @AudioUrl     NVARCHAR(1000) = NULL,
    @QuestionType NVARCHAR(20)   = NULL,
    @OptionsJson  NVARCHAR(MAX)  = NULL,
    @Answer       NVARCHAR(500)  = NULL,
    @AcceptJson   NVARCHAR(MAX)  = NULL,
    @Points       DECIMAL(6,2)   = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [trivia].[Slides]
        ([DeckId], [Position], [RoundNumber], [Kind], [Title], [Text], [PhotoUrl], [VideoUrl], [AudioUrl],
         [QuestionType], [OptionsJson], [Answer], [AcceptJson], [Points])
    VALUES
        (@DeckId, @Position, @RoundNumber, @Kind, @Title, @Text, @PhotoUrl, @VideoUrl, @AudioUrl,
         @QuestionType, @OptionsJson, @Answer, @AcceptJson, @Points);
END
