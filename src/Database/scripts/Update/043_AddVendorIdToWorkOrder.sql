BEGIN TRY
	BEGIN TRANSACTION
	PRINT N'Adding VendorId column to [dbo].[WorkOrder]'
	ALTER TABLE [dbo].[WorkOrder] ADD [VendorId] UNIQUEIDENTIFIER NULL
	PRINT N'Adding FK_WorkOrder_Vendor to [dbo].[WorkOrder]'
	ALTER TABLE [dbo].[WorkOrder] WITH CHECK
		ADD CONSTRAINT [FK_WorkOrder_Vendor] FOREIGN KEY ([VendorId]) REFERENCES [dbo].[Vendor] ([Id])
	PRINT N'Creating IX_WorkOrder_VendorId on [dbo].[WorkOrder]'
	CREATE NONCLUSTERED INDEX [IX_WorkOrder_VendorId] ON [dbo].[WorkOrder] ([VendorId])
	PRINT 'The database update succeeded'
	COMMIT TRANSACTION
END TRY
BEGIN CATCH
	IF @@TRANCOUNT > 0
		ROLLBACK TRANSACTION;
	THROW;
END CATCH
GO
