using System.Text;
using AdAgency;

Console.OutputEncoding = Encoding.UTF8;

int total = 0, failed = 0;

void Test(string name, Action body)
{
    total++;
    try
    {
        body();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.Write("[ OK ] ");
    }
    catch (Exception e)
    {
        failed++;
        Console.ForegroundColor = ConsoleColor.Red;
        Console.Write("[FAIL] ");
        name += $"  →  {e.Message}";
    }
    Console.ResetColor();
    Console.WriteLine(name);
}

void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

// ---------- заготовки ----------

DateTime D(int y, int m, int d) => new(y, m, d);

AgencyService NewService(string? path = null)
{
    path ??= Path.Combine(Path.GetTempPath(), $"agency_{Guid.NewGuid():N}.json");
    if (!File.Exists(path)) File.WriteAllText(path, "{}");
    var storage = new Storage(path);
    storage.Load();
    return new AgencyService(storage);
}

Billboard MakeBillboard(string reg, string district = "Центральный") => new()
{
    RegNumber = reg, District = district, Address = "ул. Тестовая, 1",
    LocationDescription = "Перекрёсток", UsableArea = 12
};

Tenant MakeTenant(string inn = "5401234567", LegalForm form = LegalForm.ООО) => new()
{
    Name = "Тест", Status = form, LegalAddress = "г. Новосибирск, ул. Кирова, 1",
    DirectorName = "Иванов И.И.", DirectorPhone = "+7 (383) 210-00-01",
    ContactPerson = "Петрова П.П.", ContactPhone = "+7 (913) 000-11-22",
    Bank = "Банк", AccountNumber = "40702810000000000001", Inn = inn
};

Contract MakeContract(string number, string inn, string reg, DateTime start, DateTime end,
    decimal rent = 1000, DateTime? sign = null) => new()
{
    Number = number, SignDate = sign ?? D(2026, 1, 10), TenantInn = inn, Responsible = "Менеджер",
    Payment = PaymentType.Ежемесячная,
    Rentals = { new RentalLine { BillboardRegNumber = reg, Start = start, End = end, RentCost = rent } }
};

/// <summary>Сервис с двумя щитами и одним арендатором.</summary>
AgencyService Prepared()
{
    var s = NewService();
    s.AddBillboard(MakeBillboard("Щ-1"));
    s.AddBillboard(MakeBillboard("Щ-2", "Советский"));
    s.AddTenant(MakeTenant());
    return s;
}

// ================= щиты =================

Test("Щит: корректный щит добавляется", () =>
{
    var s = NewService();
    Check(s.AddBillboard(MakeBillboard("Щ-1")) == null, "ожидалось успешное добавление");
    Check(s.Billboards.Count == 1, "щит не попал в список");
});

Test("Щит: повторный регистрационный номер отклоняется (без учёта регистра)", () =>
{
    var s = NewService();
    s.AddBillboard(MakeBillboard("Щ-1"));
    Check(s.AddBillboard(MakeBillboard("щ-1")) != null, "дубликат принят");
});

Test("Щит: нулевая площадь отклоняется", () =>
{
    var b = MakeBillboard("Щ-1");
    b.UsableArea = 0;
    Check(NewService().AddBillboard(b) != null, "площадь 0 принята");
});

Test("Щит: пустой регистрационный номер отклоняется", () =>
{
    Check(NewService().AddBillboard(MakeBillboard("  ")) != null, "пустой номер принят");
});

Test("Щит: изменение данных сохраняется, номер не меняется", () =>
{
    var s = Prepared();
    var changed = MakeBillboard("Щ-1", "Октябрьский");
    changed.UsableArea = 40;
    Check(s.UpdateBillboard(changed) == null, "изменение отклонено");
    Check(s.FindBillboard("Щ-1")!.District == "Октябрьский" && s.FindBillboard("Щ-1")!.UsableArea == 40, "поля не обновились");
});

Test("Щит: изменение несуществующего щита отклоняется", () =>
{
    Check(Prepared().UpdateBillboard(MakeBillboard("Щ-99")) != null, "несуществующий щит изменён");
});

