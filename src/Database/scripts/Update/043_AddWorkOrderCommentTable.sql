BEGIN TRY
	BEGIN TRANSACTION

	PRINT N'Creating table [dbo].[WorkOrderComment]'
	CREATE TABLE [dbo].[WorkOrderComment]
	(
		[Id] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
		[WorkOrderId] UNIQUEIDENTIFIER NOT NULL,
		[AuthorEmployeeId] UNIQUEIDENTIFIER NOT NULL,
		[Text] NVARCHAR(2000) NOT NULL,
		[CreatedDate] DATETIME2 NOT NULL,
		CONSTRAINT [FK_WorkOrderComment_WorkOrder] FOREIGN KEY ([WorkOrderId]) REFERENCES [dbo].[WorkOrder]([Id]) ON DELETE CASCADE,
		CONSTRAINT [FK_WorkOrderComment_Employee] FOREIGN KEY ([AuthorEmployeeId]) REFERENCES [dbo].[Employee]([Id])
	)

	PRINT N'The database update succeeded'
	COMMIT TRANSACTION
END TRY
BEGIN CATCH
	IF @@TRANCOUNT > 0
		ROLLBACK TRANSACTION;
	THROW;
END CATCH
GO
