using System.Globalization;

namespace AdAgency;

/// <summary>Бизнес-правила агентства: проверки и операции над данными.</summary>
public class AgencyService
{
    private readonly Storage _storage;

    public AgencyService(Storage storage) => _storage = storage;

    private Database Db => _storage.Db;

    public IReadOnlyList<Billboard> Billboards => Db.Billboards;
    public IReadOnlyList<Tenant> Tenants => Db.Tenants;
    public IReadOnlyList<Contract> Contracts => Db.Contracts;

    public Billboard? FindBillboard(string reg) =>
        Db.Billboards.FirstOrDefault(b => b.RegNumber.Equals(reg, StringComparison.OrdinalIgnoreCase));

    public Tenant? FindTenant(string inn) => Db.Tenants.FirstOrDefault(t => t.Inn == inn);

    public Contract? FindContract(string number) =>
        Db.Contracts.FirstOrDefault(c => c.Number.Equals(number, StringComparison.OrdinalIgnoreCase));

    // ---------- проверки формата ----------

    public static bool IsDigits(string s, int length) => s.Length == length && s.All(char.IsDigit);

    /// <summary>Телефон: ровно 11 цифр, допустимы пробелы, +, -, скобки.</summary>
    public static bool IsPhone(string s) =>
        s.Count(char.IsDigit) == 11 && s.All(c => char.IsDigit(c) || " +-()".Contains(c));

    // ---------- щиты ----------

    public string? AddBillboard(Billboard b)
    {
        if (string.IsNullOrWhiteSpace(b.RegNumber)) return "Не указан регистрационный номер.";
        if (FindBillboard(b.RegNumber) != null) return "Щит с таким номером уже существует.";
        if (string.IsNullOrWhiteSpace(b.District) || string.IsNullOrWhiteSpace(b.Address))
            return "Укажите район и адрес щита.";
        if (b.UsableArea <= 0) return "Полезная площадь должна быть больше нуля.";

        Db.Billboards.Add(b);
        _storage.Save();
        return null;
    }

    public bool IsBillboardUsed(string reg) =>
        Db.Contracts.Any(c => c.Rentals.Any(r => r.BillboardRegNumber.Equals(reg, StringComparison.OrdinalIgnoreCase)));

    /// <summary>Меняет данные щита (регистрационный номер не меняется — на него ссылаются договоры).</summary>
    public string? UpdateBillboard(Billboard changed)
    {
        var b = FindBillboard(changed.RegNumber);
        if (b == null) return "Щит не найден.";
        if (string.IsNullOrWhiteSpace(changed.District) || string.IsNullOrWhiteSpace(changed.Address))
            return "Укажите район и адрес щита.";
        if (changed.UsableArea <= 0) return "Полезная площадь должна быть больше нуля.";

        b.District = changed.District;
        b.Address = changed.Address;
        b.LocationDescription = changed.LocationDescription;
        b.UsableArea = changed.UsableArea;
        _storage.Save();
        return null;
    }

    public string? RemoveBillboard(string reg)
    {
        var b = FindBillboard(reg);
        if (b == null) return "Щит не найден.";
        if (IsBillboardUsed(reg)) return "Щит указан в договорах — удалить его нельзя.";

        Db.Billboards.Remove(b);
        _storage.Save();
        return null;
    }

    // ---------- арендаторы ----------

    private static string? CheckTenantFields(Tenant t)
    {
        if (string.IsNullOrWhiteSpace(t.Name)) return "Не указано название арендатора.";
        if (string.IsNullOrWhiteSpace(t.LegalAddress)) return "Не указан юридический адрес.";
        if (string.IsNullOrWhiteSpace(t.DirectorName)) return "Не указан руководитель.";
        if (string.IsNullOrWhiteSpace(t.ContactPerson)) return "Не указано ответственное лицо.";
        if (string.IsNullOrWhiteSpace(t.Bank)) return "Не указан банк.";
        if (!IsPhone(t.DirectorPhone)) return "Телефон руководителя: нужно 11 цифр.";
        if (!IsPhone(t.ContactPhone)) return "Телефон ответственного лица: нужно 11 цифр.";
        if (!IsDigits(t.AccountNumber, 20)) return "Номер счёта должен состоять из 20 цифр.";
        return null;
    }

    public string? AddTenant(Tenant t)
    {
        int innLength = t.Status == LegalForm.ИП ? 12 : 10;
        if (!IsDigits(t.Inn, innLength)) return $"ИНН должен состоять из {innLength} цифр.";
        if (FindTenant(t.Inn) != null) return "Арендатор с таким ИНН уже есть.";

        var error = CheckTenantFields(t);
        if (error != null) return error;

        Db.Tenants.Add(t);
        _storage.Save();
        return null;
    }

    /// <summary>Меняет данные арендатора (ИНН и правовая форма не меняются).</summary>
    public string? UpdateTenant(Tenant changed)
    {
        var t = FindTenant(changed.Inn);
        if (t == null) return "Арендатор не найден.";

        changed.Status = t.Status;
        var error = CheckTenantFields(changed);
        if (error != null) return error;

        t.Name = changed.Name;
        t.LegalAddress = changed.LegalAddress;
        t.DirectorName = changed.DirectorName;
        t.DirectorPhone = changed.DirectorPhone;
        t.ContactPerson = changed.ContactPerson;
        t.ContactPhone = changed.ContactPhone;
        t.Bank = changed.Bank;
        t.AccountNumber = changed.AccountNumber;
        _storage.Save();
        return null;
    }

