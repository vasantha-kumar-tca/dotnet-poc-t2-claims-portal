-- Seed: 8 made-up payers across the four payer types.
SET NOCOUNT ON;

INSERT dbo.Payers (PayerCode, Name, PayerType, Phone, AppealWindowDays)
VALUES
    ('SUMMIT', N'Summit Health Plan',          'Commercial', '555-0101', 180),
    ('BLUERV', N'Blue River Insurance',        'Commercial', '555-0102', 90),
    ('NSTAR',  N'Northstar Mutual',            'Commercial', '555-0103', 60),
    ('MCREAST', N'Medicare East Region',       'Medicare',   '555-0104', 120),
    ('MCRWEST', N'Medicare West Region',       'Medicare',   '555-0105', 120),
    ('MCDSTATE', N'State Medicaid Program',    'Medicaid',   '555-0106', 60),
    ('MCDCOMM', N'Community Medicaid Plan',    'Medicaid',   '555-0107', 45),
    ('WORKCOMP', N'Workers Compensation Fund', 'Other',      NULL,       30);
GO
