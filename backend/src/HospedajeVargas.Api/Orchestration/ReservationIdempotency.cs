using System.Text.Json;
using Hv.Reservations.Application;
using Hv.Reservations.Contracts;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace HospedajeVargas.Api.Orchestration;
public sealed class ReservationIdempotency(NpgsqlConnection connection,DbContext identity) : IReservationIdempotency
{
    private NpgsqlTransaction Transaction()=> (NpgsqlTransaction)(identity.Database.CurrentTransaction?.GetDbTransaction() ?? throw new InvalidOperationException("Se requiere transacción compartida."));
    public async Task<IdempotentResult?> ReplayAsync(Guid actor,string operation,Guid key,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("SELECT fingerprint,result_snapshot::text FROM identity.idempotency_records WHERE actor_id=@actor AND operation_id=@operation AND key=@key FOR UPDATE",connection,Transaction());
        cmd.Parameters.AddWithValue("actor",actor);cmd.Parameters.AddWithValue("operation",operation);cmd.Parameters.AddWithValue("key",key);
        await using var reader=await cmd.ExecuteReaderAsync(ct);if(!await reader.ReadAsync(ct))return null;
        var fingerprint=reader.GetFieldValue<byte[]>(0);var snapshot=reader.GetString(1);
        return new(fingerprint,JsonSerializer.Deserialize<ReservationView>(snapshot) ?? throw new InvalidOperationException("Resultado idempotente incompleto."));
    }
    public async Task SaveAsync(Guid actor,string operation,Guid key,byte[] fingerprint,ReservationView result,DateTimeOffset now,CancellationToken ct)
    {
        await using var cmd=new NpgsqlCommand("""
            INSERT INTO identity.idempotency_records(actor_id,operation_id,key,fingerprint,resource_id,http_status,result_schema_version,result_snapshot,created_at,completed_at)
            VALUES(@actor,@operation,@key,@fingerprint,@resource,201,1,CAST(@snapshot AS jsonb),@now,@now)
            """,connection,Transaction());
        cmd.Parameters.AddWithValue("actor",actor);cmd.Parameters.AddWithValue("operation",operation);cmd.Parameters.AddWithValue("key",key);
        cmd.Parameters.AddWithValue("fingerprint",fingerprint);cmd.Parameters.AddWithValue("resource",result.Id);
        cmd.Parameters.AddWithValue("snapshot",JsonSerializer.Serialize(result));cmd.Parameters.AddWithValue("now",now);await cmd.ExecuteNonQueryAsync(ct);
    }
}
