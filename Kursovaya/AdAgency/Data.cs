using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AdAgency;

public class Database
{
    public List<Billboard> Billboards { get; set; } = new();
    public List<Tenant> Tenants { get; set; } = new();
    public List<Contract> Contracts { get; set; } = new();
}

/// <summary>Хранение базы в JSON-файле.</summary>
public class Storage
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _path;

    public Database Db { get; private set; } = new();

    public Storage(string path) => _path = path;

    public void Load()
    {
        if (File.Exists(_path))
        {
            try
            {
                Db = JsonSerializer.Deserialize<Database>(File.ReadAllText(_path), Options) ?? new Database();
                return;
            }
            catch (JsonException)
            {
                // файл повреждён — начнём с демо-данных
            }
        }

        Db = Seed.Create();
        Save();
    }

    public void Save() => File.WriteAllText(_path, JsonSerializer.Serialize(Db, Options));
}

/// <summary>Демонстрационные данные для первого запуска.</summary>
public static class Seed
{
    public static Database Create() => new()
    {
        Billboards =
        {
            new Billboard { RegNumber = "Щ-001", District = "Центральный", Address = "ул. Ленина, 12",
                LocationDescription = "Перекрёсток с пр. Мира, напротив ТЦ, сторона А", UsableArea = 18 },
            new Billboard { RegNumber = "Щ-002", District = "Железнодорожный", Address = "Красный проспект, 50",
                LocationDescription = "Вдоль проезжей части, виден со стороны вокзала", UsableArea = 12 },
            new Billboard { RegNumber = "Щ-003", District = "Октябрьский", Address = "ул. Богдана Хмельницкого, 7",
                LocationDescription = "Развязка у съезда на мост", UsableArea = 36 },
            new Billboard { RegNumber = "Щ-004", District = "Советский", Address = "ул. Пирогова, 25",
                LocationDescription = "Остановка «Университет», стена здания", UsableArea = 9 },
        },
        Tenants =
        {
            new Tenant { Name = "Сибирский Хлеб", Status = LegalForm.ООО,
                LegalAddress = "г. Новосибирск, ул. Кирова, 3",
                DirectorName = "Петров Иван Сергеевич", DirectorPhone = "+7 (383) 210-00-01",
                ContactPerson = "Соколова Анна Викторовна", ContactPhone = "+7 (913) 000-11-22",
                Bank = "ПАО Сбербанк", AccountNumber = "40702810000000000001", Inn = "5401234567" },
            new Tenant { Name = "Орлов Андрей Павлович", Status = LegalForm.ИП,
                LegalAddress = "г. Новосибирск, ул. Советская, 18, кв. 4",
                DirectorName = "Орлов Андрей Павлович", DirectorPhone = "+7 (913) 111-22-33",
                ContactPerson = "Орлов Андрей Павлович", ContactPhone = "+7 (913) 111-22-33",
                Bank = "АО «Т-Банк»", AccountNumber = "40802810000000000002", Inn = "540123456789" },
        },
        Contracts =
        {
            new Contract
            {
                Number = "Д-2026/001",
                SignDate = new DateTime(2026, 9, 28),
                TenantInn = "5401234567",
                Responsible = "Смирнова Елена Викторовна",
                Payment = PaymentType.Ежемесячная,
                AdditionalTerms = "Замена баннера не чаще одного раза в месяц",
                Rentals =
                {
                    new RentalLine { BillboardRegNumber = "Щ-001", Start = new DateTime(2026, 10, 1),
                        End = new DateTime(2026, 12, 31), RentCost = 90000, PhotoPath = "photos/001.jpg" },
                    new RentalLine { BillboardRegNumber = "Щ-003", Start = new DateTime(2026, 10, 15),
                        End = new DateTime(2027, 1, 14), RentCost = 150000 },
                },
                Works =
                {
                    new AdWork { Description = "Печать баннера 6×3 м", Cost = 12000 },
                    new AdWork { Description = "Монтаж и демонтаж", Cost = 6000 },
                }
            }
        }
    };
}
