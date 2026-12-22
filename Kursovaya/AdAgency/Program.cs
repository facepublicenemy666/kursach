using System.Globalization;
using System.Text;
using AdAgency;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;
CultureInfo.CurrentCulture = Ui.Ru;

// Папку с данными можно передать первым аргументом (по умолчанию — рядом с программой).
var dataDir = args.Length > 0 ? args[0] : AppContext.BaseDirectory;
Directory.CreateDirectory(dataDir);

var storage = new Storage(Path.Combine(dataDir, "agency.json"));
storage.Load();

var service = new AgencyService(storage);
var reports = new ReportService(service);
var photos = new PhotoStore(Path.Combine(dataDir, "photos"));

try
{
    new App(service, reports, photos).Run();
}
catch (EndOfStreamException)
{
    // ввод закончился (например, поток закрыт) — просто выходим
}
