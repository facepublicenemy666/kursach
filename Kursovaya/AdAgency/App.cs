using System.Globalization;

namespace AdAgency;

/// <summary>Консольное меню приложения.</summary>
public class App
{
    private readonly AgencyService _svc;
    private readonly ReportService _reports;
    private readonly PhotoStore _photos;

    public App(AgencyService svc, ReportService reports, PhotoStore photos)
    {
        _svc = svc;
        _reports = reports;
        _photos = photos;
    }

    public void Run()
    {
        while (true)
        {
            Ui.Clear();
            Ui.Banner();
            switch (Ui.Menu("Главное меню", "Выход",
                        "Рекламные щиты", "Арендаторы", "Договоры аренды", "Занятость щитов", "Отчёты"))
            {
                case 1: BillboardsMenu(); break;
                case 2: TenantsMenu(); break;
                case 3: ContractsMenu(); break;
                case 4: Occupancy(); Ui.Pause(); break;
                case 5: ReportsMenu(); break;
                case 0: return;
            }
        }
    }

    // ================= общие помощники =================

    /// <summary>Поле при редактировании: пустой ввод оставляет старое значение.</summary>
    private static string Keep(string label, string current, Func<string, string?>? validate = null)
    {
        var s = Ui.Ask($"{label} [{current}]", required: false, validate: validate);
        return s.Length == 0 ? current : s;
    }

    private static string? PhoneCheck(string s) =>
        AgencyService.IsPhone(s) ? null : "Телефон: 11 цифр, например +7 (913) 000-11-22.";

    private static string? AccountCheck(string s) =>
        AgencyService.IsDigits(s, 20) ? null : "Нужно ровно 20 цифр.";

    private (DateTime Start, DateTime End) AskPeriod()
    {
        var start = Ui.AskDate("Начало (дд.мм.гггг)");
        while (true)
        {
            var end = Ui.AskDate("Конец  (дд.мм.гггг)");
            if (end >= start) return (start, end);
            Ui.Err("  Конец не может быть раньше начала.");
        }
    }

    // ================= щиты =================

    private void BillboardsMenu()
    {
        while (true)
        {
            Ui.Clear();
            var choice = Ui.Menu("Рекламные щиты", "Назад",
                "Список щитов", "Добавить щит", "Свободные щиты на период", "Изменить щит", "Удалить щит");
            if (choice == 0) return;

            switch (choice)
            {
                case 1: Ui.Title("Все щиты"); PrintBillboards(_svc.Billboards); break;
                case 2: AddBillboard(); break;
                case 3: FreeOnPeriod(); break;
                case 4: EditBillboard(); break;
                case 5: DeleteBillboard(); break;
            }
            Ui.Pause();
        }
    }

    private static void PrintBillboards(IEnumerable<Billboard> billboards) =>
        Ui.Table(
            new[] { "Рег. №", "Район", "Адрес", "Описание местоположения", "Площадь, м²" },
            billboards.Select(b => new[]
            {
                b.RegNumber, b.District, b.Address, b.LocationDescription,
                b.UsableArea.ToString("0.##", Ui.Ru)
            }).ToList());

    private void AddBillboard()
    {
        Ui.Title("Новый рекламный щит");
        var b = new Billboard
        {
            RegNumber = Ui.Ask("Регистрационный номер",
                validate: s => _svc.FindBillboard(s) != null ? "Щит с таким номером уже есть." : null),
            District = Ui.Ask("Район города"),
            Address = Ui.Ask("Точный адрес"),
            LocationDescription = Ui.Ask("Описание местоположения"),
            UsableArea = (double)Ui.AskDecimal("Полезная площадь, м²", 0.1m)
        };

        var error = _svc.AddBillboard(b);
        if (error == null) Ui.Ok("Щит добавлен.");
        else Ui.Err("  " + error);
    }

    private Billboard? PickBillboard()
    {
        if (_svc.Billboards.Count == 0) { Ui.Info("  Щитов пока нет."); return null; }
        PrintBillboards(_svc.Billboards);
        var reg = Ui.Ask("Регистрационный номер щита",
            validate: s => _svc.FindBillboard(s) == null ? "Щит не найден." : null);
        return _svc.FindBillboard(reg);
    }