Test("Щит: нельзя удалить щит, который есть в договоре; свободный — можно", () =>
{
    var s = Prepared();
    s.AddContract(MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28)));
    Check(s.RemoveBillboard("Щ-1") != null, "щит из договора удалён");
    Check(s.RemoveBillboard("Щ-2") == null, "свободный щит не удалился");
});

// ================= арендаторы =================

Test("Арендатор: ООО с ИНН из 10 цифр добавляется", () =>
{
    Check(NewService().AddTenant(MakeTenant("5401234567")) == null, "корректный арендатор отклонён");
});

Test("Арендатор: ИП с ИНН из 12 цифр добавляется", () =>
{
    Check(NewService().AddTenant(MakeTenant("540123456789", LegalForm.ИП)) == null, "корректный ИП отклонён");
});

Test("Арендатор: у ИП ИНН из 10 цифр отклоняется", () =>
{
    Check(NewService().AddTenant(MakeTenant("5401234567", LegalForm.ИП)) != null, "10 цифр у ИП приняты");
});

Test("Арендатор: у ООО ИНН из 12 цифр отклоняется", () =>
{
    Check(NewService().AddTenant(MakeTenant("540123456789")) != null, "12 цифр у ООО приняты");
});

Test("Арендатор: ИНН с буквами отклоняется", () =>
{
    Check(NewService().AddTenant(MakeTenant("54012345ab")) != null, "ИНН с буквами принят");
});

Test("Арендатор: повторный ИНН отклоняется", () =>
{
    var s = NewService();
    s.AddTenant(MakeTenant());
    Check(s.AddTenant(MakeTenant()) != null, "дубликат ИНН принят");
});

Test("Арендатор: номер счёта не из 20 цифр отклоняется", () =>
{
    var t = MakeTenant();
    t.AccountNumber = "12345";
    Check(NewService().AddTenant(t) != null, "короткий счёт принят");
});

Test("Арендатор: неправильный телефон отклоняется", () =>
{
    var t = MakeTenant();
    t.ContactPhone = "123-45";
    Check(NewService().AddTenant(t) != null, "короткий телефон принят");
});

Test("Телефон: допустимые и недопустимые форматы", () =>
{
    Check(AgencyService.IsPhone("+7 (913) 000-11-22"), "формат со скобками отклонён");
    Check(AgencyService.IsPhone("89130001122"), "11 цифр подряд отклонены");
    Check(!AgencyService.IsPhone("8913000112"), "10 цифр приняты");
    Check(!AgencyService.IsPhone("+7 913 000 11 2x"), "буква принята");
});

Test("Арендатор: изменение не меняет ИНН и форму, данные обновляются", () =>
{
    var s = Prepared();
    var changed = MakeTenant();
    changed.Bank = "Новый банк";
    changed.Status = LegalForm.ИП; // попытка сменить форму должна игнорироваться
    Check(s.UpdateTenant(changed) == null, "изменение отклонено");
    Check(s.FindTenant("5401234567")!.Bank == "Новый банк", "банк не обновился");
    Check(s.FindTenant("5401234567")!.Status == LegalForm.ООО, "форма изменилась");
});

Test("Арендатор: нельзя удалить арендатора с договорами; без договоров — можно", () =>
{
    var s = Prepared();
    s.AddTenant(MakeTenant("7701234567"));
    s.AddContract(MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28)));
    Check(s.RemoveTenant("5401234567") != null, "арендатор с договором удалён");
    Check(s.RemoveTenant("7701234567") == null, "арендатор без договоров не удалился");
});

// ================= договоры и занятость =================

Test("Договор: корректный договор сохраняется, стоимость = аренда + работы", () =>
{
    var s = Prepared();
    var c = MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28), 90000);
    c.Rentals.Add(new RentalLine { BillboardRegNumber = "Щ-2", Start = D(2026, 2, 1), End = D(2026, 2, 28), RentCost = 60000 });
    c.Works.Add(new AdWork { Description = "Печать", Cost = 12000 });
    c.Works.Add(new AdWork { Description = "Монтаж", Cost = 6000 });
    Check(s.AddContract(c).Count == 0, "корректный договор отклонён");
    Check(c.RentTotal == 150000 && c.WorksTotal == 18000 && c.TotalCost == 168000, $"неверные суммы: {c.TotalCost}");
});

