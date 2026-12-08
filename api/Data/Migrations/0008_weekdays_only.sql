-- Work schedules are Monday–Friday only (docs/case.md). Weekend hours earned holiday that could never be used.
ALTER TABLE work_schedules DROP COLUMN saturday, DROP COLUMN sunday;
