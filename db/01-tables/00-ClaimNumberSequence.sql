-- ClaimNumberSequence: gives each new claim its number (used by the default on Claims.ClaimNumber).
-- Numbers are never reused, so a failed or rolled-back insert leaves a gap.
CREATE SEQUENCE dbo.ClaimNumberSequence
    AS int
    START WITH 1
    INCREMENT BY 1
    MAXVALUE 999999 -- CLM- plus 6 digits
    NO CYCLE
    NO CACHE;
GO