Test("Занятость: щит нельзя сдать на пересекающийся срок", () =>
{
    var s = Prepared();
    s.AddContract(MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28)));
    var errors = s.AddContract(MakeContract("Д-2", "5401234567", "Щ-1", D(2026, 2, 15), D(2026, 3, 15)));
    Check(errors.Count > 0, "пересечение не обнаружено");
    Check(s.Contracts.Count == 1, "конфликтный договор сохранён");
});

Test("Занятость: срок внутри чужого срока отклоняется", () =>
{
    var s = Prepared();
    s.AddContract(MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28)));
    Check(s.AddContract(MakeContract("Д-2", "5401234567", "Щ-1", D(2026, 2, 10), D(2026, 2, 12))).Count > 0, "вложенный срок принят");
});

Test("Занятость: совпадение в один день (конец = начало) — конфликт", () =>
{
    var s = Prepared();
    s.AddContract(MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28)));
    Check(s.AddContract(MakeContract("Д-2", "5401234567", "Щ-1", D(2026, 2, 28), D(2026, 3, 31))).Count > 0, "общий день не считается конфликтом");
});

Test("Занятость: следующий день после окончания — свободен", () =>
{
    var s = Prepared();
    s.AddContract(MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28)));
    Check(s.AddContract(MakeContract("Д-2", "5401234567", "Щ-1", D(2026, 3, 1), D(2026, 3, 31))).Count == 0, "смежный период отклонён");
});

Test("Занятость: другой щит на тот же срок можно арендовать", () =>
{
    var s = Prepared();
    s.AddContract(MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28)));
    Check(s.AddContract(MakeContract("Д-2", "5401234567", "Щ-2", D(2026, 2, 1), D(2026, 2, 28))).Count == 0, "другой щит отклонён");
});

Test("Занятость: один щит дважды в одном договоре с пересечением отклоняется", () =>
{
    var s = Prepared();
    var c = MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28));
    c.Rentals.Add(new RentalLine { BillboardRegNumber = "Щ-1", Start = D(2026, 2, 20), End = D(2026, 3, 20), RentCost = 1 });
    Check(s.AddContract(c).Count > 0, "самопересечение принято");
});

Test("Договор: конец аренды раньше начала отклоняется", () =>
{
    var s = Prepared();
    Check(s.AddContract(MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 3, 1), D(2026, 2, 1))).Count > 0, "обратный период принят");
});

Test("Договор: отрицательная стоимость аренды и работ отклоняются", () =>
{
    var s = Prepared();
    Check(s.AddContract(MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28), -5)).Count > 0, "отрицательная аренда принята");
    var c = MakeContract("Д-2", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28));
    c.Works.Add(new AdWork { Description = "Печать", Cost = -1 });
    Check(s.AddContract(c).Count > 0, "отрицательная работа принята");
});

Test("Договор: неизвестный арендатор или щит отклоняются", () =>
{
    var s = Prepared();
    Check(s.AddContract(MakeContract("Д-1", "0000000000", "Щ-1", D(2026, 2, 1), D(2026, 2, 28))).Count > 0, "несуществующий арендатор принят");
    Check(s.AddContract(MakeContract("Д-2", "5401234567", "Щ-99", D(2026, 2, 1), D(2026, 2, 28))).Count > 0, "несуществующий щит принят");
});

Test("Договор: без щитов, без номера, без ответственного отклоняется", () =>
{
    var s = Prepared();
    var empty = new Contract { Number = "Д-1", SignDate = D(2026, 1, 1), TenantInn = "5401234567", Responsible = "М" };
    Check(s.AddContract(empty).Count > 0, "договор без щитов принят");
    Check(s.AddContract(MakeContract("", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28))).Count > 0, "договор без номера принят");
    var c = MakeContract("Д-3", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28));
    c.Responsible = " ";
    Check(s.AddContract(c).Count > 0, "договор без ответственного принят");
});

