-- Seed: 2 Billers and 1 Supervisor.
-- Demo password for all three: ClaimTrack#Demo1
-- Local development only. The hashes were made with the ASP.NET Core PasswordHasher.
SET NOCOUNT ON;

INSERT dbo.Users (UserName, DisplayName, PasswordHash, Role)
VALUES
    ('biller1',     N'Asha Biller',      'AQAAAAIAAYagAAAAEAf1pe5k+GKRU1A0IX6Wx0H2z+TtVBcVQTsV9eMyE16+3vdqCfifS1I7MQtKwwDypQ==', 'Biller'),
    ('biller2',     N'Ben Biller',       'AQAAAAIAAYagAAAAEISPysDMZmO97oUJugH0QP7zULH7iDol/V7t5p5aTj+9hzwBpTsw49A5U8+B35OFLw==', 'Biller'),
    ('supervisor1', N'Maria Supervisor', 'AQAAAAIAAYagAAAAEHLjck7klzG75o9Ar4ukcHtx1CUBFAAiCforihpeq0BB07bbBKf2nCxGh+DQtQzByw==', 'Supervisor');
GO
