using ShiftPlanner;

Console.OutputEncoding = System.Text.Encoding.UTF8;

string[] dayNames = { "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi", "Pazar" };

Employee Emp(string name, int max, params (int Day, Shift Shift)[] off) => new(name, max, off.ToHashSet());

Console.WriteLine("Senaryo 1: Geçerli haftalık çizelge");
Console.WriteLine();

var team = new[]
{
    Emp("Selin", 5, (5, Shift.Day), (6, Shift.Day)),
    Emp("Burak", 5, (0, Shift.Night)),
    Emp("Deniz", 5),
    Emp("Kerem", 5, (2, Shift.Day), (2, Shift.Night)),
    Emp("Melih", 5),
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

// Cuma Gündüz 4 kişi gerektirir; Selin ve Burak Cuma Gece izinli. Gece için en fazla bir kişi kalır, 2 gerekir.
var team2 = new[]
{
    Emp("Selin", 5, (4, Shift.Night)),
    Emp("Burak", 5, (4, Shift.Night)),
    Emp("Deniz", 5),
    Emp("Kerem", 5),
    Emp("Melih", 5),
};
var tight = new Dictionary<(int, Shift), int>();
for (int d = 0; d < 4; d++) tight[(d, Shift.Day)] = 2;
tight[(4, Shift.Day)] = 4;
tight[(4, Shift.Night)] = 2;

var fail = ShiftSolver.Solve(team2, tight);
Console.WriteLine(fail.Success ? "Beklenmeyen: çözüm bulundu." : fail.Failure!.ToString());
return fail.Success ? 1 : 0;
