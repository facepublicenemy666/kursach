namespace AdAgency.Gui;

/// <summary>Элемент выпадающего списка: ключ + подпись.</summary>
public record Item(string Key, string Text)
{
    public override string ToString() => Text;
}

/// <summary>Главное окно: вкладки «Щиты», «Арендаторы», «Договоры», «Отчёты».</summary>
public class MainForm : Form
{
    private readonly AgencyService _svc;
    private readonly ReportService _reports;
    private readonly PhotoStore _photos;
    private readonly string _dataDir;

    private readonly DataGridView _gridBoards = NewGrid();
    private readonly DataGridView _gridTenants = NewGrid();
    private readonly DataGridView _gridContracts = NewGrid();
    private readonly DataGridView _gridReport = NewGrid();
    private readonly DateTimePicker _statusDay = Ask.Date(DateTime.Today);

    public MainForm(AgencyService svc, ReportService reports, PhotoStore photos, string dataDir)
    {
        _svc = svc; _reports = reports; _photos = photos; _dataDir = dataDir;

        Text = "Рекламное агентство — учёт щитов и договоров аренды";
        Font = new Font("Segoe UI", 10f);
        Size = new Size(1200, 700);
        StartPosition = FormStartPosition.CenterScreen;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(BoardsTab());
        tabs.TabPages.Add(TenantsTab());
        tabs.TabPages.Add(ContractsTab());
        tabs.TabPages.Add(ReportsTab());
        Controls.Add(tabs);

        RefreshAll();
    }

