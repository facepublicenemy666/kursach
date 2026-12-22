namespace AdAgency.Gui;

/// <summary>Простое окно с набором полей «подпись — элемент ввода».</summary>
public class FieldDialog : Form
{
    private readonly Func<string?>? _validate;

    public FieldDialog(string title, IEnumerable<(string Label, Control Input)> rows, Func<string?>? validate = null)
    {
        _validate = validate;
        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        Font = new Font("Segoe UI", 10f);
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var table = new TableLayoutPanel
        {
            ColumnCount = 2, AutoSize = true, Padding = new Padding(12),
            Dock = DockStyle.Fill,
        };
        foreach (var (label, input) in rows)
        {
            input.Dock = DockStyle.Fill;
            input.Width = 360;
            input.Margin = new Padding(3, 4, 3, 4);
            table.RowCount++;
            table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 12, 3) });
            table.Controls.Add(input);
        }

        var ok = new Button { Text = "Сохранить", Width = 110, Height = 32 };
        var cancel = new Button { Text = "Отмена", Width = 110, Height = 32, DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) =>
        {
            var error = _validate?.Invoke();
            if (error != null) { MessageBox.Show(this, error, "Проверьте данные", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            DialogResult = DialogResult.OK;
        };
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 8, 0, 0) };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);
        table.RowCount++;
        table.Controls.Add(new Label(), 0, table.RowCount - 1);
        table.Controls.Add(buttons, 1, table.RowCount - 1);

        Controls.Add(table);
        AcceptButton = ok;
        CancelButton = cancel;
    }
}

public static class Ask
{
    public static ComboBox Combo<T>(IEnumerable<T> items, T? selected = default) where T : notnull
    {
        var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        foreach (var i in items) c.Items.Add(i);
        if (selected != null && c.Items.Contains(selected)) c.SelectedItem = selected;
        else if (c.Items.Count > 0) c.SelectedIndex = 0;
        return c;
    }

    public static DateTimePicker Date(DateTime value) =>
        new() { Format = DateTimePickerFormat.Short, Value = value };

    public static bool TryDecimal(string s, out decimal v) =>
        decimal.TryParse(s.Trim().Replace(" ", ""), out v);

    public static bool TryDouble(string s, out double v) =>
        double.TryParse(s.Trim().Replace(" ", ""), out v);
}
