using System.Globalization;
using Hv.Billing.Application;
using Hv.Billing.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Hv.Billing.Infrastructure;

public sealed class PaymentStore(PaymentDb db) : IPaymentStore
{
    private sealed record PaymentRow(Guid Id, Guid ReservationId, string Status, decimal Amount, string Currency, DateTimeOffset RecordedAt,
        Guid? ReversalId,decimal? ReversalAmount,string? ReversalCurrency,DateTimeOffset? ReversalRecordedAt,string? ReversalReasonCode);
    private IQueryable<PaymentRow> Query() => db.Database.SqlQuery<PaymentRow>($"""
        SELECT p.id AS "Id",p.reservation_id AS "ReservationId",p.status AS "Status",p.amount AS "Amount",
          p.currency AS "Currency",p.recorded_at AS "RecordedAt",r.id AS "ReversalId",r.amount AS "ReversalAmount",
          r.currency AS "ReversalCurrency",r.recorded_at AS "ReversalRecordedAt",r.reason_code AS "ReversalReasonCode"
          FROM billing.payment_attempts p LEFT JOIN billing.payment_reversals r ON r.payment_id=p.id
        """);
    private static PaymentView View(PaymentRow row) => new(row.Id,row.ReservationId,row.Status,
        row.Amount.ToString("F2",CultureInfo.InvariantCulture),row.Currency,row.RecordedAt,
        row.ReversalId is Guid id ? new(id,row.ReversalAmount!.Value.ToString("F2",CultureInfo.InvariantCulture),row.ReversalCurrency!,row.ReversalRecordedAt!.Value,row.ReversalReasonCode!) : null,
        "DEMOSTRACIÓN — sin validez fiscal");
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
    public async Task<ApprovedPayment?> LockApprovedAsync(Guid reservationId,CancellationToken ct) =>
        (await db.Database.SqlQuery<ApprovedPayment>($"""
            SELECT id AS "Id",reservation_id AS "ReservationId",amount AS "Amount",currency AS "Currency"
            FROM billing.payment_attempts WHERE reservation_id={reservationId} AND status='APROBADO' FOR UPDATE
            """).ToListAsync(ct)).SingleOrDefault();
    public async Task ReverseAsync(ApprovedPayment payment,Guid actor,string reasonCode,DateTimeOffset now,CancellationToken ct) =>
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO billing.payment_reversals(id,payment_id,reservation_id,amount,currency,payment_status,recorded_at,reason_code,recorded_by)
            VALUES({Guid.NewGuid()},{payment.Id},{payment.ReservationId},{payment.Amount},{payment.Currency},'APROBADO',{now},{reasonCode},{actor})
            """,ct);
}
