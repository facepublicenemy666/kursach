namespace AdAgency.Gui;

/// <summary>Окно договора: создание нового или просмотр существующего.</summary>
public class ContractForm : Form
{
    private readonly AgencyService _svc;
    private readonly PhotoStore _photos;
    private readonly string _dataDir;
    private readonly bool _readOnly;

    private readonly List<RentalLine> _rentals = new();
    private readonly List<AdWork> _works = new();

    private readonly TextBox _number = new();
    private readonly DateTimePicker _date = Ask.Date(DateTime.Today);
    private readonly ComboBox _tenant;
    private readonly TextBox _responsible = new();
    private readonly ComboBox _payment = Ask.Combo(Enum.GetValues<PaymentType>(), PaymentType.Ежемесячная);
    private readonly TextBox _terms = new() { Multiline = true, Height = 50 };

    private readonly DataGridView _gridRentals = Grid();
    private readonly DataGridView _gridWorks = Grid();
    private readonly PictureBox _preview = new() { SizeMode = PictureBoxSizeMode.Zoom, BorderStyle = BorderStyle.FixedSingle, Dock = DockStyle.Fill };
    private readonly Label _total = new() { AutoSize = true, Font = new Font("Segoe UI", 11f, FontStyle.Bold) };

    public ContractForm(AgencyService svc, PhotoStore photos, string dataDir, Contract? contract)
    {
        _svc = svc; _photos = photos; _dataDir = dataDir;
        _readOnly = contract != null;

        Text = _readOnly ? $"Договор № {contract!.Number}" : "Новый договор аренды";
        Font = new Font("Segoe UI", 10f);
        Size = new Size(1100, 780);
        StartPosition = FormStartPosition.CenterParent;

        _tenant = Ask.Combo(svc.Tenants.Select(t => new Item(t.Inn, $"{t.Title} (ИНН {t.Inn})")));

        if (contract != null)
        {
            _number.Text = contract.Number;
            _date.Value = contract.SignDate;
            _responsible.Text = contract.Responsible;
            _payment.SelectedItem = contract.Payment;
            _terms.Text = contract.AdditionalTerms;
            foreach (var i in _tenant.Items.Cast<Item>().Where(i => i.Key == contract.TenantInn)) _tenant.SelectedItem = i;
            _rentals.AddRange(contract.Rentals);
            _works.AddRange(contract.Works);
        }

        BuildLayout();
        if (_readOnly) foreach (var c in new Control[] { _number, _date, _tenant, _responsible, _payment, _terms }) c.Enabled = false;
        RefreshGrids();
    }

