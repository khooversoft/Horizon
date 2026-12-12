CREATE TABLE [AppDbo].[Image]
(
    [ImageId] bigint IDENTITY(1,1) NOT NULL,
    [ImageKey] nvarchar(100) NOT NULL,
    [DatalakePath] nvarchar(800) NOT NULL,
    [ContentType] varchar(100) NULL,
    [AltText] nvarchar(400) NULL,
    [CreatedUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Image_CreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [ModifiedUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Image_ModifiedUtc] DEFAULT (SYSUTCDATETIME()),
    [JsonData] varchar(max) NULL,
    CONSTRAINT [PK_Image] PRIMARY KEY CLUSTERED ([ImageId]),
    CONSTRAINT [UQ_Image_DatalakePath] UNIQUE NONCLUSTERED ([DatalakePath]),
    CONSTRAINT [UQ_Image_ImageKey] UNIQUE NONCLUSTERED ([ImageKey]),
    CONSTRAINT [CK_Image_ImageKey] CHECK (LEN(TRIM([ImageKey])) > 0),
    CONSTRAINT [CK_Image_DatalakePath] CHECK (LEN(TRIM([DatalakePath])) > 0),
    CONSTRAINT [CK_Image_JsonData] CHECK ([JsonData] IS NULL OR ISJSON([JsonData]) = 1)
);
GO
