namespace ShiftPlanner;

public enum Shift { Day = 0, Night = 1 }

// Day: 0 = Pazartesi ... 6 = Pazar
public record Employee(string Name, int MaxShifts, IReadOnlySet<(int Day, Shift Shift)> Unavailable);

public record Rejection(string Employee, string Reason);

public record FailureReport(
    int Day,
    Shift Shift,
    int Required,
    IReadOnlyList<string> Eligible,
    IReadOnlyList<Rejection> Rejections,
    string? Note = null)
{
    static readonly string[] DayNames = { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi", "Pazar" };

    public string SlotName => $"{DayNames[Day]} {(Shift == Shift.Day ? "Gündüz" : "Gece")}";

    public override string ToString() =>
        $"{SlotName} doldurulamadı: {Required} kişi gerekli, {Eligible.Count} uygun aday var." +
        (Note == null ? "" : $"{Environment.NewLine}  {Note}") +
        string.Concat(Rejections.Select(r => $"{Environment.NewLine}  {r.Employee}: {r.Reason}"));
}

public record SolveResult(
    IReadOnlyDictionary<(int Day, Shift Shift), IReadOnlyList<string>>? Schedule,
    FailureReport? Failure)
{
    public bool Success => Schedule != null;
}
