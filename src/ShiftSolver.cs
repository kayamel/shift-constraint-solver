namespace ShiftPlanner;

public static class ShiftSolver
{
    const int Slots = 14; // slot = day * 2 + (int)shift

    // Eksik anahtar = o vardiya için 0 kişi gerekir.
    public static SolveResult Solve(
        IReadOnlyList<Employee> employees,
        IReadOnlyDictionary<(int Day, Shift Shift), int> minStaff)
    {
        var need = new int[Slots];
        foreach (var (key, count) in minStaff) need[key.Day * 2 + (int)key.Shift] = count;

        var works = new bool[employees.Count, Slots];
        var load = new int[employees.Count];
        var chosen = new List<int>[Slots];
        FailureReport? deepest = null;
        int deepestSlot = -1;

        // Slot s-1 her zaman çakışan vardiyadır: tek slot için aynı gün Gündüz,
        // çift slot için önceki günün Gecesi (dinlenme kuralı).
        string? Reject(int e, int s)
        {
            var emp = employees[e];
            if (emp.Unavailable.Contains((s / 2, (Shift)(s % 2)))) return "izinli";
            if (load[e] >= emp.MaxShifts) return "haftalık limit doldu";
            if (s > 0 && works[e, s - 1])
                return s % 2 == 1 ? "aynı gün Gündüz vardiyasına yazılı" : "önceki gece vardiyasında (dinlenme kuralı)";
            return null;
        }

        FailureReport Snapshot(int s, string? note)
        {
            var eligible = new List<string>();
            var rejections = new List<Rejection>();
            for (int e = 0; e < employees.Count; e++)
            {
                var reason = Reject(e, s);
                if (reason == null) eligible.Add(employees[e].Name);
                else rejections.Add(new Rejection(employees[e].Name, reason));
            }
            return new FailureReport(s / 2, (Shift)(s % 2), need[s], eligible, rejections, note);
        }

        // En ileri ulaşılan çıkmaz kaydedilir: rapor, denenen yollar arasında en çok ilerleyenin
        // darboğazını gösterir. Nedenler o yoldaki önceki seçimlere bağlıdır.
        bool Fail(int s, string? note)
        {
            if (s > deepestSlot)
            {
                deepestSlot = s;
                deepest = Snapshot(s, note);
            }
            return false;
        }

        bool Fill(int s)
        {
            if (s == Slots) return true;

            // Kapasite budaması: kalan toplam vardiya hakkı, kalan ihtiyacı karşılamıyorsa bu dalda çözüm yoktur.
            // Raporlanan slot, birikimli ihtiyacın kapasiteyi ilk aştığı vardiyadır.
            int capacity = 0;
            for (int e = 0; e < employees.Count; e++) capacity += Math.Max(0, employees[e].MaxShifts - load[e]);
            int demand = 0;
            for (int t = s; t < Slots; t++)
            {
                demand += need[t];
                if (demand > capacity)
                    return Fail(t, $"Kapasite yetersiz: kalan toplam vardiya hakkı {capacity}, bu vardiyaya kadar gereken {demand}.");
            }

            var eligible = new List<int>();
            for (int e = 0; e < employees.Count; e++)
                if (Reject(e, s) == null) eligible.Add(e);

            if (eligible.Count < need[s]) return Fail(s, null);

            // Az yüklü adaylar önce denenir; çözümü daha erken bulmayı sağlar.
            return Pick(s, eligible.OrderBy(e => load[e]).ToList(), 0, new List<int>());
        }

        // Adaylardan need[s] kişilik kombinasyonları üretir; her tam kombinasyon için sonraki slota geçer, olmazsa geri alır.
        bool Pick(int s, List<int> eligible, int from, List<int> picked)
        {
            if (picked.Count == need[s])
            {
                foreach (var e in picked) { works[e, s] = true; load[e]++; }
                chosen[s] = new List<int>(picked);
                if (Fill(s + 1)) return true;
                foreach (var e in picked) { works[e, s] = false; load[e]--; }
                return false;
            }

            for (int i = from; i <= eligible.Count - (need[s] - picked.Count); i++)
            {
                picked.Add(eligible[i]);
                if (Pick(s, eligible, i + 1, picked)) return true;
                picked.RemoveAt(picked.Count - 1);
            }
            return false;
        }

        if (!Fill(0)) return new SolveResult(null, deepest);

        var schedule = new Dictionary<(int, Shift), IReadOnlyList<string>>();
        for (int s = 0; s < Slots; s++)
            schedule[(s / 2, (Shift)(s % 2))] = chosen[s].Select(e => employees[e].Name).ToList();
        return new SolveResult(schedule, null);
    }
}
