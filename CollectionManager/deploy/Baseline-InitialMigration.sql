USE [CollectionManager];
GO

SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.Consoles', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Games', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Records', N'U') IS NULL
    THROW 51000, 'Expected collection tables were not found; do not baseline this database.', 1;

IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NOT NULL
    THROW 51000, 'EF migration history already exists; inspect it before proceeding.', 1;

BEGIN TRANSACTION;

CREATE TABLE [dbo].[__EFMigrationsHistory] (
    [MigrationId] nvarchar(150) NOT NULL,
    [ProductVersion] nvarchar(32) NOT NULL,
    CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
);

INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261213155811_InitialCreate', N'10.0.15');

COMMIT TRANSACTION;
GO
