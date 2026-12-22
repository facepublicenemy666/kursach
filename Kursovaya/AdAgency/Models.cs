using System.Text.Json.Serialization;

namespace AdAgency;

public enum LegalForm { ООО, АО, ПАО, ЗАО, ИП, Другое }

public enum PaymentType { Еженедельная, Ежемесячная, Ежеквартальная, Единовременная }

/// <summary>Рекламный щит — неделимая рекламная единица.</summary>
public class Billboard
{
    public string RegNumber { get; set; } = "";
    public string District { get; set; } = "";
    public string Address { get; set; } = "";
    public string LocationDescription { get; set; } = "";
    public double UsableArea { get; set; }
}

/// <summary>Арендатор (ключ — ИНН).</summary>
public class Tenant
{
    public string Name { get; set; } = "";
    public LegalForm Status { get; set; }
    public string LegalAddress { get; set; } = "";
    public string DirectorName { get; set; } = "";
    public string DirectorPhone { get; set; } = "";
    public string ContactPerson { get; set; } = "";
    public string ContactPhone { get; set; } = "";
    public string Bank { get; set; } = "";
    public string AccountNumber { get; set; } = "";
    public string Inn { get; set; } = "";

    [JsonIgnore]
    public string Title => Status == LegalForm.ИП ? $"ИП {Name}" : $"{Status} «{Name}»";
}

/// <summary>Строка договора: один щит на конкретный срок.</summary>
public class RentalLine
{
    public string BillboardRegNumber { get; set; } = "";
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public decimal RentCost { get; set; }
    public string PhotoPath { get; set; } = "";
}

/// <summary>Позиция работ по изготовлению рекламы.</summary>
public class AdWork
{
    public string Description { get; set; } = "";
    public decimal Cost { get; set; }
}

public class Contract
{
    public string Number { get; set; } = "";
    public DateTime SignDate { get; set; }
    public string TenantInn { get; set; } = "";
    public string Responsible { get; set; } = "";
    public PaymentType Payment { get; set; }
    public string AdditionalTerms { get; set; } = "";
    public List<RentalLine> Rentals { get; set; } = new();
    public List<AdWork> Works { get; set; } = new();

    [JsonIgnore] public decimal RentTotal => Rentals.Sum(r => r.RentCost);
    [JsonIgnore] public decimal WorksTotal => Works.Sum(w => w.Cost);
    [JsonIgnore] public decimal TotalCost => RentTotal + WorksTotal;
}
