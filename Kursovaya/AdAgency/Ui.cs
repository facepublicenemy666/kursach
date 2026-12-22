using System.Globalization;

namespace AdAgency;

/// <summary>Вывод и ввод в консоли: таблицы, меню, проверенный ввод.</summary>
public static class Ui
{
    public static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");

    // ---------- вывод ----------

    public static void Clear()
    {
        try { Console.Clear(); } catch (IOException) { }
    }

    private static void Write(string text, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.WriteLine(text);
        Console.ResetColor();
    }

    public static void Ok(string text) => Write(text, ConsoleColor.Green);
    public static void Err(string text) => Write(text, ConsoleColor.Red);
    public static void Info(string text) => Write(text, ConsoleColor.DarkGray);

    public static void Banner()
    {
        const string text = " РЕКЛАМНОЕ АГЕНТСТВО · информационная система ";
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("╔" + new string('═', text.Length) + "╗");
        Console.WriteLine("║" + text + "║");
        Console.WriteLine("╚" + new string('═', text.Length) + "╝");
        Console.ResetColor();
    }

    public static void Title(string text)
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(text);
        Console.WriteLine(new string('─', Math.Max(text.Length, 24)));
        Console.ResetColor();
    }

    public static void Field(string label, string value)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.Write($"  {label,-26}");
        Console.ResetColor();
        Console.WriteLine(value);
    }

    public static string Money(decimal value) => value.ToString("N2", Ru) + " ₽";
    public static string Date(DateTime date) => date.ToString("dd.MM.yyyy", Ru);

    private static string Cut(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";

    public static void Table(string[] headers, IReadOnlyList<string[]> rows, int maxWidth = 38)
    {
        if (rows.Count == 0)
        {
            Info("  (нет данных)");
            return;
        }

        var cells = rows.Select(r => r.Select(c => Cut(c, maxWidth)).ToArray()).ToList();
        var widths = headers.Select(h => h.Length).ToArray();
        foreach (var row in cells)
            for (int i = 0; i < widths.Length; i++)
                widths[i] = Math.Max(widths[i], row[i].Length);

        string Line(char left, char mid, char right) =>
            left + string.Join(mid.ToString(), widths.Select(w => new string('─', w + 2))) + right;

        string Row(string[] row) =>
            "│ " + string.Join(" │ ", row.Select((c, i) => c.PadRight(widths[i]))) + " │";

        Console.WriteLine(Line('┌', '┬', '┐'));
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(Row(headers));
        Console.ResetColor();
        Console.WriteLine(Line('├', '┼', '┤'));
        foreach (var row in cells) Console.WriteLine(Row(row));
        Console.WriteLine(Line('└', '┴', '┘'));
    }

    public static void Pause()
    {
        Console.Write("\n  Enter — продолжить...");
        Console.ReadLine();
    }

    // ---------- ввод ----------

    private static string Read() => Console.ReadLine()?.Trim() ?? throw new EndOfStreamException();

    public static string Ask(string label, bool required = true, Func<string, string?>? validate = null)
    {
        while (true)
        {
            Console.Write($"  {label}: ");
            var s = Read();

            if (s.Length == 0)
            {
                if (!required) return s;
                Err("  Поле обязательно.");
                continue;
            }

            var error = validate?.Invoke(s);
            if (error != null)
            {
                Err("  " + error);
                continue;
            }
            return s;
        }
    }

    public static int AskInt(string label, int min, int max)
    {
        while (true)
        {
            Console.Write($"  {label}: ");
            if (int.TryParse(Read(), out var n) && n >= min && n <= max) return n;
            Err($"  Введите число от {min} до {max}.");
        }
    }

    public static decimal AskDecimal(string label, decimal min = 0)
    {
        while (true)
        {
            Console.Write($"  {label}: ");
            var s = Read().Replace(',', '.').Replace(" ", "");
            if (decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) && v >= min)
                return v;
            Err($"  Введите число не меньше {min.ToString(CultureInfo.InvariantCulture)}.");
        }
    }

    public static DateTime AskDate(string label, DateTime? defaultValue = null)
    {
        while (true)
        {
            Console.Write($"  {label}: ");
            var s = Read();
            if (s.Length == 0 && defaultValue.HasValue) return defaultValue.Value;
            if (DateTime.TryParseExact(s, "dd.MM.yyyy", Ru, DateTimeStyles.None, out var d)) return d;
            Err("  Формат даты: дд.мм.гггг");
        }
    }

    public static T AskEnum<T>(string label) where T : struct, Enum
    {
        var values = Enum.GetValues<T>();
        for (int i = 0; i < values.Length; i++)
            Console.WriteLine($"    {i + 1}. {values[i]}");
        return values[AskInt(label, 1, values.Length) - 1];
    }

    public static bool Confirm(string label)
    {
        while (true)
        {
            Console.Write($"  {label} (д/н): ");
            var s = Read().ToLowerInvariant();
            if (s is "д" or "да" or "y" or "yes") return true;
            if (s is "н" or "нет" or "n" or "no") return false;
            Err("  Ответьте «д» или «н».");
        }
    }

    public static int Menu(string title, string zeroLabel, params string[] items)
    {
        Title(title);
        for (int i = 0; i < items.Length; i++)
            Console.WriteLine($"  {i + 1}. {items[i]}");
        Console.WriteLine($"  0. {zeroLabel}");
        Console.WriteLine();
        return AskInt("Выбор", 0, items.Length);
    }
}
