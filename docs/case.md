# Business Esbjerg: Absence Resource Planning

This file is built from two sources:

1. **The case**: the original description from Business Esbjerg.
2. **The clarifications**: answers from the status meeting on 16 November 2026.

Where they disagree, **the clarifications win**. They are listed first, so read them first.

---

## The case in short

Business Esbjerg is a Business Development Council in the Esbjerg area. It must follow the Danish holiday law.

Their old holiday system stopped working with the new law (from 1 September 2020). Today they use spreadsheets and emails, which is error-prone and hard to use.

They want a system where **employees apply for holiday**, and **accounting approves it** and keeps an overview of everyone's holiday. Besides the law, they also give the **6th holiday week**, like many Danish companies.

---

## Clarifications (16 November)

### Units and money

- **No money in the system.** The system only keeps track of **time**. Salaries, holiday pay and payouts are handled by the payroll system.
- **Hours are the unit**, shown with two decimals.

### Users and roles

- **Everyone is an employee** and logs in with their own work email (`name@businessesbjerg.com`).
- There is **one accountant** login and **one system owner** login. These are separate from the person's own employee login.
- **The accountant** approves and rejects holiday requests.
- **The system owner** creates users and sets the global rules (for example "this day is a company day off").
- The accountant could in theory approve their own employee request. This is handled outside the system, with written documentation.
- **Hourly-paid staff are out of scope.** They get their holiday pay through the national *FerieKonto*. We only handle full-time and part-time employees.
- Login through a third-party system (single sign-on) is **not needed** for now.
- **No notifications** (no emails).

### Work schedules

- When an employee is created, they get a **weekly work schedule**: for each day Monday–Friday, working hours **from HH:MM to HH:MM**. Without it, the system can't know how many hours a day off costs.
- **Only accounting or the system owner** can change a schedule. The employee can't.
- A schedule is valid **from a date**. An employee can go from full time to part time and back. **The full history is kept**, because it's needed to calculate the holiday earned.
- **When the schedule changes, the remaining holiday keeps the same number of days.** The hours are recalculated with the new day length. Holiday is a right to days off. Hours are only the unit the balance is kept in. Any money difference this creates is handled by payroll.

### Requests

- When requesting holiday, the employee chooses **weeks 1–5 or week 6**. The two balances are separate.
- **Holiday debt is allowed, up to 1 week.** The weeks 1–5 balance may go below zero, but it must be **0 or more on 31 August**.
- To **cancel approved holiday** that hasn't been taken yet, the employee must **ask accounting**, who approves or rejects the cancellation.
- **Transferring the 5th week** to the next holiday year needs a written agreement by law. It works like a holiday request: the employee asks, and accounting approves or rejects. At most **1 week (5 days)**. Business Esbjerg doesn't allow this today, but a future manager might, so **it must be built**.

### Overview

- Employees must have a **visual overview of their own holiday and their colleagues'**. Anyone can see anyone's planned holiday. A calendar or Gantt chart that shows how many people are away on a given day.
- An employee can see their **balance on a future date** ("I could take 3 days now, but how much could I take if I wait until December?").

### Rules

- **A rule change never changes the past.** If the earning rate goes from 2.08 to 2.16, the holiday years that used 2.08 still use 2.08. Correct data matters most.

### The old system

Business Esbjerg was happy with their old system, but it doesn't follow today's law. It had:

- **A month calendar per employee** ("Fraværsregistrering"): Monday–Sunday columns with *Previous* / *Next* month buttons. Each holiday day shows a coloured box with a letter (`F` = holiday day). Next to the calendar: the user's details, the holiday year, the days left, and the days taken this month.
- **A month overview for everyone** ("Månedsoversigt"): one row per employee, grouped by department, and one column per day of the month. Weekends are grey, rows alternate white and green, and each absence day has a letter. Buttons for each month of the holiday year (May–April) at the top.

The old system also had other absence types (sick days, courses, parental leave …). We only handle **holiday**.

---

## Two separate holiday accounts

An employee has two holiday balances that follow different calendars. Most of the complexity comes from this. Think of each balance as a prepaid card that is topped up every month and spent on days off.

