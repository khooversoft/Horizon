CREATE TABLE [AppDbo].[Customer]
(
    [CustomerId] bigint IDENTITY(1,1) NOT NULL,
    [Email] nvarchar(320) NOT NULL,
    [FirstName] nvarchar(100) NULL,
    [LastName] nvarchar(100) NULL,
    [Phone] varchar(30) NULL,
    [CreatedUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Customer_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [ModifiedUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Customer_ModifiedUtc] DEFAULT (SYSUTCDATETIME()),
    [JsonData] varchar(max) NULL,
    CONSTRAINT [PK_Customer] PRIMARY KEY CLUSTERED ([CustomerId]),
    CONSTRAINT [UQ_Customer_Email] UNIQUE NONCLUSTERED ([Email]),
    CONSTRAINT [CK_Customer_Email] CHECK ([Email] LIKE '%_@_%'),
    CONSTRAINT [CK_Customer_JsonData] CHECK ([JsonData] IS NULL OR ISJSON([JsonData]) = 1)
);
GO
