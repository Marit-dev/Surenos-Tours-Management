BEGIN TRANSACTION;
DROP INDEX [EmailIndex] ON [AspNetUsers];

CREATE UNIQUE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]) WHERE [NormalizedEmail] IS NOT NULL;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261202120416_UniqueUserEmail', N'10.0.15');

COMMIT;
GO

