CREATE TABLE [dbo].[SymptomSynonyms]
(
	[Id] INT IDENTITY(1,1) PRIMARY KEY, 
    [PrimaryTerm] NVARCHAR(255) NOT NULL, 
    [SynonymTerm] NVARCHAR(255) NULL
    CONSTRAINT UC_SymptomSynonyms UNIQUE (PrimaryTerm, SynonymTerm)
)