    // ------------------------------------------------------------ общие помощники
    private static DataGridView NewGrid() => new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells,
        BackgroundColor = SystemColors.Window,
    };

    private static void Fill(DataGridView g, string[] headers, IEnumerable<(string Key, object[] Cells)> rows)
    {
        g.Rows.Clear();
        g.Columns.Clear();
        foreach (var h in headers) g.Columns.Add(h, h);
        foreach (var (key, cells) in rows)
        {
            var i = g.Rows.Add(cells);
            g.Rows[i].Tag = key;
        }
    }

    private static string? Selected(DataGridView g) =>
        g.CurrentRow?.Tag as string;

    private static Button Btn(string text, EventHandler onClick)
    {
        var b = new Button { Text = text, AutoSize = true, Height = 32, Margin = new Padding(4) };
        b.Click += onClick;
        return b;
    }

    private static FlowLayoutPanel Bar(params Control[] items)
    {
        var p = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(4) };
        p.Controls.AddRange(items);
        return p;
    }

    private static TabPage Page(string title, Control bar, Control grid)
    {
        var p = new TabPage(title);
        p.Controls.Add(grid);
        p.Controls.Add(bar);
        return p;
    }

    private static string Money(decimal v) => v.ToString("N2") + " ₽";

    private void RefreshAll()
    {
        RefreshBoards();
        RefreshTenants();
        RefreshContracts();
    }

    // ------------------------------------------------------------ щиты
    private TabPage BoardsTab()
    {
        _statusDay.ValueChanged += (_, _) => RefreshBoards();
        var bar = Bar(
            Btn("Добавить", (_, _) => EditBoard(null)),
            Btn("Изменить", (_, _) => { var r = Selected(_gridBoards); if (r != null) EditBoard(_svc.FindBillboard(r)); }),
            Btn("Удалить", (_, _) => DeleteBoard()),
            new Label { Text = "Статус на дату:", AutoSize = true, Margin = new Padding(24, 10, 4, 0) },
            _statusDay);
        _gridBoards.CellDoubleClick += (_, _) => { var r = Selected(_gridBoards); if (r != null) EditBoard(_svc.FindBillboard(r)); };
        return Page("Рекламные щиты", bar, _gridBoards);
    }

    private void RefreshBoards() =>
        Fill(_gridBoards,
            new[] { "Номер", "Район", "Адрес", "Описание местоположения", "Площадь, м²", "Статус на дату" },
            _svc.Billboards.Select(b => (b.RegNumber, new object[]
                { b.RegNumber, b.District, b.Address, b.LocationDescription, b.UsableArea, _svc.StatusOn(b, _statusDay.Value) })));

    private void EditBoard(Billboard? existing)
    {
        var isNew = existing == null;
        var reg = new TextBox { Text = existing?.RegNumber ?? "", ReadOnly = !isNew };
        var district = new TextBox { Text = existing?.District ?? "" };
        var address = new TextBox { Text = existing?.Address ?? "" };
        var descr = new TextBox { Text = existing?.LocationDescription ?? "", Multiline = true, Height = 60 };
        var area = new TextBox { Text = existing?.UsableArea.ToString() ?? "" };

        using var dlg = new FieldDialog(isNew ? "Новый щит" : "Изменение щита", new (string, Control)[]
        {
            ("Регистрационный номер", reg), ("Район города", district), ("Адрес", address),
            ("Описание местоположения", descr), ("Полезная площадь, м²", area),
        }, () =>
        {
            if (!Ask.TryDouble(area.Text, out var a)) return "Площадь должна быть числом.";
            var b = new Billboard
            {
                RegNumber = reg.Text.Trim(),
                District = district.Text.Trim(),
                Address = address.Text.Trim(),
                LocationDescription = descr.Text.Trim(),
                UsableArea = a,
            };
            return isNew ? _svc.AddBillboard(b) : _svc.UpdateBillboard(b);
        });
        if (dlg.ShowDialog(this) == DialogResult.OK) RefreshBoards();
    }

    private void DeleteBoard()
    {
        var reg = Selected(_gridBoards);
        if (reg == null) return;
        if (MessageBox.Show(this, $"Удалить щит {reg}?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        var error = _svc.RemoveBillboard(reg);
        if (error != null) MessageBox.Show(this, error, "Нельзя удалить", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        RefreshBoards();
    }

    // ------------------------------------------------------------ арендаторы
    private TabPage TenantsTab()
    {
        var bar = Bar(
            Btn("Добавить", (_, _) => EditTenant(null)),
            Btn("Изменить", (_, _) => { var r = Selected(_gridTenants); if (r != null) EditTenant(_svc.FindTenant(r)); }),
            Btn("Удалить", (_, _) => DeleteTenant()));
        _gridTenants.CellDoubleClick += (_, _) => { var r = Selected(_gridTenants); if (r != null) EditTenant(_svc.FindTenant(r)); };
        return Page("Арендаторы", bar, _gridTenants);
    }

    private void RefreshTenants() =>
        Fill(_gridTenants,
            new[] { "Арендатор", "ИНН", "Юридический адрес", "Руководитель", "Телефон руководителя", "Ответственный", "Телефон ответственного", "Банк", "Счёт" },
            _svc.Tenants.Select(t => (t.Inn, new object[]
                { t.Title, t.Inn, t.LegalAddress, t.DirectorName, t.DirectorPhone, t.ContactPerson, t.ContactPhone, t.Bank, t.AccountNumber })));

    private void EditTenant(Tenant? existing)
    {
        var isNew = existing == null;
        var name = new TextBox { Text = existing?.Name ?? "" };
        var status = Ask.Combo(Enum.GetValues<LegalForm>(), existing?.Status ?? LegalForm.ООО);
        var addr = new TextBox { Text = existing?.LegalAddress ?? "" };
        var dir = new TextBox { Text = existing?.DirectorName ?? "" };
        var dirPhone = new TextBox { Text = existing?.DirectorPhone ?? "" };
        var contact = new TextBox { Text = existing?.ContactPerson ?? "" };
        var contactPhone = new TextBox { Text = existing?.ContactPhone ?? "" };
        var bank = new TextBox { Text = existing?.Bank ?? "" };
        var account = new TextBox { Text = existing?.AccountNumber ?? "" };
        var inn = new TextBox { Text = existing?.Inn ?? "", ReadOnly = !isNew };

        using var dlg = new FieldDialog(isNew ? "Новый арендатор" : "Изменение арендатора", new (string, Control)[]
        {
            ("Название", name), ("Статус", status), ("Юридический адрес", addr),
            ("ФИО руководителя", dir), ("Телефон руководителя", dirPhone),
            ("Ответственное лицо", contact), ("Телефон ответственного", contactPhone),
            ("Банк", bank), ("Номер счёта (20 цифр)", account), ("ИНН (10 или 12 цифр)", inn),
        }, () =>
        {
            var t = new Tenant
            {
                Name = name.Text.Trim(),
                Status = (LegalForm)status.SelectedItem!,
                LegalAddress = addr.Text.Trim(),
                DirectorName = dir.Text.Trim(),
                DirectorPhone = dirPhone.Text.Trim(),
                ContactPerson = contact.Text.Trim(),
                ContactPhone = contactPhone.Text.Trim(),
                Bank = bank.Text.Trim(),
                AccountNumber = account.Text.Trim(),
                Inn = inn.Text.Trim(),
            };
            return isNew ? _svc.AddTenant(t) : _svc.UpdateTenant(t);
        });
        if (dlg.ShowDialog(this) == DialogResult.OK) RefreshTenants();
    }

    private void DeleteTenant()
    {
        var inn = Selected(_gridTenants);
        if (inn == null) return;
        if (MessageBox.Show(this, "Удалить арендатора?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        var error = _svc.RemoveTenant(inn);
        if (error != null) MessageBox.Show(this, error, "Нельзя удалить", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        RefreshTenants();
    }

    // ------------------------------------------------------------ договоры
    private TabPage ContractsTab()
    {
        var bar = Bar(
            Btn("Новый договор", (_, _) => OpenContract(null)),
            Btn("Открыть", (_, _) => { var n = Selected(_gridContracts); if (n != null) OpenContract(_svc.FindContract(n)); }),
            Btn("Удалить", (_, _) => DeleteContract()));
        _gridContracts.CellDoubleClick += (_, _) => { var n = Selected(_gridContracts); if (n != null) OpenContract(_svc.FindContract(n)); };
        return Page("Договоры аренды", bar, _gridContracts);
    }

    private void RefreshContracts() =>
        Fill(_gridContracts,
            new[] { "№ договора", "Дата", "Арендатор", "Ответственный", "Вид оплаты", "Щитов", "Аренда", "Работы", "Итого" },
            _svc.Contracts.Select(c => (c.Number, new object[]
            {
                c.Number, c.SignDate.ToString("dd.MM.yyyy"), _svc.FindTenant(c.TenantInn)?.Title ?? c.TenantInn,
                c.Responsible, c.Payment, c.Rentals.Count, Money(c.RentTotal), Money(c.WorksTotal), Money(c.TotalCost),
            })));

    private void OpenContract(Contract? contract)
    {
        if (contract == null && _svc.Tenants.Count == 0)
        {
            MessageBox.Show(this, "Сначала добавьте арендатора.", "Нет арендаторов", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var form = new ContractForm(_svc, _photos, _dataDir, contract);
        form.ShowDialog(this);
        RefreshContracts();
        RefreshBoards();
    }

    private void DeleteContract()
    {
        var n = Selected(_gridContracts);
        if (n == null) return;
        if (MessageBox.Show(this, $"Удалить договор {n}? Щиты по нему освободятся.", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        _svc.RemoveContract(n);
        RefreshContracts();
        RefreshBoards();
    }

    private void InitializeComponent()
    {

    }

    // ------------------------------------------------------------ отчёты
    private TabPage ReportsTab()
    {
        var from = Ask.Date(new DateTime(DateTime.Today.Year, 1, 1));
        var to = Ask.Date(DateTime.Today);
        var day = Ask.Date(DateTime.Today);
        var days = new NumericUpDown { Minimum = 1, Maximum = 365, Value = 30, Width = 60 };
        Label L(string s) => new() { Text = s, AutoSize = true, Margin = new Padding(8, 10, 4, 0) };

        var bar = Bar(
            L("Договоры с"), from, L("по"), to,
            Btn("Выручка по арендаторам", (_, _) =>
                Fill(_gridReport, new[] { "Арендатор", "Договоров", "Аренда", "Работы", "Итого" },
                    _reports.Revenue(from.Value, to.Value).Select(r => (r.Tenant,
                        new object[] { r.Tenant, r.Contracts, Money(r.Rent), Money(r.Works), Money(r.Total) })))),
            L("На дату"), day,
            Btn("Загрузка районов", (_, _) =>
                Fill(_gridReport, new[] { "Район", "Всего щитов", "Занято", "Свободно" },
                    _reports.DistrictLoad(day.Value).Select(r => (r.District,
                        new object[] { r.District, r.Total, r.Busy, r.Free })))),
            L("Дней"), days,
            Btn("Заканчивающиеся аренды", (_, _) =>
                Fill(_gridReport, new[] { "Договор", "Арендатор", "Щит", "Окончание", "Осталось дней" },
                    _reports.Expiring(DateTime.Today, (int)days.Value).Select(r => (r.Contract,
                        new object[] { r.Contract, r.Tenant, r.Billboard, r.End.ToString("dd.MM.yyyy"), r.DaysLeft })))));
        return Page("Отчёты", bar, _gridReport);
    }
}
