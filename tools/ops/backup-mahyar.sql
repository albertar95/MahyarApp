-- Mahyar SQL Server backup. Run from a SQL Server Agent job.
-- Full backup daily, log backup every 15 minutes (the database must use the FULL recovery model).
-- Change @Folder to a folder that exists on a DIFFERENT disk than the data files, and copy it off the server too.
DECLARE @Db sysname = N'Mahyar';
DECLARE @Folder nvarchar(260) = N'D:\Backups\Mahyar\';
DECLARE @Mode nvarchar(10) = N'FULL';  -- 'FULL' for the daily job, 'LOG' for the 15 minute job
DECLARE @Stamp nvarchar(20) = FORMAT(SYSUTCDATETIME(), 'yyyyMMdd_HHmmss');
DECLARE @File nvarchar(400);

IF @Mode = N'FULL'
BEGIN
    SET @File = @Folder + @Db + N'_full_' + @Stamp + N'.bak';
    BACKUP DATABASE @Db TO DISK = @File WITH COMPRESSION, CHECKSUM, INIT;
    RESTORE VERIFYONLY FROM DISK = @File WITH CHECKSUM;
END
ELSE
BEGIN
    SET @File = @Folder + @Db + N'_log_' + @Stamp + N'.trn';
    BACKUP LOG @Db TO DISK = @File WITH COMPRESSION, CHECKSUM, INIT;
END

-- One-time setup:  ALTER DATABASE [Mahyar] SET RECOVERY FULL;
-- Restore:  RESTORE DATABASE Mahyar FROM DISK='...full.bak' WITH NORECOVERY, REPLACE;
--           RESTORE LOG Mahyar FROM DISK='...log.trn' WITH NORECOVERY;   (each log in order)
--           RESTORE DATABASE Mahyar WITH RECOVERY;
-- Test a restore on another instance every month. A backup never restored is not a backup.
