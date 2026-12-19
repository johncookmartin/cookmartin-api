CREATE TABLE [trivia].[Players]
(
    [PlayerId]    UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    [Name]        NVARCHAR(40)     NOT NULL,
    [Avatar]      NVARCHAR(40)     NOT NULL,
    [DeviceToken] UNIQUEIDENTIFIER NOT NULL,
    [IsRemoved]   BIT              NOT NULL DEFAULT 0,
    [JoinedDate]  DATETIME2        NOT NULL DEFAULT GETUTCDATE()
);

GO

CREATE UNIQUE NONCLUSTERED INDEX [UX_Players_Name] ON [trivia].[Players] ([Name]) WHERE [IsRemoved] = 0;