    public string? RemoveTenant(string inn)
    {
        var t = FindTenant(inn);
        if (t == null) return "Арендатор не найден.";
        if (Db.Contracts.Any(c => c.TenantInn == inn)) return "У арендатора есть договоры — удалить его нельзя.";

        Db.Tenants.Remove(t);
        _storage.Save();
        return null;
    }

    // ---------- занятость щитов ----------

    private static bool Overlaps(DateTime s1, DateTime e1, DateTime s2, DateTime e2) => s1 <= e2 && s2 <= e1;

    /// <summary>Договор и строка, которые занимают щит в указанный период (или null).</summary>
    public (Contract Contract, RentalLine Line)? FindBusy(string reg, DateTime start, DateTime end)
    {
        foreach (var c in Db.Contracts)
            foreach (var r in c.Rentals)
                if (r.BillboardRegNumber.Equals(reg, StringComparison.OrdinalIgnoreCase)
                    && Overlaps(start, end, r.Start, r.End))
                    return (c, r);
        return null;
    }

    /// <summary>Щиты, свободные на весь период. pending — строки договора, который ещё не сохранён.</summary>
    public List<Billboard> FreeBillboards(DateTime start, DateTime end, IEnumerable<RentalLine>? pending = null)
    {
        var pend = pending?.ToList() ?? new List<RentalLine>();
        return Db.Billboards
            .Where(b => FindBusy(b.RegNumber, start, end) == null
                        && !pend.Any(p => p.BillboardRegNumber.Equals(b.RegNumber, StringComparison.OrdinalIgnoreCase)
                                          && Overlaps(start, end, p.Start, p.End)))
            .ToList();
    }

    public string StatusOn(Billboard b, DateTime day)
    {
        var lines = Db.Contracts
            .SelectMany(c => c.Rentals.Select(r => (Contract: c, Line: r)))
            .Where(x => x.Line.BillboardRegNumber.Equals(b.RegNumber, StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.Line.Start)
            .ToList();

        var ru = CultureInfo.GetCultureInfo("ru-RU");
        var current = lines.FirstOrDefault(x => x.Line.Start <= day && day <= x.Line.End);
        if (current.Contract != null)
            return $"Занят до {current.Line.End.ToString("dd.MM.yyyy", ru)} ({current.Contract.Number})";

        var next = lines.FirstOrDefault(x => x.Line.Start > day);
        return next.Contract != null
            ? $"Свободен (бронь с {next.Line.Start.ToString("dd.MM.yyyy", ru)})"
            : "Свободен";
    }

    // ---------- договоры ----------

    public List<string> Validate(Contract c)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(c.Number)) errors.Add("Не указан номер договора.");
        else if (FindContract(c.Number) != null) errors.Add($"Договор № {c.Number} уже существует.");

        if (c.SignDate.Year < 2000) errors.Add("Не указана дата подписания.");
        if (string.IsNullOrWhiteSpace(c.Responsible)) errors.Add("Не указан ответственный от агентства.");
        if (FindTenant(c.TenantInn) == null) errors.Add("Арендатор не найден.");
        if (c.Rentals.Count == 0) errors.Add("В договоре нет ни одного щита.");

        for (int i = 0; i < c.Rentals.Count; i++)
        {
            var r = c.Rentals[i];
            string prefix = $"Щит {r.BillboardRegNumber}: ";

            if (FindBillboard(r.BillboardRegNumber) == null) { errors.Add(prefix + "щит не найден."); continue; }
            if (r.End < r.Start) errors.Add(prefix + "конец аренды раньше начала.");
            if (r.RentCost < 0) errors.Add(prefix + "отрицательная стоимость.");

            var busy = FindBusy(r.BillboardRegNumber, r.Start, r.End);
            if (busy is { } b)
                errors.Add(prefix + $"уже сдан по договору № {b.Contract.Number} ({b.Line.Start:dd.MM.yyyy}–{b.Line.End:dd.MM.yyyy}).");

            for (int j = i + 1; j < c.Rentals.Count; j++)
            {
                var o = c.Rentals[j];
                if (o.BillboardRegNumber.Equals(r.BillboardRegNumber, StringComparison.OrdinalIgnoreCase)
                    && Overlaps(r.Start, r.End, o.Start, o.End))
                    errors.Add(prefix + "в договоре повторяется с пересекающимися сроками.");
            }
        }

        if (c.Works.Any(w => w.Cost < 0)) errors.Add("В перечне работ есть отрицательная стоимость.");
        if (c.Works.Any(w => string.IsNullOrWhiteSpace(w.Description))) errors.Add("В перечне работ есть позиция без названия.");
        return errors;
    }

    public List<string> AddContract(Contract c)
    {
        var errors = Validate(c);
        if (errors.Count > 0) return errors;

        Db.Contracts.Add(c);
        _storage.Save();
        return errors;
    }

    public bool RemoveContract(string number)
    {
        var c = FindContract(number);
        if (c == null) return false;

        Db.Contracts.Remove(c);
        _storage.Save();
        return true;
    }
}
