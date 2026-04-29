CREATE TABLE [dbo].[SymptomsTable]
(
	[Id] INT IDENTITY(1,1) PRIMARY KEY, 
    [Symptom] NVARCHAR(100) NOT NULL, 
    [PossibleDiagnosis] NVARCHAR(200) NOT NULL, 
    [Recommendations] NVARCHAR(300) NOT NULL, 
    [CreatedAt] DATETIME NOT NULL DEFAULT GETDATE(),
)
