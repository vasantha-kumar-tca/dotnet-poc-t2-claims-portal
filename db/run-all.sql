-- Builds the ClaimTrack database. Run from the db folder with sqlcmd (see README.md).
-- Order matters: a table must come after the tables it references.
:on error exit

-- sqlcmd turns this off by default, but the filtered indexes on Claims and Appeals need it on.
SET QUOTED_IDENTIFIER ON;
GO

IF DB_ID(N'ClaimTrack') IS NULL
    CREATE DATABASE ClaimTrack;
GO

USE ClaimTrack;
GO

:r 01-tables/00-ClaimNumberSequence.sql
:r 01-tables/01-Users.sql
:r 01-tables/02-Payers.sql
:r 01-tables/03-Patients.sql
:r 01-tables/04-Claims.sql
:r 01-tables/05-Denials.sql
:r 01-tables/06-Appeals.sql

:r 02-seed/01-Users.sql
:r 02-seed/02-Payers.sql
:r 02-seed/03-Patients.sql
:r 02-seed/04-Claims.sql

:r 03-procs/01-usp_Claims_GetWorkQueue.sql
:r 03-procs/02-usp_Report_DenialRateByPayer.sql
:r 03-procs/03-usp_Report_ArAging.sql
