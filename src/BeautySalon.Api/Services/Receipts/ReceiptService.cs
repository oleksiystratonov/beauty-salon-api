using BeautySalon.Api.Common;
using BeautySalon.Api.Models;
using BeautySalon.Api.Repositories;

namespace BeautySalon.Api.Services.Receipts;

public class ReceiptDto
{
    public string VisitId { get; set; } = string.Empty;
    public VisitStatus Status { get; set; }
    public List<string> Lines { get; set; } = new();
    public decimal LinesTotal { get; set; }
    public decimal DepositDeducted { get; set; }
    public decimal AmountToPay { get; set; }
    public FlyweightStatsDto Flyweights { get; set; } = new();
}

public class FlyweightStatsDto
{
    public long LineRequests { get; set; }
    public int SharedLineTypes { get; set; }
    public long ObjectsSaved { get; set; }
    public List<string> Pool { get; set; } = new();
}

public interface IReceiptService
{
    Task<ReceiptDto> BuildReceiptAsync(string visitId);
    Task<List<ReceiptDto>> BuildAllReceiptsAsync();
    FlyweightStatsDto GetStats();
}

/// <summary>ЛР8: формування чеків візитів з використанням легковаговиків ReceiptLineType.</summary>
public class ReceiptService(IAppointmentRepository appointments, ReceiptLineTypeFactory factory) : IReceiptService
{
    public async Task<ReceiptDto> BuildReceiptAsync(string visitId)
    {
        var visit = await appointments.GetByIdAsync(visitId)
                    ?? throw new NotFoundException($"Візит з Id '{visitId}' не знайдено");
        if (visit.Status is not (VisitStatus.ServiceFinished or VisitStatus.Completed))
            throw new BusinessRuleException($"Чек формується після надання послуг (поточний статус: {visit.Status})");
        return Build(visit);
    }

    public async Task<List<ReceiptDto>> BuildAllReceiptsAsync() =>
        (await appointments.GetAllAsync())
            .Where(v => v.Status == VisitStatus.Completed)
            .OrderBy(v => v.StartTime)
            .Select(Build)
            .ToList();

    public FlyweightStatsDto GetStats() => new()
    {
        LineRequests = factory.Requests,
        SharedLineTypes = factory.PoolSize,
        ObjectsSaved = factory.Requests - factory.PoolSize,
        Pool = factory.PooledNames.ToList()
    };

    private ReceiptDto Build(AppointmentVisit visit)
    {
        var lines = new List<ReceiptLine>();
        var servicesDiscount = visit.Status == VisitStatus.Completed && visit.DiscountAmount > 0 && visit.ServicesTotal > 0
            ? visit.DiscountAmount - Math.Round(visit.HomeCosmeticsAmount * 0.05m, 2)
            : 0m;
        var discountRate = visit.ServicesTotal > 0 ? servicesDiscount / visit.ServicesTotal : 0m;

        lines.Add(new ReceiptLine(factory.Get("Послуга", visit.ServiceName, "посл.", visit.BasePrice), 1,
            Math.Round(visit.BasePrice * discountRate, 2)));
        foreach (var extra in visit.ExtraServices)
            lines.Add(new ReceiptLine(factory.Get("Супутня послуга", extra.Name, "посл.", extra.Price), 1,
                Math.Round(extra.Price * discountRate, 2)));
        foreach (var m in visit.UsedMaterials)
            lines.Add(new ReceiptLine(factory.Get("Матеріал", m.Name, m.Unit, 0m), m.Quantity, 0m));
        if (visit.HomeCosmeticsAmount > 0)
            lines.Add(new ReceiptLine(factory.Get("Косметика", "Домашня косметика", "компл.", visit.HomeCosmeticsAmount), 1,
                visit.DiscountAmount - servicesDiscount));

        var total = lines.Sum(l => l.Amount);
        return new ReceiptDto
        {
            VisitId = visit.Id!,
            Status = visit.Status,
            Lines = lines.Select(l => l.Text).ToList(),
            LinesTotal = total,
            DepositDeducted = visit.DepositAmount,
            AmountToPay = Math.Max(0, total - visit.DepositAmount),
            Flyweights = GetStats()
        };
    }
}
