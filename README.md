# shift-constraint-solver

[TÃ¼rkÃ§e DokÃ¼mantasyon](README.tr.md)

![Shift Constraint Solver Demo Output](docs/demo_preview.png)

A weekly shift scheduler written in C# (.NET 8). It assigns Day and Night shifts for Monday through Sunday under a set of staffing rules. Most scheduling tools answer a rule conflict with a bare "no solution" error. This solver returns a valid schedule when one exists, and when none exists it returns a rule-based elimination report: the shift that could not be filled and, for each candidate, the rule that eliminated them on the search path that got furthest. The report lists eliminations. It does not claim to identify a single root cause.

## Core Scheduling Rules

The solver enforces four rules:

1. **No double shift on the same day.** An employee cannot work both the Day and the Night shift on the same day.
2. **Rest after a night shift.** An employee who works a Night shift cannot work the Day shift the next day.
3. **Weekly shift limit.** Each employee has a maximum number of shifts per week.
4. **Availability.** Each employee has a list of (day, shift) pairs they cannot work, such as approved leave.

In addition, every shift has a required staff count. Each shift is filled with exactly that many people.

## How It Works

**Backtracking search.** Shifts are visited in order: Monday Day, Monday Night, Tuesday Day, and so on through Sunday Night. For each shift the solver collects the employees who pass all four rules, tries each combination of the required size (least-loaded employees first), and moves to the next shift. If a later shift cannot be filled, the last choice is undone and the next combination is tried.

**Remaining capacity pruning.** Before expanding a shift, the solver sums every employee's remaining weekly shift allowance and compares it with the staff still required for the rest of the week. If the allowance is smaller, that branch cannot succeed and the search returns immediately instead of exploring it.

**Explainable failure (`FailureReport`).** When the search is exhausted, the result carries a `FailureReport` instead of a schedule. During the search the solver keeps a snapshot of the furthest shift it reached and could not fill. The snapshot contains:

- the day and shift (`Day`, `Shift`, and the readable `SlotName`, for example "Cuma Gece")
- the required staff count (`Required`) and the names of employees still eligible (`Eligible`)
- one `Rejection` per eliminated employee, with the rule that eliminated them (`Rejections`)
- an optional `Note`, set when the branch was cut by capacity pruning and giving the remaining capacity and the demand it could not meet

The report describes the search path that got furthest. Reasons that depend on earlier choices (weekly limit reached, same-day conflict, rest rule) reflect that path. Availability reasons and the fact that the shift cannot be filled do not depend on it.

## Project Structure

```
shift-constraint-solver/
  ShiftPlanner.sln
  src/
    ShiftPlanner.csproj
    Models.cs          Employee, Shift, Rejection, FailureReport, SolveResult
    ShiftSolver.cs     Backtracking solver with capacity pruning
  tests/
    ShiftSolverTests.cs   xUnit tests
  demo/
    Program.cs         Console app running two scenarios
```

- `src/` holds the solver and its models. It has no dependencies beyond the .NET 8 base library.
- `tests/` covers valid schedules, rule enforcement, failure reports, edge cases (no employees, required staff larger than the team, same-day conflict) and a large infeasible input that must fail quickly.
- `demo/` runs one feasible and one infeasible scenario and prints the results.

## Getting Started

Requires the .NET 8 SDK or later.

```
dotnet test
dotnet run --project demo
```

`dotnet test` runs the xUnit tests. `dotnet run --project demo` prints both demo scenarios.

The solver is called as:

```csharp
SolveResult result = ShiftSolver.Solve(employees, minStaff);

if (result.Success)
    // result.Schedule maps (day, shift) to the assigned employee names
else
    Console.WriteLine(result.Failure); // FailureReport
```

`minStaff` maps `(day, shift)` to the required count, with day 0 as Monday and 6 as Sunday. A missing entry means no staff are required for that shift.

## Example Outputs

The demo output is in Turkish, matching the employee names and rule messages in the reports.

Scenario 1: a valid weekly schedule. Five employees, two on each Day shift and one on each Night shift.

```
Senaryo 1: GeÃ§erli haftalÄ±k Ã§izelge

GÃ¼n        GÃ¼ndÃ¼z              Gece        
Pazartesi  Melisa, Esra        Zeynep      
SalÄ±       AyÅŸe, Nisa          Melisa      
Ã‡arÅŸamba   Esra, Zeynep        Nisa        
PerÅŸembe   AyÅŸe, Melisa        Esra        
Cuma       Zeynep, AyÅŸe        Nisa        
Cumartesi  Esra, Zeynep        Melisa      
Pazar      AyÅŸe, Nisa          Melisa      

HaftalÄ±k vardiya sayÄ±sÄ±:
  Melisa  5 / 5
  Esra    4 / 5
  Zeynep  4 / 5
  AyÅŸe    4 / 5
  Nisa    4 / 5
```

Scenario 2: Friday Day requires four people and Friday Night requires two. Melisa and Esra are on leave for Friday Night, so at most one person remains free for it.

```
Senaryo 2: Cuma Gece vardiyasÄ± doldurulamÄ±yor

Cuma Gece doldurulamadÄ±: 2 kiÅŸi gerekli, 1 uygun aday var.
  Melisa: izinli
  Esra: izinli
  AyÅŸe: aynÄ± gÃ¼n GÃ¼ndÃ¼z vardiyasÄ±na yazÄ±lÄ±
  Nisa: aynÄ± gÃ¼n GÃ¼ndÃ¼z vardiyasÄ±na yazÄ±lÄ±
```

### Example Trace

Shift: Friday Night. Required: 2. Eligible: 1.

```
Assigned (1 of 2):  Zeynep          passes all four rules
Not assignable:
  Melisa            rule 4, availability: on leave for Friday Night
  Esra              rule 4, availability: on leave for Friday Night
  AyÅŸe              rule 1, same-day double shift: already on Friday Day
  Nisa              rule 1, same-day double shift: already on Friday Day
Result: 1 eligible candidate for 2 positions, so Friday Night cannot be filled.
```

The same checks cover rule 2 (rest after a night shift) and rule 3 (weekly limit): a candidate who worked Thursday Night would be listed under rule 2, and one at their weekly maximum under rule 3. The solver evaluates the rules in a fixed order, so the same input always produces the same report.

Melisa and Esra are rejected for availability. AyÅŸe and Nisa are rejected because, on the search path that got furthest, they were already assigned to the Friday Day shift. Which two people take Friday Day depends on the search order, so those two names can change; the failure of Friday Night does not.

## Current Limitations

- Pruning checks only the total remaining shift capacity against the remaining required staff. It does not take availability or rest rules into account. An input that has enough total capacity but cannot be satisfied because of leave or rest constraints is still found infeasible only by exhausting the search, which can take exponential time on large inputs.
- The failure report describes the furthest dead end found, not a minimal set of conflicting rules. Rejection reasons other than availability depend on earlier assignments on that path.
- Each shift is filled with exactly the required number of staff, not "at least" that number.
- Shift order of preference is fixed (least-loaded first). There is no fairness or preference optimisation.

Licensed under the [MIT License](LICENSE).