    private void EditBillboard()
    {
        Ui.Title("Изменение щита (Enter — оставить как есть)");
        var b = PickBillboard();
        if (b == null) return;

        Console.WriteLine();
        var changed = new Billboard
        {
            RegNumber = b.RegNumber,
            District = Keep("Район", b.District),
            Address = Keep("Адрес", b.Address),
            LocationDescription = Keep("Описание местоположения", b.LocationDescription)
        };

        var area = Keep("Полезная площадь, м²", b.UsableArea.ToString("0.##", Ui.Ru),
            v => decimal.TryParse(v.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) && d > 0
                ? null : "Нужно число больше нуля.");
        changed.UsableArea = double.Parse(area.Replace(',', '.'), CultureInfo.InvariantCulture);

        var error = _svc.UpdateBillboard(changed);
        if (error == null) Ui.Ok("Данные щита обновлены.");
        else Ui.Err("  " + error);
    }

    private void DeleteBillboard()
    {
        Ui.Title("Удаление щита");
        var b = PickBillboard();
        if (b == null) return;
        if (!Ui.Confirm($"Удалить щит {b.RegNumber}")) { Ui.Info("  Отменено."); return; }

        var error = _svc.RemoveBillboard(b.RegNumber);
        if (error == null) Ui.Ok("Щит удалён.");
        else Ui.Err("  " + error);
    }

    private void FreeOnPeriod()
    {
        Ui.Title("Свободные щиты на период");
        var (start, end) = AskPeriod();
        Console.WriteLine();
        PrintBillboards(_svc.FreeBillboards(start, end));
    }

    private void Occupancy()
    {
        Ui.Title("Занятость щитов");
        var day = Ui.AskDate("На дату (Enter — сегодня)", DateTime.Today);
        Console.WriteLine();
        Ui.Table(
            new[] { "Рег. №", "Район", "Адрес", "Площадь, м²", $"Статус на {Ui.Date(day)}" },
            _svc.Billboards.Select(b => new[]
            {
                b.RegNumber, b.District, b.Address,
                b.UsableArea.ToString("0.##", Ui.Ru), _svc.StatusOn(b, day)
            }).ToList(), 48);
    }

    // ================= арендаторы =================

    private void TenantsMenu()
    {
        while (true)
        {
            Ui.Clear();
            var choice = Ui.Menu("Арендаторы", "Назад",
                "Список арендаторов", "Добавить арендатора", "Карточка арендатора",
                "Изменить данные арендатора", "Удалить арендатора");
            if (choice == 0) return;

            switch (choice)
            {
                case 1: Ui.Title("Арендаторы"); PrintTenants(); break;
                case 2: AddTenant(); break;
                case 3: TenantCard(); break;
                case 4: EditTenant(); break;
                case 5: DeleteTenant(); break;
            }
            Ui.Pause();
        }
    }

    private void PrintTenants()
    {
        var rows = _svc.Tenants.Select((t, i) => new[]
        {
            (i + 1).ToString(), t.Inn, t.Title, t.DirectorName, t.DirectorPhone, t.ContactPerson, t.ContactPhone
        }).ToList();

        Ui.Table(new[] { "№", "ИНН", "Арендатор", "Руководитель", "Тел. руководителя", "Ответственный", "Тел. ответств." },
            rows, 30);
    }

    private Tenant? PickTenant()
    {
        if (_svc.Tenants.Count == 0) { Ui.Info("  Арендаторов пока нет."); return null; }
        PrintTenants();
        var n = Ui.AskInt("Номер арендатора", 1, _svc.Tenants.Count);
        return _svc.Tenants[n - 1];
    }

    private void TenantCard()
    {
        var t = PickTenant();
        if (t == null) return;

        Ui.Title(t.Title);
        Ui.Field("ИНН", t.Inn);
        Ui.Field("Юридический адрес", t.LegalAddress);
        Ui.Field("Руководитель", $"{t.DirectorName}, {t.DirectorPhone}");
        Ui.Field("Ответственное лицо", $"{t.ContactPerson}, {t.ContactPhone}");
        Ui.Field("Банк", t.Bank);
        Ui.Field("Номер счёта", t.AccountNumber);

        var contracts = _svc.Contracts.Where(c => c.TenantInn == t.Inn).ToList();
        Ui.Field("Договоров", $"{contracts.Count} на сумму {Ui.Money(contracts.Sum(c => c.TotalCost))}");
    }

