-- VirtualPBXs tablosuna OutboundContext ve SipDomain sütunları ekler.
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('VirtualPBXs') AND name = 'OutboundContext')
    ALTER TABLE [VirtualPBXs] ADD [OutboundContext] nvarchar(64) NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('VirtualPBXs') AND name = 'SipDomain')
    ALTER TABLE [VirtualPBXs] ADD [SipDomain] nvarchar(128) NULL;
GO
