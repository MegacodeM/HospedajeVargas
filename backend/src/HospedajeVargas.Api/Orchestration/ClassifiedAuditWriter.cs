using Hv.Reporting.Contracts;
using Microsoft.AspNetCore.Routing;

namespace HospedajeVargas.Api.Orchestration;

// Clasificación a partir de la ruta declarada, nunca del cuerpo ni de la URL con datos.
public sealed class ClassifiedAuditWriter(IAuditPersistence inner,IHttpContextAccessor accessor) : IAuditWriter
{
    public Task AppendSuccessAsync(AuditFacts facts,CancellationToken cancellationToken=default) => inner.AppendSuccessAsync(Classify(facts),cancellationToken);
    public async Task<bool> AppendRejectionAsync(AuditFacts facts,CancellationToken cancellationToken=default)
    {
        var recorded=await inner.AppendRejectionAsync(facts,cancellationToken);
        if(recorded && accessor.HttpContext is { } context)context.Items["AuditRejectionRecorded"]=true;
        return recorded;
    }
    private AuditFacts Classify(AuditFacts facts)
    {
        if(facts.Action!=AuditAction.RESOURCE_CHANGED)return facts;
        var h=accessor.HttpContext; var route=(h?.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText?.TrimEnd('/').ToLowerInvariant(); var method=h?.Request.Method;
        var action=(route,method) switch
        {
            ("/api/v1/admin/room-types", "POST")=>AuditAction.ROOM_TYPE_CREATE,
            ("/api/v1/admin/room-types/{id:guid}", "PATCH")=>AuditAction.ROOM_TYPE_UPDATE,
            ("/api/v1/admin/rooms", "POST")=>AuditAction.ROOM_CREATE,
            ("/api/v1/admin/rooms/{id:guid}", "PATCH")=>AuditAction.ROOM_UPDATE,
            ("/api/v1/admin/rooms/{id:guid}/publication", "PUT")=>AuditAction.ROOM_PUBLISH,
            ("/api/v1/admin/rooms/{id:guid}/photo", "PUT")=>AuditAction.ROOM_PHOTO,
            ("/api/v1/admin/room-types/{id:guid}/base-rate", "PUT")=>AuditAction.RATE_BASE_UPDATE,
            ("/api/v1/admin/rates/festive", "POST")=>AuditAction.RATE_FESTIVE_CREATE,
            ("/api/v1/admin/rates/festive/{id:guid}", "PATCH")=>AuditAction.RATE_FESTIVE_UPDATE,
            ("/api/v1/operations/cleaning-tasks/{id:guid}/assignee", "PUT")=>AuditAction.CLEANING_ASSIGN,
            ("/api/v1/housekeeping/tasks/{id:guid}/start", "POST")=>AuditAction.CLEANING_START,
            ("/api/v1/housekeeping/tasks/{id:guid}/complete", "POST")=>AuditAction.CLEANING_COMPLETE,
            ("/api/v1/operations/rooms/{id:guid}/incidents", "POST")=>AuditAction.INCIDENT_CREATE,
            ("/api/v1/admin/incidents/{id:guid}/resolve", "POST")=>AuditAction.INCIDENT_RESOLVE,
            ("/api/v1/admin/rooms/{id:guid}/maintenance", "POST")=>AuditAction.MAINTENANCE_CREATE,
            ("/api/v1/admin/maintenance/{id:guid}/close", "POST")=>AuditAction.MAINTENANCE_CLOSE,
            ("/api/v1/reservations", "POST") or ("/api/v1/operations/reservations", "POST")=>AuditAction.RESERVATION_CREATE,
            ("/api/v1/reservations/{id:guid}/cancel", "POST")=>AuditAction.RESERVATION_CANCEL,
            ("/api/v1/operations/reservations/{id:guid}/no-show", "POST")=>AuditAction.RESERVATION_NO_SHOW,
            ("/api/v1/admin/reservations/{id:guid}/critical-cancellation", "POST")=>AuditAction.RESERVATION_CRITICAL_CANCEL,
            ("/api/v1/operations/reservations/{id:guid}/check-in", "POST")=>AuditAction.STAY_CHECK_IN,
            ("/api/v1/operations/reservations/{id:guid}/check-out", "POST")=>AuditAction.STAY_CHECK_OUT,
            ("/api/v1/reservations/{id:guid}/payments", "POST")=>AuditAction.PAYMENT_SIMULATE,
            ("/api/v1/admin/website/general", "PUT")=>AuditAction.WEBSITE_GENERAL_UPDATE,
            ("/api/v1/admin/website/contact", "PUT")=>AuditAction.WEBSITE_CONTACT_UPDATE,
            ("/api/v1/admin/website/policy-text", "PUT")=>AuditAction.WEBSITE_POLICY_UPDATE,
            ("/api/v1/admin/website/cover", "PUT")=>AuditAction.WEBSITE_COVER_UPDATE,
            ("/api/v1/admin/website/services", "POST")=>AuditAction.WEBSITE_SERVICE_CREATE,
            ("/api/v1/admin/website/services/{id:guid}", "PATCH")=>AuditAction.WEBSITE_SERVICE_UPDATE,
            _=>AuditAction.RESOURCE_CHANGED
        };
        return facts with { Action=action };
    }
}
