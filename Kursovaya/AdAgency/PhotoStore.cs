namespace AdAgency;

/// <summary>Хранилище фотографий щитов: копирует файл в папку программы.</summary>
public class PhotoStore
{
    private static readonly string[] Allowed = { ".jpg", ".jpeg", ".png", ".bmp", ".gif" };

    private readonly string _dir;

    public PhotoStore(string dir) => _dir = dir;

    /// <summary>Проверяет, что файл существует и это рисунок. Возвращает текст ошибки или null.</summary>
    public string? Validate(string path)
    {
        if (!File.Exists(path)) return "Файл не найден.";
        if (!Allowed.Contains(Path.GetExtension(path).ToLowerInvariant()))
            return "Нужен рисунок: jpg, png, bmp или gif.";
        return null;
    }

    /// <summary>Копирует фото в папку хранилища, возвращает путь относительно папки программы.</summary>
    public string Save(string source, string contractNumber, string billboardReg)
    {
        Directory.CreateDirectory(_dir);
        var safe = string.Concat($"{contractNumber}_{billboardReg}".Select(ch => char.IsLetterOrDigit(ch) ? ch : '-'));
        var name = safe + Path.GetExtension(source).ToLowerInvariant();
        File.Copy(source, Path.Combine(_dir, name), overwrite: true);
        return Path.Combine(Path.GetFileName(_dir), name);
    }
}
