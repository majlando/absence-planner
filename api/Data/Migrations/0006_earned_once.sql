-- Earned holiday is added once per month: never two Earned rows for the same account and month.
CREATE UNIQUE INDEX holiday_entries_earned_once ON holiday_entries (user_id, account, date) WHERE type = 'Earned';