| | Weeks 1–5 (the Holiday Act) | Week 6 (the KL agreement) |
|---|---|---|
| Danish term | Samtidighedsferie (concurrent holiday) | 6. ferieuge |
| How much you earn | 2.08 days per month = 25 days a year | 3.083 hours per month (full time, 37 h/week) = 37 hours a year |
| Earning period | 1 September – 31 August | 1 January – 31 December |
| Period in which it must be used | 1 September – 31 December of the following year (16 months) | 1 May – 30 April after the year it was earned in |
| Required by law? | Yes, for every employer | No, it comes from an agreement |

The system keeps both balances in **hours**.

## Main points from the law

**You earn holiday while you work and can use it almost at once.** Holiday for weeks 1–5 is earned and used "at the same time": a day earned in October can be taken in November. The 16-month usage period gives each earned day a fixed expiry date.

**Week 6 is a separate account with its own year.** Hours earned from January to December can only be used from 1 May the following year to 30 April the year after. Example: hours earned in 2026 can be used from 1 May 2027 to 30 April 2028. The two balances can't be mixed.

**Summer holiday comes first.** Everyone has the right to a main holiday (hovedferie) of 15 working days in a row (3 weeks) between 1 May and 30 September. Notice must be given 3 months ahead for the main holiday and 1 month ahead for other holiday. Week 6 is taken in whole days, but subtracted from the balance in hours.

**Use it, transfer it, or have it paid out. Never just lose it.**

- Only the 5th week can be transferred to the next period, and only by a written agreement (see the clarifications). A 5th week that is neither taken nor transferred is paid out by payroll.
- Week 6 that isn't used by 30 April is paid out by payroll.

**Part time.** Holiday is earned in proportion to working hours. An employee who starts or leaves in the middle of a month earns holiday for the exact days worked.

**Who decides when.** The employer decides when holiday is placed, but must ask the employee first. Other holiday should, if possible, be taken in blocks of at least 5 days. Week 6 is placed when the employee asks for it, unless the work makes that impossible.

**Once approved, holiday is hard to take back.** A holiday that has already started can never be cancelled or interrupted. The employer may only move planned week-6 holiday in very special situations, and must then cover the employee's loss (for example a cancelled trip).

**Illness and other holiday obstacles (feriehindringer).** An employee who is ill before the holiday starts doesn't have to start it and can take the days later. Parental leave, strikes and similar events also count. In the system this is handled as a cancellation of approved holiday (see the clarifications).

**The employee can't give up holiday.** No one can waive their right to holiday.

## Requests are made in whole days

Employees request holiday in whole days, not hours. A working day is not the same length every day:

| | Monday–Thursday | Friday | Full week |
|---|---|---|---|
| Working hours | 7.5 hours | 7 hours | 37 hours |

A holiday day costs exactly the hours of that weekday in the employee's schedule. A Friday off costs 7 hours, a Tuesday costs 7.5 hours, and a full week costs 37 hours. Weekends, public holidays and company days off cost nothing.

## Rules have a start date

The rules can change over time. Every number is a rule with a **start date**. A new value applies from its start date and never changes the past.

| Rule | Business Esbjerg value |
|---|---|
| Weeks 1–5: days earned per month | 2.08 |
| Week 6: hours earned per month (full time) | 3.083 |
| Main holiday: length | 15 working days, between 1 May and 30 Sep |
| Notice: main holiday / other holiday | 3 months / 1 month |
| Work schedule (default) | Mon–Thu 7.5 h, Fri 7 h |
| Days off | Danish public holidays + company days (e.g. 24 and 31 December) |

## Out of scope

These are in the original case, but the clarifications took them out:

- **Money:** salaries, holiday pay, the holiday supplement (ferietillæg), and the holiday liability in DKK
- **Hourly-paid staff**
- **Rule presets** (ready-made rule sets). With the money rules gone, only a few rules are left

## Short glossary

| Danish | English |
|---|---|
| Ferieloven | The Holiday Act |
| Samtidighedsferie | Concurrent holiday (earn and use in the same period) |
| Optjeningsperiode / Afholdelsesperiode | Earning period / Period in which holiday is taken |
| Hovedferie | Main (summer) holiday |
| 6. ferieuge | The sixth holiday week (from an agreement) |
| Overførsel | Transfer to the next period |
| Udbetaling | Payout (done by payroll) |
| Feriehindring | Holiday obstacle (illness, parental leave …) |
| Fratræden | Leaving the job |

## Sources

- Ferieloven (retsinformation.dk)
- KL: Aftale om 6. ferieuge m.m. (05.11)
- KL: Aftale om ferie for personale ansat i kommuner (05.12)
