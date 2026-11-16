
-- Create database if it doesn't exist
--IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'ZeeZoleAiDb')
--BEGIN
--    CREATE DATABASE [ZeeZoleAiDb];
--END;
--GO

USE [ZeeZoleAiDb];
GO

IF SCHEMA_ID(N'Demo') IS NULL EXEC(N'CREATE SCHEMA [Demo];');
GO


CREATE TABLE [Demo].[Notes] (
    [NoteId] int NOT NULL IDENTITY,
    [NoteDetails] nvarchar(50) NOT NULL,
    [NoteDescription] nvarchar(50) NOT NULL,
    [Status] int NOT NULL,
    [CreatedBy] int NOT NULL,
    [LastModifiedBy] int NOT NULL,
    [Sys_DateCreated] datetime2 NOT NULL,
    [Sys_DateLastModified] datetime2 NOT NULL,
    CONSTRAINT [PK_Notes] PRIMARY KEY ([NoteId])
);
GO


