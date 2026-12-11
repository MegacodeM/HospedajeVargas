using System.Globalization;
using Hv.Billing.Application;
using Hv.Billing.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hv.Billing.Infrastructure;

public sealed class PaymentStore(PaymentDb db) : IPaymentStore
{
    private sealed record PaymentRow(Guid Id, Guid ReservationId, string Status, decimal Amount, string Currency, DateTimeOffset RecordedAt);
    private IQueryable<PaymentRow> Query() => db.Database.SqlQuery<PaymentRow>($"""
        SELECT id AS "Id",reservation_id AS "ReservationId",status AS "Status",amount AS "Amount",
          currency AS "Currency",recorded_at AS "RecordedAt" FROM billing.payment_attempts
        """);
    private static PaymentView View(PaymentRow row) => new(row.Id,row.ReservationId,row.Status,
        row.Amount.ToString("F2",CultureInfo.InvariantCulture),row.Currency,row.RecordedAt,null,"DEMOSTRACIÓN — sin validez fiscal");
    public async Task InsertAsync(Guid id,Guid reservationId,decimal amount,string currency,string status,string scenario,
        DateTimeOffset now,Guid actor,CancellationToken ct) => await db.Database.ExecuteSqlInterpolatedAsync($"""
        INSERT INTO billing.payment_attempts(id,reservation_id,amount,currency,status,scenario,recorded_at,recorded_by)
        VALUES({id},{reservationId},{amount},{currency},{status},{scenario},{now},{actor})
        """,ct);
    public async Task<PaymentPage> ListAsync(Guid reservationId,int page,int pageSize,CancellationToken ct)
    {
        var query=Query().Where(x=>x.ReservationId==reservationId);var total=await query.CountAsync(ct);
        var offset=((long)page-1)*pageSize;
        var rows=offset>=total ? [] : await query.OrderByDescending(x=>x.RecordedAt).ThenBy(x=>x.Id).Skip((int)offset).Take(pageSize).ToListAsync(ct);
        return new(rows.Select(View).ToList(),page,pageSize,total);
    }
    public async Task<PaymentView?> GetAsync(Guid reservationId,Guid paymentId,CancellationToken ct)
    {
        var row=await Query().SingleOrDefaultAsync(x=>x.ReservationId==reservationId && x.Id==paymentId,ct);
        return row is null ? null : View(row);
    }
}
