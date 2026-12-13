-- Requests to transfer up to 1 week of weeks 1–5 holiday to the next holiday year.
-- Approving one adds two Transfer rows to holiday_entries: minus in this year, plus in the next.
CREATE TABLE transfer_requests (
    id           uuid PRIMARY KEY,
    user_id      uuid NOT NULL REFERENCES employees (user_id),
    period_start date NOT NULL,    -- the weeks 1–5 holiday year the hours come from (1 September)
    hours        numeric NOT NULL,
    status       text NOT NULL,    -- Pending, Approved or Rejected
    comment      text              -- from accounting, when approving or rejecting
);