Test("Договор: повторный номер договора отклоняется", () =>
{
    var s = Prepared();
    s.AddContract(MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28)));
    Check(s.AddContract(MakeContract("д-1", "5401234567", "Щ-2", D(2026, 2, 1), D(2026, 2, 28))).Count > 0, "дубликат номера принят");
});

Test("Договор: удаление освобождает щит", () =>
{
    var s = Prepared();
    s.AddContract(MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28)));
    Check(s.RemoveContract("Д-1"), "договор не удалился");
    Check(s.FreeBillboards(D(2026, 2, 1), D(2026, 2, 28)).Count == 2, "щит остался занятым");
    Check(!s.RemoveContract("Д-1"), "повторное удаление вернуло true");
});

Test("Свободные щиты: занятые исключаются, после окончания возвращаются", () =>
{
    var s = Prepared();
    s.AddContract(MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28)));
    var inFeb = s.FreeBillboards(D(2026, 2, 10), D(2026, 2, 12));
    Check(inFeb.Count == 1 && inFeb[0].RegNumber == "Щ-2", "в феврале должен быть свободен только Щ-2");
    Check(s.FreeBillboards(D(2026, 3, 1), D(2026, 3, 5)).Count == 2, "в марте оба щита должны быть свободны");
});

Test("Свободные щиты: строки ещё не сохранённого договора тоже занимают щит", () =>
{
    var s = Prepared();
    var pending = new[] { new RentalLine { BillboardRegNumber = "Щ-2", Start = D(2026, 2, 1), End = D(2026, 2, 28) } };
    var free = s.FreeBillboards(D(2026, 2, 10), D(2026, 2, 12), pending);
    Check(free.Count == 1 && free[0].RegNumber == "Щ-1", "щит из черновика договора показан свободным");
});

Test("Статус щита: занят / бронь / свободен", () =>
{
    var s = Prepared();
    s.AddContract(MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28)));
    var b = s.FindBillboard("Щ-1")!;
    Check(s.StatusOn(b, D(2026, 2, 10)).StartsWith("Занят до 28.02.2026"), "ожидался статус «Занят»");
    Check(s.StatusOn(b, D(2026, 1, 10)).Contains("бронь с 01.02.2026"), "ожидалась бронь");
    Check(s.StatusOn(b, D(2026, 3, 10)) == "Свободен", "после окончания щит должен быть свободен");
});

// ================= отчёты =================

Test("Отчёт: выручка группируется по арендаторам и учитывает период подписания", () =>
{
    var s = Prepared();
    s.AddTenant(MakeTenant("7701234567"));
    var c1 = MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28), 1000, D(2026, 1, 10));
    c1.Works.Add(new AdWork { Description = "Печать", Cost = 200 });
    s.AddContract(c1);
    s.AddContract(MakeContract("Д-2", "5401234567", "Щ-2", D(2026, 2, 1), D(2026, 2, 28), 500, D(2026, 1, 20)));
    s.AddContract(MakeContract("Д-3", "7701234567", "Щ-1", D(2026, 3, 1), D(2026, 3, 31), 5000, D(2026, 2, 15)));

    var r = new ReportService(s);
    var january = r.Revenue(D(2026, 1, 1), D(2026, 1, 31));
    Check(january.Count == 1 && january[0].Contracts == 2, "в январе должен быть один арендатор с двумя договорами");
    Check(january[0].Rent == 1500 && january[0].Works == 200 && january[0].Total == 1700, $"неверная сумма: {january[0].Total}");

    var all = r.Revenue(D(2026, 1, 1), D(2026, 12, 31));
    Check(all.Count == 2 && all[0].Total == 5000, "арендаторы должны идти по убыванию выручки");
    Check(r.Revenue(D(2025, 1, 1), D(2025, 12, 31)).Count == 0, "за пустой период должно быть пусто");
});

