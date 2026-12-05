using ShiftPlanner;

Console.OutputEncoding = System.Text.Encoding.UTF8;

string[] dayNames = { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi", "Pazar" };

Employee Emp(string name, int max, params (int Day, Shift Shift)[] off) => new(name, max, off.ToHashSet());

Console.WriteLine("Senaryo 1: Geçerli haftalık çizelge");
Console.WriteLine();

var team = new[]
{
    Emp("Melisa", 5, (5, Shift.Day), (6, Shift.Day)),
    Emp("Esra", 5, (0, Shift.Night)),
    Emp("Zeynep", 5),
    Emp("Ayşe", 5, (2, Shift.Day), (2, Shift.Night)),
    Emp("Nisa", 5),
};
var weekly = new Dictionary<(int, Shift), int>();
for (int d = 0; d < 7; d++) { weekly[(d, Shift.Day)] = 2; weekly[(d, Shift.Night)] = 1; }

var ok = ShiftSolver.Solve(team, weekly);
if (!ok.Success)
{
    Console.WriteLine(ok.Failure);
    return 1;
}

Console.WriteLine($"{"Gün",-11}{"Gündüz",-20}{"Gece",-12}");
for (int d = 0; d < 7; d++)
    Console.WriteLine($"{dayNames[d],-11}{string.Join(", ", ok.Schedule![(d, Shift.Day)]),-20}{string.Join(", ", ok.Schedule[(d, Shift.Night)]),-12}");

Console.WriteLine();
Console.WriteLine("Haftalık vardiya sayısı:");
foreach (var e in team)
{
    int count = ok.Schedule!.Values.Count(names => names.Contains(e.Name));
    Console.WriteLine($"  {e.Name,-8}{count} / {e.MaxShifts}");
}

Console.WriteLine();
Console.WriteLine("Senaryo 2: Cuma Gece vardiyası doldurulamıyor");
Console.WriteLine();

// Cuma Gündüz 4 kişi gerektirir; Melisa ve Esra Cuma Gece izinli. Gece için en fazla bir kişi kalır, 2 gerekir.
var team2 = new[]
{
    Emp("Melisa", 5, (4, Shift.Night)),
    Emp("Esra", 5, (4, Shift.Night)),
    Emp("Zeynep", 5),
    Emp("Ayşe", 5),
    Emp("Nisa", 5),
};
var tight = new Dictionary<(int, Shift), int>();
for (int d = 0; d < 4; d++) tight[(d, Shift.Day)] = 2;
tight[(4, Shift.Day)] = 4;
tight[(4, Shift.Night)] = 2;

var fail = ShiftSolver.Solve(team2, tight);
Console.WriteLine(fail.Success ? "Beklenmeyen: çözüm bulundu." : fail.Failure!.ToString());

Console.WriteLine();
Console.WriteLine("Senaryo 3: Geri izleme (backtracking)");
Console.WriteLine();
Console.WriteLine("Başlangıç: Pazartesi Gündüz 1 kişi, Pazartesi Gece 1 kişi gerekli.");
Console.WriteLine("  Ayşe: Pazartesi Gündüz ve Gece uygun (aday listesinde ilk sırada).");
Console.WriteLine("  Ece : yalnızca Pazartesi Gündüz uygun (Gece izinli).");
Console.WriteLine("Çözücü önce Gündüz'e Ayşe'yi dener; Gece'ye kimse kalmaz, geri dönüp Ece'yi dener.");
Console.WriteLine();

var bt = ShiftSolver.Solve(
    new[] { Emp("Ayşe", 5), Emp("Ece", 5, (0, Shift.Night)) },
    new Dictionary<(int, Shift), int> { [(0, Shift.Day)] = 1, [(0, Shift.Night)] = 1 });
if (!bt.Success)
{
    Console.WriteLine(bt.Failure);
    return 1;
}
Console.WriteLine($"Pazartesi Gündüz -> {string.Join(", ", bt.Schedule![(0, Shift.Day)])}");
Console.WriteLine($"Pazartesi Gece   -> {string.Join(", ", bt.Schedule[(0, Shift.Night)])}");
return fail.Success ? 1 : 0;
