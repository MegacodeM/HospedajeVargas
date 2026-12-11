namespace Hv.Identity.Contracts;

public sealed record InitialAdministratorResult(bool Created, Guid? UserId);

public interface IInitialAdministrator
{
    Task<InitialAdministratorResult> CreateIfAbsentAsync(string name, string email, string password, CancellationToken cancellationToken = default);
}
