namespace AdAgency;

public record RevenueRow(string Tenant, int Contracts, decimal Rent, decimal Works)
{
    public decimal Total => Rent + Works;
}

public record DistrictRow(string District, int Total, int Busy)
{
    public int Free => Total - Busy;
}

public record ExpiringRow(string Contract, string Tenant, string Billboard, DateTime End, int DaysLeft);

/// <summary>Отчёты для руководства агентства.</summary>
public class ReportService
{
    private readonly AgencyService _svc;

    public ReportService(AgencyService svc) => _svc = svc;

    /// <summary>Выручка по арендаторам за договоры, подписанные в период (включительно).</summary>
    public List<RevenueRow> Revenue(DateTime from, DateTime to) =>
        _svc.Contracts
            .Where(c => c.SignDate.Date >= from.Date && c.SignDate.Date <= to.Date)
            .GroupBy(c => c.TenantInn)
            .Select(g => new RevenueRow(
                _svc.FindTenant(g.Key)?.Title ?? g.Key,
                g.Count(),
                g.Sum(c => c.RentTotal),
                g.Sum(c => c.WorksTotal)))
            .OrderByDescending(r => r.Total)
            .ToList();

    /// <summary>Сколько щитов в каждом районе занято на указанную дату.</summary>
    public List<DistrictRow> DistrictLoad(DateTime day) =>
        _svc.Billboards
            .GroupBy(b => b.District)
            .Select(g => new DistrictRow(
                g.Key,
                g.Count(),
                g.Count(b => _svc.FindBusy(b.RegNumber, day, day) != null)))
            .OrderBy(r => r.District)
            .ToList();

    /// <summary>Аренды, которые заканчиваются в ближайшие days дней (включая сегодня).</summary>
    public List<ExpiringRow> Expiring(DateTime today, int days) =>
        _svc.Contracts
            .SelectMany(c => c.Rentals.Select(r => (Contract: c, Line: r)))
            .Where(x => x.Line.End.Date >= today.Date && x.Line.End.Date <= today.Date.AddDays(days))
            .OrderBy(x => x.Line.End)
            .Select(x => new ExpiringRow(
                x.Contract.Number,
                _svc.FindTenant(x.Contract.TenantInn)?.Title ?? x.Contract.TenantInn,
                x.Line.BillboardRegNumber,
                x.Line.End,
                (x.Line.End.Date - today.Date).Days))
            .ToList();
}
