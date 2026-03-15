-- VirtualPBXs tablosuna eksik sütunları ekler.
-- SSMS veya sqlcmd ile veritabanınızda çalıştırın.

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('VirtualPBXs') AND name = 'ConnectionType')
BEGIN
    ALTER TABLE [VirtualPBXs] ADD [ConnectionType] nvarchar(16) NULL;
    UPDATE [VirtualPBXs] SET [ConnectionType] = N'Ari' WHERE [ConnectionType] IS NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('VirtualPBXs') AND name = 'TrunkName')
BEGIN
    ALTER TABLE [VirtualPBXs] ADD [TrunkName] nvarchar(64) NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('VirtualPBXs') AND name = 'OutboundContext')
BEGIN
    ALTER TABLE [VirtualPBXs] ADD [OutboundContext] nvarchar(64) NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('VirtualPBXs') AND name = 'SipDomain')
BEGIN
    ALTER TABLE [VirtualPBXs] ADD [SipDomain] nvarchar(128) NULL;
END
GO
