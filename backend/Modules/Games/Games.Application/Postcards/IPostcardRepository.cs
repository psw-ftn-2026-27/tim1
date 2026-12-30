using Games.Domain.Postcards;

namespace Games.Application.Postcards;

public interface IPostcardRepository
{
    Task<Postcard?> GetOwnedAsync(Guid ownerId, Guid sessionId);
    Task<TResult> WithSessionLockAsync<TResult>(Guid sessionId, Func<Task<TResult>> operation);
    void Add(Postcard postcard);
}
