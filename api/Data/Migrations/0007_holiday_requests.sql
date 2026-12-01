-- Holiday requests. Approving one adds Used rows to holiday_entries.
CREATE TABLE holiday_requests (
    id         uuid PRIMARY KEY,
    user_id    uuid NOT NULL REFERENCES employees (user_id),
    account    text NOT NULL,    -- Weeks1To5 or Week6
    start_date date NOT NULL,
    end_date   date NOT NULL,
    hours      numeric NOT NULL, -- the cost when the request was made
    status     text NOT NULL,    -- Pending, Approved, Rejected or Withdrawn
    comment    text              -- from accounting, when approving or rejecting
);
