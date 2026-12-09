-- The clarifications (docs/case.md): no money in the system. Payroll handles salaries and holiday pay.
DROP TABLE salaries;

DELETE FROM rules
WHERE name IN ('SupplementPercent', 'RaisedSupplementPercent', 'HolidayPayPercent', 'Week6PayPercent');
