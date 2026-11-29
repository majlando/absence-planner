-- Employment details for a user. Users without a row here are not employees.
CREATE TABLE employees (
    user_id    uuid PRIMARY KEY REFERENCES users (id),
    name       text NOT NULL,
    start_date date NOT NULL,
    end_date   date
);

-- Hours per weekday. A changed schedule is a new row with a new start date.
CREATE TABLE work_schedules (
    id         uuid PRIMARY KEY,
    user_id    uuid NOT NULL REFERENCES employees (user_id),
    start_date date NOT NULL,
    monday     numeric NOT NULL,
    tuesday    numeric NOT NULL,
    wednesday  numeric NOT NULL,
    thursday   numeric NOT NULL,
    friday     numeric NOT NULL,
    saturday   numeric NOT NULL,
    sunday     numeric NOT NULL,
    UNIQUE (user_id, start_date)
);

-- Monthly salary in DKK. A changed salary is a new row with a new start date.
CREATE TABLE salaries (
    id         uuid PRIMARY KEY,
    user_id    uuid NOT NULL REFERENCES employees (user_id),
    start_date date NOT NULL,
    monthly    numeric NOT NULL,
    UNIQUE (user_id, start_date)
);
