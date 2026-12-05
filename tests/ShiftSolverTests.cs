using ShiftPlanner;

namespace ShiftPlanner.Tests;

public class ShiftSolverTests
{
    static Employee Emp(string name, int max, params (int Day, Shift Shift)[] off) =>
        new(name, max, off.ToHashSet());

    static Dictionary<(int, Shift), int> Need(params (int Day, Shift Shift, int Count)[] slots) =>
        slots.ToDictionary(s => (s.Day, s.Shift), s => s.Count);

    [Fact]
    public void ValidSchedule_SatisfiesAllRules()
    {
        var employees = new[]
        {
            Emp("Selin", 5, (5, Shift.Day)),
            Emp("Burak", 5, (0, Shift.Night)),
            Emp("Deniz", 5),
            Emp("Kerem", 5, (2, Shift.Day), (2, Shift.Night)),
            Emp("Melih", 5),
        };
        var need = new Dictionary<(int, Shift), int>();
        for (int d = 0; d < 7; d++) { need[(d, Shift.Day)] = 2; need[(d, Shift.Night)] = 1; }

        var result = ShiftSolver.Solve(employees, need);

        Assert.True(result.Success);
        var schedule = result.Schedule!;
        foreach (var (slot, min) in need)
            Assert.True(schedule[slot].Count >= min, $"yetersiz personel: gün {slot.Item1} {slot.Item2}");

        foreach (var e in employees)
        {
            bool Works(int d, Shift s) => schedule[(d, s)].Contains(e.Name);
            int total = 0;
            for (int d = 0; d < 7; d++)
            {
                Assert.False(Works(d, Shift.Day) && Works(d, Shift.Night), $"{e.Name} gün {d} çift vardiya");
                if (d < 6) Assert.False(Works(d, Shift.Night) && Works(d + 1, Shift.Day), $"{e.Name} gün {d} gece sonrası gündüz");
                foreach (var s in new[] { Shift.Day, Shift.Night })
                {
                    if (!Works(d, s)) continue;
                    total++;
                    Assert.DoesNotContain((d, s), e.Unavailable);
                }
            }
            Assert.True(total <= e.MaxShifts, $"{e.Name} limit aşıldı: {total}");
        }
    }

    [Fact]
    public void NightThenNextDayShift_IsRejectedWithRestReason()
    {
        var result = ShiftSolver.Solve(
            new[] { Emp("Selin", 5) },
            Need((0, Shift.Night, 1), (1, Shift.Day, 1)));

        Assert.False(result.Success);
        var f = result.Failure!;
        Assert.Equal(1, f.Day);
        Assert.Equal(Shift.Day, f.Shift);
        Assert.Contains(new Rejection("Selin", "önceki gece vardiyasında (dinlenme kuralı)"), f.Rejections);
    }

    [Fact]
    public void WeeklyLimit_IsNotExceeded()
    {
        var result = ShiftSolver.Solve(
            new[] { Emp("Selin", 2) },
            Need((0, Shift.Day, 1), (2, Shift.Day, 1), (4, Shift.Day, 1)));

        Assert.False(result.Success);
        Assert.Equal(4, result.Failure!.Day);
        Assert.Contains("Kapasite yetersiz", result.Failure.Note);
    }

    [Fact]
    public void LargeInfeasibleCase_FailsFastWithReport()
    {
        // 12 personel x 3 vardiya = 36 hak; ihtiyaç 7 x (4 + 2) = 42.
        var employees = Enumerable.Range(1, 12).Select(i => Emp($"P{i}", 3)).ToArray();
        var need = new Dictionary<(int, Shift), int>();
        for (int d = 0; d < 7; d++) { need[(d, Shift.Day)] = 4; need[(d, Shift.Night)] = 2; }

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var result = ShiftSolver.Solve(employees, need);
        sw.Stop();

        Assert.False(result.Success);
        Assert.NotNull(result.Failure);
        Assert.Contains("Kapasite yetersiz", result.Failure!.Note);
        Assert.True(sw.ElapsedMilliseconds < 1000, $"süre: {sw.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void Impossible_FridayNight_ReportsSlotAndRealReasons()
    {
        var employees = new[]
        {
            Emp("Ahmet", 5, (4, Shift.Night)),
            Emp("Zeynep", 0),
            Emp("Mert", 5),
        };
        // Cuma Gündüz 2 kişi: Zeynep limitte, yalnızca Ahmet ve Mert kalır; Mert Gece'de aynı gün kuralına takılır.
        var result = ShiftSolver.Solve(employees, Need((4, Shift.Day, 2), (4, Shift.Night, 1)));

        Assert.False(result.Success);
        var f = result.Failure!;
        Assert.Equal(4, f.Day);
        Assert.Equal(Shift.Night, f.Shift);
        Assert.Equal(1, f.Required);
        Assert.Empty(f.Eligible);
        Assert.Contains(new Rejection("Ahmet", "izinli"), f.Rejections);
        Assert.Contains(new Rejection("Zeynep", "haftalık limit doldu"), f.Rejections);
        Assert.Contains(new Rejection("Mert", "aynı gün Gündüz vardiyasına yazılı"), f.Rejections);
        Assert.Contains("Cuma Gece", f.SlotName);
    }

    [Fact]
    public void ZeroEmployees_FailsOnFirstRequiredSlot()
    {
        var result = ShiftSolver.Solve(Array.Empty<Employee>(), Need((0, Shift.Day, 1)));

        Assert.False(result.Success);
        Assert.Equal(0, result.Failure!.Day);
        Assert.Equal(Shift.Day, result.Failure.Shift);
        Assert.Empty(result.Failure.Eligible);
        Assert.Empty(result.Failure.Rejections);
    }

    [Fact]
    public void ZeroEmployees_NoRequirements_Succeeds()
    {
        var result = ShiftSolver.Solve(Array.Empty<Employee>(), new Dictionary<(int, Shift), int>());

        Assert.True(result.Success);
        Assert.All(result.Schedule!.Values, names => Assert.Empty(names));
    }

    [Fact]
    public void MinStaffLargerThanTeam_Fails()
    {
        var result = ShiftSolver.Solve(
            new[] { Emp("Selin", 5), Emp("Burak", 5) },
            Need((2, Shift.Night, 3)));

        Assert.False(result.Success);
        var f = result.Failure!;
        Assert.Equal(2, f.Day);
        Assert.Equal(Shift.Night, f.Shift);
        Assert.Equal(3, f.Required);
        Assert.Equal(2, f.Eligible.Count);
    }

    [Fact]
    public void Backtracks_WhenFirstCandidateLeavesNightUnfillable()
    {
        var result = ShiftSolver.Solve(
            new[] { Emp("Ayşe", 5), Emp("Ece", 5, (0, Shift.Night)) },
            Need((0, Shift.Day, 1), (0, Shift.Night, 1)));

        Assert.True(result.Success);
        Assert.Equal(new[] { "Ece" }, result.Schedule![(0, Shift.Day)]);
        Assert.Equal(new[] { "Ayşe" }, result.Schedule[(0, Shift.Night)]);
    }

    [Fact]
    public void SameDayDayAndNight_IsBlocked()
    {
        var result = ShiftSolver.Solve(
            new[] { Emp("Selin", 5) },
            Need((0, Shift.Day, 1), (0, Shift.Night, 1)));

        Assert.False(result.Success);
        var f = result.Failure!;
        Assert.Equal(0, f.Day);
        Assert.Equal(Shift.Night, f.Shift);
        Assert.Contains(new Rejection("Selin", "aynı gün Gündüz vardiyasına yazılı"), f.Rejections);
    }
}
