using System.Security.Claims;
using Hv.Identity.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Hv.Identity.Presentation;

public static class IdentityAuthentication
{
    private sealed record LoginResponse(DirectoryUser User, string? ReturnPath);
    public static void MapIdentityAuthentication(this WebApplication app)
    {
        app.MapPost("/api/v1/auth/register", Register).Produces<DirectoryUser>(201);
        app.MapPost("/api/v1/auth/login", Login).Produces<LoginResponse>();
        app.MapGet("/api/v1/auth/me", Me).Produces<DirectoryUser>();
        app.MapPost("/api/v1/auth/logout", Logout).Produces(204);
        app.MapPost("/api/v1/admin/users", CreateWorker).Produces<DirectoryUser>(201);
        app.MapPatch("/api/v1/admin/users/{id:guid}", UpdateAccount).Produces<DirectoryUser>();
    }
    private static Guid Correlation(HttpContext http) => (Guid)http.Items["CorrelationId"]!;
    private static bool Actor(HttpContext http, out Guid id, out Guid session)
    {
        id = Guid.Empty; session = Guid.Empty;
        return http.User.Identity?.IsAuthenticated == true && Guid.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out id) && Guid.TryParse(http.User.FindFirstValue("hv-session-id"), out session);
    }
    private static async Task<IResult> Register(RegisterCustomer input, HttpContext http, IIdentityFacade facade)
    {
        if (http.User.Identity?.IsAuthenticated == true) return Results.StatusCode(403);
        var result = await facade.RegisterAsync(input, Correlation(http), http.RequestAborted);
        if (result.ProblemCode is not null) http.Items["ProblemCode"] = result.ProblemCode;
        return result.Status == 201 ? Results.Json(result.User, statusCode: 201) : Results.StatusCode(result.Status);
    }
    private static async Task<IResult> Login(LoginRequest input, HttpContext http, IIdentityFacade facade)
    {
        if (http.User.Identity?.IsAuthenticated == true) return Results.StatusCode(403);
        var result = await facade.LoginAsync(input, http.Connection.RemoteIpAddress?.MapToIPv6().ToString() ?? "", Correlation(http), http.RequestAborted);
        if (result.ProblemCode is not null) http.Items["ProblemCode"] = result.ProblemCode;
        if (result.RetryAfter is not null) http.Response.Headers.RetryAfter = result.RetryAfter.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (result.Status != 200) return Results.StatusCode(result.Status);
        var claims = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, result.User!.Id.ToString()), new Claim("hv-session-id", result.SessionId!.Value.ToString())], "hv-session"));
        await http.SignInAsync("hv-session", claims);
        http.Response.Headers.CacheControl = "no-store";
        return Results.Ok(new { user = result.User, returnPath = result.ReturnPath });
    }
    private static async Task<IResult> Me(HttpContext http, IIdentityFacade facade)
    {
        if (!Actor(http, out var id, out _)) return Results.StatusCode(401);
        var user = await facade.GetUserAsync(id, http.RequestAborted);
        if (user is null) return Results.StatusCode(401);
        http.Response.Headers.CacheControl = "no-store";
        return Results.Ok(user);
    }
    private static async Task<IResult> Logout(HttpContext http, IIdentityFacade facade)
    {
        if (!Actor(http, out var id, out var session)) return Results.StatusCode(401);
        var revoked = await facade.LogoutAsync(id, session, http.User.FindFirstValue(ClaimTypes.Role)!, Correlation(http), http.RequestAborted);
        await http.SignOutAsync("hv-session");
        return revoked ? Results.NoContent() : Results.StatusCode(401);
    }
    private static async Task<IResult> UpdateAccount(Guid id, UpdateUser input, HttpContext http, IIdentityFacade facade)
    {
        if (!Actor(http, out var actor, out var session)) return Results.StatusCode(401);
        if (!http.User.IsInRole("ADMIN")) return Results.StatusCode(403);
        var result = await facade.UpdateUserAsync(actor, session, id, Correlation(http), input, http.RequestAborted);
        return result.Status == 200 ? Results.Ok(result.User) : Results.StatusCode(result.Status);
    }
    private static async Task<IResult> CreateWorker(CreateStaff input, HttpContext http, IIdentityFacade facade)
    {
        if (!Actor(http, out var actor, out var session)) return Results.StatusCode(401);
        if (!http.User.IsInRole("ADMIN")) return Results.StatusCode(403);
        var result = await facade.CreateStaffAsync(actor, session, Correlation(http), input, http.RequestAborted);
        if (result.Status == 409) http.Items["ProblemCode"] = "DUPLICATE_RESOURCE";
        return result.Status == 201 ? Results.Json(result.User, statusCode: 201) : Results.StatusCode(result.Status);
    }
}