    private Tenant? AddTenant()
    {
        Ui.Title("Новый арендатор");

        Console.WriteLine("  Статус:");
        var status = Ui.AskEnum<LegalForm>("Выбор");
        bool isIp = status == LegalForm.ИП;
        int innLength = isIp ? 12 : 10;

        var t = new Tenant
        {
            Status = status,
            Name = Ui.Ask(isIp ? "ФИО предпринимателя" : "Название (без формы и кавычек)"),
            LegalAddress = Ui.Ask("Юридический адрес"),
            DirectorName = Ui.Ask("ФИО руководителя"),
            DirectorPhone = Ui.Ask("Телефон руководителя", validate: PhoneCheck),
            ContactPerson = Ui.Ask("Ответственное лицо (ФИО)"),
            ContactPhone = Ui.Ask("Телефон ответственного лица", validate: PhoneCheck),
            Bank = Ui.Ask("Банк арендатора"),
            AccountNumber = Ui.Ask("Номер счёта (20 цифр)", validate: AccountCheck),
            Inn = Ui.Ask($"ИНН ({innLength} цифр)",
                validate: s => !AgencyService.IsDigits(s, innLength) ? $"Нужно ровно {innLength} цифр."
                             : _svc.FindTenant(s) != null ? "Арендатор с таким ИНН уже есть." : null)
        };

        var error = _svc.AddTenant(t);
        if (error != null) { Ui.Err("  " + error); return null; }

        Ui.Ok("Арендатор добавлен.");
        return t;
    }

    private void EditTenant()
    {
        Ui.Title("Изменение арендатора (Enter — оставить как есть)");
        var t = PickTenant();
        if (t == null) return;

        Console.WriteLine();
        Ui.Info("  ИНН и правовую форму изменить нельзя.");
        var changed = new Tenant
        {
            Inn = t.Inn,
            Status = t.Status,
            Name = Keep("Название", t.Name),
            LegalAddress = Keep("Юридический адрес", t.LegalAddress),
            DirectorName = Keep("ФИО руководителя", t.DirectorName),
            DirectorPhone = Keep("Телефон руководителя", t.DirectorPhone, PhoneCheck),
            ContactPerson = Keep("Ответственное лицо", t.ContactPerson),
            ContactPhone = Keep("Телефон ответственного лица", t.ContactPhone, PhoneCheck),
            Bank = Keep("Банк", t.Bank),
            AccountNumber = Keep("Номер счёта", t.AccountNumber, AccountCheck)
        };

        var error = _svc.UpdateTenant(changed);
        if (error == null) Ui.Ok("Данные арендатора обновлены.");
        else Ui.Err("  " + error);
    }

    private void DeleteTenant()
    {
        Ui.Title("Удаление арендатора");
        var t = PickTenant();
        if (t == null) return;
        if (!Ui.Confirm($"Удалить арендатора {t.Title}")) { Ui.Info("  Отменено."); return; }

        var error = _svc.RemoveTenant(t.Inn);
        if (error == null) Ui.Ok("Арендатор удалён.");
        else Ui.Err("  " + error);
    }

    // ================= договоры =================

    private void ContractsMenu()
    {
        while (true)
        {
            Ui.Clear();
            var choice = Ui.Menu("Договоры аренды", "Назад",
                "Список договоров", "Оформить договор", "Карточка договора",
                "Договоры арендатора", "Удалить договор");
            if (choice == 0) return;

            switch (choice)
            {
                case 1: Ui.Title("Договоры"); PrintContracts(_svc.Contracts); break;
                case 2: CreateContract(); break;
                case 3: OpenContract(); break;
                case 4: ContractsOfTenant(); break;
                case 5: DeleteContract(); break;
            }
            Ui.Pause();
        }
    }

    private void PrintContracts(IEnumerable<Contract> contracts) =>
        Ui.Table(
            new[] { "№ договора", "Дата", "Арендатор", "Щитов", "Вид оплаты", "Ответственный", "Стоимость" },
            contracts.Select(c => new[]
            {
                c.Number, Ui.Date(c.SignDate), _svc.FindTenant(c.TenantInn)?.Title ?? "—",
                c.Rentals.Count.ToString(), c.Payment.ToString(), c.Responsible, Ui.Money(c.TotalCost)
            }).ToList(), 30);

    private Contract? PickContract()
    {
        if (_svc.Contracts.Count == 0) { Ui.Info("  Договоров пока нет."); return null; }
        PrintContracts(_svc.Contracts);
        var number = Ui.Ask("Номер договора",
            validate: s => _svc.FindContract(s) == null ? "Договор не найден." : null);
        return _svc.FindContract(number);
    }

    private void OpenContract()
    {
        var c = PickContract();
        if (c != null) ShowContract(c);
    }

    private void ContractsOfTenant()
    {
        Ui.Title("Договоры арендатора");
        var t = PickTenant();
        if (t == null) return;

        Console.WriteLine();
        PrintContracts(_svc.Contracts.Where(c => c.TenantInn == t.Inn));
    }

