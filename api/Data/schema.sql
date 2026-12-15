-- The whole database. Runs every time the API starts, so every statement can run again safely:
-- a table is only created when it isn't there yet, and the rules are only added once.

CREATE TABLE IF NOT EXISTS users (
    id            uuid PRIMARY KEY,
    email         text NOT NULL UNIQUE,
    password_hash text NOT NULL,
    role          text NOT NULL,    -- Employee, Accounting or Admin
    active        boolean NOT NULL
);

-- A changed rule is a new row with a new start date. Old rows are never changed.
CREATE TABLE IF NOT EXISTS rules (
    id         uuid PRIMARY KEY,
    name       text NOT NULL,
    value      numeric NOT NULL,
    start_date date NOT NULL,
    UNIQUE (name, start_date)
);

-- Business Esbjerg values from docs/case.md. The new Holiday Act came into force on 1 September 2020.
INSERT INTO rules (id, name, value, start_date) VALUES
    (gen_random_uuid(), 'DaysEarnedPerMonth',       2.08,  '2020-09-01'),
    (gen_random_uuid(), 'Week6HoursEarnedPerMonth', 3.083, '2020-09-01'),
    (gen_random_uuid(), 'MainHolidayDays',          15,    '2020-09-01'),
    (gen_random_uuid(), 'NoticeMonthsMainHoliday',  3,     '2020-09-01'),
    (gen_random_uuid(), 'NoticeMonthsOtherHoliday', 1,     '2020-09-01')
ON CONFLICT (name, start_date) DO NOTHING;

-- Company days off, e.g. 24 December. Public holidays are calculated in code, not stored.
CREATE TABLE IF NOT EXISTS company_days (
    id   uuid PRIMARY KEY,
    date date NOT NULL UNIQUE,
    name text NOT NULL
);

-- Employment details for a user. Users without a row here are not employees.
CREATE TABLE IF NOT EXISTS employees (
    user_id    uuid PRIMARY KEY REFERENCES users (id),
    name       text NOT NULL,
    start_date date NOT NULL,
    end_date   date
);

-- Hours per weekday, Monday to Friday. A changed schedule is a new row with a new start date.
CREATE TABLE IF NOT EXISTS work_schedules (
    id         uuid PRIMARY KEY,
    user_id    uuid NOT NULL REFERENCES employees (user_id),
    start_date date NOT NULL,
    monday     numeric NOT NULL,
    tuesday    numeric NOT NULL,
    wednesday  numeric NOT NULL,
    thursday   numeric NOT NULL,
    friday     numeric NOT NULL,
    UNIQUE (user_id, start_date)
);

-- Every change to a holiday balance is a row. A balance is the sum of the hours.
-- Rows are never changed: a fix is a new Correction row.
CREATE TABLE IF NOT EXISTS holiday_entries (
    id           uuid PRIMARY KEY,
    user_id      uuid NOT NULL REFERENCES employees (user_id),
    account      text NOT NULL,    -- Weeks1To5 or Week6
    period_start date NOT NULL,    -- the holiday year: 1 September (weeks 1–5) or 1 January (week 6)
    date         date NOT NULL,
    type         text NOT NULL,    -- Earned, Used, Opening, Correction or Transfer
    hours        numeric NOT NULL  -- negative when holiday is used
);

-- Earned holiday is added once per month: never two Earned rows for the same account and month.
CREATE UNIQUE INDEX IF NOT EXISTS holiday_entries_earned_once ON holiday_entries (user_id, account, date) WHERE type = 'Earned';

-- Holiday requests. Approving one adds Used rows to holiday_entries.
CREATE TABLE IF NOT EXISTS holiday_requests (
    id         uuid PRIMARY KEY,
    user_id    uuid NOT NULL REFERENCES employees (user_id),
    account    text NOT NULL,    -- Weeks1To5 or Week6
    start_date date NOT NULL,
    end_date   date NOT NULL,
    hours      numeric NOT NULL, -- the cost when the request was made
    status     text NOT NULL,    -- Pending, Approved, Rejected, Withdrawn, CancelRequested or Cancelled
    comment    text              -- from accounting, when approving or rejecting
);

-- Requests to transfer up to 1 week of weeks 1–5 holiday to the next holiday year.
-- Approving one adds two Transfer rows to holiday_entries: negative in this year, positive in the next.
CREATE TABLE IF NOT EXISTS transfer_requests (
    id           uuid PRIMARY KEY,
    user_id      uuid NOT NULL REFERENCES employees (user_id),
    period_start date NOT NULL,    -- the weeks 1–5 holiday year the hours come from (1 September)
    hours        numeric NOT NULL,
    status       text NOT NULL,    -- Pending, Approved or Rejected
    comment      text              -- from accounting, when approving or rejecting
);

-- Older versions kept a list of the SQL files that had run. It isn't used any more.
DROP TABLE IF EXISTS migrations;