    private static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false,
        RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells,
        BackgroundColor = SystemColors.Window,
    };

    private void BuildLayout()
    {
        var head = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 4, Padding = new Padding(8) };
        void Row(string l1, Control c1, string l2, Control c2)
        {
            c1.Dock = c2.Dock = DockStyle.Fill;
            head.Controls.Add(new Label { Text = l1, AutoSize = true, Margin = new Padding(3, 8, 8, 3) });
            head.Controls.Add(c1);
            head.Controls.Add(new Label { Text = l2, AutoSize = true, Margin = new Padding(16, 8, 8, 3) });
            head.Controls.Add(c2);
        }
        head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        Row("Номер договора", _number, "Дата подписания", _date);
        Row("Арендатор", _tenant, "Ответственный от агентства", _responsible);
        Row("Вид оплаты", _payment, "Дополнительные условия", _terms);

        // середина: слева таблицы, справа фото
        var rentalBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        var worksBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        if (!_readOnly)
        {
            rentalBar.Controls.Add(Btn("Добавить щит", (_, _) => AddRental()));
            rentalBar.Controls.Add(Btn("Убрать щит", (_, _) => { if (_gridRentals.CurrentRow != null) { _rentals.RemoveAt(_gridRentals.CurrentRow.Index); RefreshGrids(); } }));
            worksBar.Controls.Add(Btn("Добавить работу", (_, _) => AddWork()));
            worksBar.Controls.Add(Btn("Убрать работу", (_, _) => { if (_gridWorks.CurrentRow != null) { _works.RemoveAt(_gridWorks.CurrentRow.Index); RefreshGrids(); } }));
        }
        rentalBar.Controls.Add(new Label { Text = "Арендуемые щиты", AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold), Margin = new Padding(12, 10, 0, 0) });
        worksBar.Controls.Add(new Label { Text = "Работы по изготовлению рекламы", AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold), Margin = new Padding(12, 10, 0, 0) });

        var rentalsPanel = new Panel { Dock = DockStyle.Fill };
        rentalsPanel.Controls.Add(_gridRentals);
        rentalsPanel.Controls.Add(rentalBar);
        var worksPanel = new Panel { Dock = DockStyle.Fill };
        worksPanel.Controls.Add(_gridWorks);
        worksPanel.Controls.Add(worksBar);

        var left = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        left.Controls.Add(rentalsPanel);
        left.Controls.Add(worksPanel);

        var photoBox = new GroupBox { Text = "Фото щита с рекламой", Dock = DockStyle.Fill };
        photoBox.Controls.Add(_preview);

        var split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 680 };
        split.Panel1.Controls.Add(left);
        split.Panel2.Controls.Add(photoBox);

        // низ
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
        bottom.Controls.Add(Btn("Закрыть", (_, _) => Close()));
        if (!_readOnly) bottom.Controls.Add(Btn("Сохранить договор", (_, _) => Save()));
        bottom.Controls.Add(_total);

        Controls.Add(split);
        Controls.Add(head);
        Controls.Add(bottom);

        _gridRentals.SelectionChanged += (_, _) => ShowPhoto();
    }

    private static Button Btn(string text, EventHandler onClick)
    {
        var b = new Button { Text = text, AutoSize = true, Height = 32, Margin = new Padding(4) };
        b.Click += onClick;
        return b;
    }

    private static string Money(decimal v) => v.ToString("N2") + " ₽";

    private void RefreshGrids()
    {
        _gridRentals.Rows.Clear(); _gridRentals.Columns.Clear();
        foreach (var h in new[] { "Щит", "Начало", "Конец", "Стоимость аренды", "Фото" }) _gridRentals.Columns.Add(h, h);
        foreach (var r in _rentals)
            _gridRentals.Rows.Add(r.BillboardRegNumber, r.Start.ToString("dd.MM.yyyy"), r.End.ToString("dd.MM.yyyy"),
                Money(r.RentCost), r.PhotoPath.Length > 0 ? "есть" : "нет");

        _gridWorks.Rows.Clear(); _gridWorks.Columns.Clear();
        foreach (var h in new[] { "Работа", "Стоимость" }) _gridWorks.Columns.Add(h, h);
        foreach (var w in _works) _gridWorks.Rows.Add(w.Description, Money(w.Cost));

        var rent = _rentals.Sum(r => r.RentCost);
        var works = _works.Sum(w => w.Cost);
        _total.Text = $"Аренда {Money(rent)} + работы {Money(works)} = итого {Money(rent + works)}";
        ShowPhoto();
    }

    private void ShowPhoto()
    {
        _preview.Image?.Dispose();
        _preview.Image = null;
        var i = _gridRentals.CurrentRow?.Index ?? -1;
        if (i < 0 || i >= _rentals.Count || _rentals[i].PhotoPath.Length == 0) return;

        var p = _rentals[i].PhotoPath;
        if (!Path.IsPathRooted(p)) p = Path.Combine(_dataDir, p);
        if (!File.Exists(p)) return;
        try
        {
            // читаем через память, чтобы не блокировать файл
            using var ms = new MemoryStream(File.ReadAllBytes(p));
            _preview.Image = Image.FromStream(ms);
        }
        catch (ArgumentException) { /* не рисунок — просто не показываем */ }
    }

    private void AddRental()
    {
        var boards = _svc.Billboards.Select(b => new Item(b.RegNumber, $"{b.RegNumber} — {b.District}, {b.Address}")).ToList();
        if (boards.Count == 0) { MessageBox.Show(this, "Нет щитов в справочнике.", "Нет щитов"); return; }

        var board = Ask.Combo(boards);
        var start = Ask.Date(DateTime.Today);
        var end = Ask.Date(DateTime.Today.AddMonths(1));
        var cost = new TextBox { Text = "0" };
        var photo = new TextBox { ReadOnly = true };
        var browse = new Button { Text = "Выбрать фото…", AutoSize = true };
        browse.Click += (_, _) =>
        {
            using var ofd = new OpenFileDialog { Filter = "Рисунки|*.jpg;*.jpeg;*.png;*.bmp;*.gif" };
            if (ofd.ShowDialog(this) == DialogResult.OK) photo.Text = ofd.FileName;
        };
        var photoRow = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        photo.Width = 240;
        photoRow.Controls.Add(photo);
        photoRow.Controls.Add(browse);

        RentalLine? created = null;
        using var dlg = new FieldDialog("Щит в договоре", new (string, Control)[]
        {
            ("Щит", board), ("Начало аренды", start), ("Конец аренды", end),
            ("Стоимость аренды, ₽", cost), ("Фото щита с рекламой", photoRow),
        }, () =>
        {
            if (!Ask.TryDecimal(cost.Text, out var c) || c < 0) return "Стоимость должна быть числом не меньше нуля.";
            if (end.Value.Date < start.Value.Date) return "Конец аренды раньше начала.";
            var reg = ((Item)board.SelectedItem!).Key;
            if (_svc.FindBusy(reg, start.Value, end.Value) is { } busy)
                return $"Щит {reg} уже сдан по договору № {busy.Contract.Number} ({busy.Line.Start:dd.MM.yyyy}–{busy.Line.End:dd.MM.yyyy}).";
            if (_rentals.Any(r => r.BillboardRegNumber == reg && r.Start.Date <= end.Value.Date && start.Value.Date <= r.End.Date))
                return "Этот щит уже есть в договоре на пересекающийся срок.";
            if (photo.Text.Length > 0 && _photos.Validate(photo.Text) is { } photoError) return photoError;

            created = new RentalLine
            {
                BillboardRegNumber = reg, Start = start.Value.Date, End = end.Value.Date,
                RentCost = c, PhotoPath = photo.Text,
            };
            return null;
        });
        if (dlg.ShowDialog(this) == DialogResult.OK && created != null)
        {
            _rentals.Add(created);
            RefreshGrids();
        }
    }

    private void AddWork()
    {
        var descr = new TextBox();
        var cost = new TextBox { Text = "0" };
        AdWork? created = null;
        using var dlg = new FieldDialog("Работа по изготовлению рекламы", new (string, Control)[]
        {
            ("Описание работы", descr), ("Стоимость, ₽", cost),
        }, () =>
        {
            if (descr.Text.Trim().Length == 0) return "Укажите, что за работа.";
            if (!Ask.TryDecimal(cost.Text, out var c) || c < 0) return "Стоимость должна быть числом не меньше нуля.";
            created = new AdWork { Description = descr.Text.Trim(), Cost = c };
            return null;
        });
        if (dlg.ShowDialog(this) == DialogResult.OK && created != null)
        {
            _works.Add(created);
            RefreshGrids();
        }
    }

    private void Save()
    {
        var c = new Contract
        {
            Number = _number.Text.Trim(), SignDate = _date.Value.Date,
            TenantInn = (_tenant.SelectedItem as Item)?.Key ?? "",
            Responsible = _responsible.Text.Trim(), Payment = (PaymentType)_payment.SelectedItem!,
            AdditionalTerms = _terms.Text.Trim(),
            Rentals = _rentals.Select(r => new RentalLine
            {
                BillboardRegNumber = r.BillboardRegNumber, Start = r.Start, End = r.End,
                RentCost = r.RentCost, PhotoPath = r.PhotoPath,
            }).ToList(),
            Works = _works.ToList(),
        };

        var errors = _svc.Validate(c);
        if (errors.Count > 0)
        {
            MessageBox.Show(this, string.Join(Environment.NewLine, errors.Select(e => "• " + e)),
                "Договор не сохранён", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // фото копируем в папку программы только когда договор точно сохраняется
        foreach (var r in c.Rentals.Where(r => r.PhotoPath.Length > 0))
            r.PhotoPath = _photos.Save(r.PhotoPath, c.Number, r.BillboardRegNumber);

        _svc.AddContract(c);
        MessageBox.Show(this, "Договор сохранён.", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
        Close();
    }
}