    private void DeleteContract()
    {
        var c = PickContract();
        if (c == null) return;
        if (!Ui.Confirm($"Удалить договор № {c.Number}? Щиты освободятся")) { Ui.Info("  Отменено."); return; }
        _svc.RemoveContract(c.Number);
        Ui.Ok("Договор удалён.");
    }

    private Tenant? ChooseTenant()
    {
        if (_svc.Tenants.Count == 0)
        {
            Ui.Info("  Арендаторов пока нет — создадим нового.");
            return AddTenant();
        }

        PrintTenants();
        var n = Ui.AskInt("Номер арендатора (0 — новый)", 0, _svc.Tenants.Count);
        return n == 0 ? AddTenant() : _svc.Tenants[n - 1];
    }

    private void CreateContract()
    {
        Ui.Title("Новый договор аренды");

        var tenant = ChooseTenant();
        if (tenant == null) { Ui.Err("Отменено: арендатор не выбран."); return; }
        Ui.Ok($"  Арендатор: {tenant.Title}");
        Console.WriteLine();

        var c = new Contract { TenantInn = tenant.Inn };
        c.Number = Ui.Ask("Номер договора",
            validate: s => _svc.FindContract(s) != null ? "Договор с таким номером уже есть." : null);
        c.SignDate = Ui.AskDate("Дата подписания (Enter — сегодня)", DateTime.Today);
        c.Responsible = Ui.Ask("Ответственный от агентства (ФИО)");
        Console.WriteLine("  Вид оплаты:");
        c.Payment = Ui.AskEnum<PaymentType>("Выбор");
        c.AdditionalTerms = Ui.Ask("Дополнительные условия (Enter — нет)", required: false);

        AddRentals(c);
        if (c.Rentals.Count == 0) { Ui.Err("Отменено: в договоре нет ни одного щита."); return; }

        Console.WriteLine();
        if (Ui.Confirm("Нужно изготовление рекламы?")) AddWorks(c);

        ShowContract(c);
        Console.WriteLine();
        if (!Ui.Confirm("Сохранить договор?")) { Ui.Info("  Не сохранено."); return; }

        var errors = _svc.Validate(c);
        if (errors.Count > 0)
        {
            foreach (var e in errors) Ui.Err("  • " + e);
            return;
        }

        // фото копируем в папку программы только когда договор точно сохраняется
        foreach (var r in c.Rentals.Where(r => r.PhotoPath.Length > 0))
            r.PhotoPath = _photos.Save(r.PhotoPath, c.Number, r.BillboardRegNumber);

        _svc.AddContract(c);
        Ui.Ok("Договор сохранён.");
    }

    private void AddRentals(Contract c)
    {
        Ui.Title("Арендуемые щиты");
        while (true)
        {
            Ui.Info("  Срок аренды щита:");
            var (start, end) = AskPeriod();

            var free = _svc.FreeBillboards(start, end, c.Rentals);
            if (free.Count == 0)
            {
                Ui.Err("  На этот период свободных щитов нет.");
                if (Ui.Confirm("Попробовать другой период?")) continue;
                break;
            }

            Console.WriteLine();
            PrintBillboards(free);
            var reg = Ui.Ask("Регистрационный номер щита",
                validate: s => free.Any(b => b.RegNumber.Equals(s, StringComparison.OrdinalIgnoreCase))
                    ? null : "Такого щита нет среди свободных.");

            var line = new RentalLine
            {
                BillboardRegNumber = _svc.FindBillboard(reg)!.RegNumber,
                Start = start,
                End = end,
                RentCost = Ui.AskDecimal("Стоимость аренды, ₽")
            };

            while (true)
            {
                var photo = Ui.Ask("Фото щита с рекламой — путь к файлу (Enter — позже)", required: false);
                if (photo.Length == 0) break;

                var error = _photos.Validate(photo);
                if (error == null) { line.PhotoPath = photo; break; }
                Ui.Err("  " + error);
            }

            c.Rentals.Add(line);
            Ui.Ok("  Щит добавлен в договор.");

            if (!Ui.Confirm("Добавить ещё щит?")) break;
            Console.WriteLine();
        }
    }

    private static void AddWorks(Contract c)
    {
        Ui.Title("Работы по изготовлению рекламы");
        do
        {
            c.Works.Add(new AdWork
            {
                Description = Ui.Ask("Наименование работы"),
                Cost = Ui.AskDecimal("Стоимость, ₽")
            });
        } while (Ui.Confirm("Добавить ещё позицию?"));
    }

