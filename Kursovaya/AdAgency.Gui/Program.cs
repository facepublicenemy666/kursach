using System.Globalization;

namespace AdAgency.Gui;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var ru = new CultureInfo("ru-RU");
        CultureInfo.CurrentCulture = ru;
        CultureInfo.CurrentUICulture = ru;

        // Данные лежат рядом с программой и сохраняются между запусками.
        var dataDir = AppContext.BaseDirectory;
        var storage = new Storage(Path.Combine(dataDir, "agency.json"));
        storage.Load();

        var service = new AgencyService(storage);
        var reports = new ReportService(service);
        var photos = new PhotoStore(Path.Combine(dataDir, "photos"));

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm(service, reports, photos, dataDir));
    }
}
