-- Every change to a holiday balance is a row. A balance is the sum of the hours.
-- Rows are never changed: a fix is a new Correction row.
CREATE TABLE holiday_entries (
    id           uuid PRIMARY KEY,
    user_id      uuid NOT NULL REFERENCES employees (user_id),
    account      text NOT NULL,    -- Weeks1To5 or Week6
    period_start date NOT NULL,    -- the holiday year: 1 September (weeks 1–5) or 1 January (week 6)
    date         date NOT NULL,
    type         text NOT NULL,    -- Earned, Used, Opening or Correction
    hours        numeric NOT NULL  -- negative when holiday is used
);