    private void ShowContract(Contract c)
    {
        Ui.Title($"Договор № {c.Number} от {Ui.Date(c.SignDate)}");

        var tenant = _svc.FindTenant(c.TenantInn);
        Ui.Field("Арендатор", tenant?.Title ?? "—");
        Ui.Field("ИНН", c.TenantInn);
        Ui.Field("Ответственный", c.Responsible);
        Ui.Field("Вид оплаты", c.Payment.ToString());
        Ui.Field("Дополнительные условия", string.IsNullOrWhiteSpace(c.AdditionalTerms) ? "—" : c.AdditionalTerms);

        Console.WriteLine();
        Console.WriteLine("  Арендуемые щиты:");
        Ui.Table(
            new[] { "№", "Щит", "Адрес", "Начало", "Конец", "Дней", "Стоимость аренды", "Фото" },
            c.Rentals.Select((r, i) => new[]
            {
                (i + 1).ToString(), r.BillboardRegNumber,
                _svc.FindBillboard(r.BillboardRegNumber)?.Address ?? "—",
                Ui.Date(r.Start), Ui.Date(r.End), ((r.End - r.Start).Days + 1).ToString(),
                Ui.Money(r.RentCost),
                string.IsNullOrWhiteSpace(r.PhotoPath) ? "—" : Path.GetFileName(r.PhotoPath)
            }).ToList());

        if (c.Works.Count > 0)
        {
            Console.WriteLine();
            Console.WriteLine("  Работы по изготовлению рекламы:");
            Ui.Table(
                new[] { "№", "Наименование", "Стоимость" },
                c.Works.Select((w, i) => new[] { (i + 1).ToString(), w.Description, Ui.Money(w.Cost) }).ToList());
        }

        Console.WriteLine();
        Ui.Field("Аренда", Ui.Money(c.RentTotal));
        Ui.Field("Изготовление рекламы", Ui.Money(c.WorksTotal));
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"  {"ИТОГО по договору",-26}{Ui.Money(c.TotalCost)}");
        Console.ResetColor();
    }

    // ================= отчёты =================

    private void ReportsMenu()
    {
        while (true)
        {
            Ui.Clear();
            var choice = Ui.Menu("Отчёты", "Назад",
                "Выручка по арендаторам за период",
                "Загрузка щитов по районам",
                "Аренды, которые скоро заканчиваются");
            if (choice == 0) return;

            switch (choice)
            {
                case 1: RevenueReport(); break;
                case 2: DistrictReport(); break;
                case 3: ExpiringReport(); break;
            }
            Ui.Pause();
        }
    }

    private void RevenueReport()
    {
        Ui.Title("Выручка по договорам, подписанным за период");
        var (from, to) = AskPeriod();
        var rows = _reports.Revenue(from, to);

        Console.WriteLine();
        Ui.Table(
            new[] { "Арендатор", "Договоров", "Аренда", "Реклама", "Итого" },
            rows.Select(r => new[]
            {
                r.Tenant, r.Contracts.ToString(), Ui.Money(r.Rent), Ui.Money(r.Works), Ui.Money(r.Total)
            }).ToList());

        if (rows.Count > 0)
            Ui.Field("Всего за период", Ui.Money(rows.Sum(r => r.Total)));
    }

    private void DistrictReport()
    {
        Ui.Title("Загрузка щитов по районам");
        var day = Ui.AskDate("На дату (Enter — сегодня)", DateTime.Today);
        var rows = _reports.DistrictLoad(day);

        Console.WriteLine();
        Ui.Table(
            new[] { "Район", "Всего щитов", "Занято", "Свободно", $"Загрузка на {Ui.Date(day)}" },
            rows.Select(r => new[]
            {
                r.District, r.Total.ToString(), r.Busy.ToString(), r.Free.ToString(),
                $"{(double)r.Busy / r.Total:P0}"
            }).ToList());
    }

    private void ExpiringReport()
    {
        Ui.Title("Аренды, которые скоро заканчиваются");
        var days = Ui.AskInt("Сколько дней вперёд (1–365)", 1, 365);
        var rows = _reports.Expiring(DateTime.Today, days);

        Console.WriteLine();
        Ui.Table(
            new[] { "Договор", "Арендатор", "Щит", "Окончание", "Осталось дней" },
            rows.Select(r => new[]
            {
                r.Contract, r.Tenant, r.Billboard, Ui.Date(r.End), r.DaysLeft.ToString()
            }).ToList());
    }
}
