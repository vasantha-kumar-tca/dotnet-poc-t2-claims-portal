-- Seed: 150 synthetic patients. Names, birth dates and IDs are generated, not real.
SET NOCOUNT ON;

WITH Numbers AS
(
    SELECT value AS n FROM GENERATE_SERIES(1, 150)
),
FirstNames AS
(
    SELECT Pos, FirstName, Gender
    FROM (VALUES
        (0, N'Aarav', 'M'),  (1, N'Amelia', 'F'), (2, N'Carlos', 'M'), (3, N'Chloe', 'F'),  (4, N'Daniel', 'M'),
        (5, N'Divya', 'F'),  (6, N'Ethan', 'M'),  (7, N'Fatima', 'F'), (8, N'George', 'M'), (9, N'Grace', 'F'),
        (10, N'Henry', 'M'), (11, N'Isla', 'F'),  (12, N'Jamal', 'M'), (13, N'Julia', 'F'), (14, N'Kevin', 'M'),
        (15, N'Leela', 'F'), (16, N'Liam', 'M'),  (17, N'Mei', 'F'),   (18, N'Noah', 'M'),  (19, N'Olivia', 'F'),
        (20, N'Pedro', 'M'), (21, N'Rosa', 'F'),  (22, N'Samuel', 'M'), (23, N'Sofia', 'F'), (24, N'Taylor', 'U')
    ) AS v (Pos, FirstName, Gender)
),
LastNames AS
(
    SELECT Pos, LastName
    FROM (VALUES
        (0, N'Adams'),   (1, N'Baker'),   (2, N'Chen'),    (3, N'Diaz'),    (4, N'Edwards'), (5, N'Foster'),
        (6, N'Garcia'),  (7, N'Hughes'),  (8, N'Iyer'),    (9, N'Jackson'), (10, N'Khan'),   (11, N'Lopez'),
        (12, N'Mehta'),  (13, N'Nguyen'), (14, N'O''Brien'), (15, N'Patel'), (16, N'Quinn'), (17, N'Reddy'),
        (18, N'Smith'),  (19, N'Tran'),   (20, N'Usman'),  (21, N'Vargas'), (22, N'Walker'), (23, N'Xu'),
        (24, N'Young'),  (25, N'Zhang'),  (26, N'Bennett'), (27, N'Costa'), (28, N'Davis'),  (29, N'Evans')
    ) AS v (Pos, LastName)
),
PayerList AS
(
    SELECT PayerId, PayerCode, PayerType, ROW_NUMBER() OVER (ORDER BY PayerId) - 1 AS Pos
    FROM dbo.Payers
)
INSERT dbo.Patients (Mrn, FirstName, LastName, DateOfBirth, Gender, PayerId, MemberId)
SELECT
    'MRN-' + RIGHT('000000' + CAST(num.n AS varchar(6)), 6),
    f.FirstName,
    l.LastName,
    CASE p.PayerType
        WHEN 'Medicare' THEN DATEADD(DAY, (num.n * 4099) % 7000,  '19360101') -- 65 or older
        ELSE                 DATEADD(DAY, (num.n * 4099) % 18000, '19650101')
    END,
    f.Gender,
    p.PayerId,
    p.PayerCode + '-' + CAST(100000 + num.n * 37 AS varchar(10))
FROM Numbers AS num
JOIN FirstNames AS f ON f.Pos = num.n % 25
JOIN LastNames  AS l ON l.Pos = (num.n * 7) % 30
JOIN PayerList  AS p ON p.Pos = num.n % 8
ORDER BY num.n;
GO