Test("Отчёт: загрузка по районам", () =>
{
    var s = Prepared();
    s.AddBillboard(MakeBillboard("Щ-3"));
    s.AddContract(MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28)));
    var rows = new ReportService(s).DistrictLoad(D(2026, 2, 10));
    var central = rows.Single(x => x.District == "Центральный");
    var soviet = rows.Single(x => x.District == "Советский");
    Check(central.Total == 2 && central.Busy == 1 && central.Free == 1, "неверно для Центрального района");
    Check(soviet.Total == 1 && soviet.Busy == 0, "неверно для Советского района");
});

Test("Отчёт: скоро заканчивающиеся аренды", () =>
{
    var s = Prepared();
    s.AddContract(MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 1, 1), D(2026, 2, 10)));
    s.AddContract(MakeContract("Д-2", "5401234567", "Щ-2", D(2026, 1, 1), D(2026, 6, 1)));
    var rows = new ReportService(s).Expiring(D(2026, 2, 1), 30);
    Check(rows.Count == 1 && rows[0].Contract == "Д-1" && rows[0].DaysLeft == 9, "ожидалась одна аренда, 9 дней до конца");
    Check(new ReportService(s).Expiring(D(2026, 2, 11), 30).Count == 0, "уже закончившаяся аренда попала в отчёт");
});

// ================= хранение и фото =================

Test("Хранение: данные переживают перезапуск (перечисления — как текст)", () =>
{
    var path = Path.Combine(Path.GetTempPath(), $"agency_{Guid.NewGuid():N}.json");
    var s = NewService(path);
    s.AddBillboard(MakeBillboard("Щ-1"));
    s.AddTenant(MakeTenant());
    s.AddContract(MakeContract("Д-1", "5401234567", "Щ-1", D(2026, 2, 1), D(2026, 2, 28), 777));

    var reloaded = NewService(path);
    Check(reloaded.Contracts.Count == 1 && reloaded.Contracts[0].TotalCost == 777, "договор не загрузился");
    Check(reloaded.FindTenant("5401234567")!.Status == LegalForm.ООО, "форма арендатора потерялась");
    Check(File.ReadAllText(path).Contains("\"Ежемесячная\""), "вид оплаты записан не текстом");
});

Test("Хранение: повреждённый файл заменяется демо-данными, а не роняет программу", () =>
{
    var path = Path.Combine(Path.GetTempPath(), $"agency_{Guid.NewGuid():N}.json");
    File.WriteAllText(path, "{ это не json");
    var s = NewService(path);
    Check(s.Billboards.Count > 0, "демо-данные не созданы");
});

Test("Фото: проверка файла и копирование в хранилище", () =>
{
    var dir = Path.Combine(Path.GetTempPath(), $"photos_{Guid.NewGuid():N}");
    var store = new PhotoStore(Path.Combine(dir, "photos"));
    var png = Path.Combine(dir, "banner.PNG");
    var txt = Path.Combine(dir, "note.txt");
    Directory.CreateDirectory(dir);
    File.WriteAllBytes(png, new byte[] { 1, 2, 3 });
    File.WriteAllText(txt, "x");

    Check(store.Validate(png) == null, "png отклонён");
    Check(store.Validate(txt) != null, "txt принят как фото");
    Check(store.Validate(Path.Combine(dir, "нет.jpg")) != null, "несуществующий файл принят");

    var saved = store.Save(png, "Д-2026/001", "Щ-001");
    Check(!saved.Contains('/') || saved.StartsWith("photos"), "путь должен быть относительным");
    Check(File.Exists(Path.Combine(dir, saved)), "файл не скопирован");
    Check(!Path.GetFileName(saved).Contains('/'), "в имени файла остался слэш");
});

// ---------- итог ----------

Console.WriteLine();
Console.ForegroundColor = failed == 0 ? ConsoleColor.Green : ConsoleColor.Red;
Console.WriteLine($"Тестов: {total}, успешно: {total - failed}, с ошибками: {failed}");
Console.ResetColor();
return failed == 0 ? 0 : 1;
