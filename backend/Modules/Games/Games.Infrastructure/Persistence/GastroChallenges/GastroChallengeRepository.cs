using Games.Application.GastroChallenges;
using Games.Domain.GastroChallenges;
using Microsoft.EntityFrameworkCore;

namespace Games.Infrastructure.Persistence.GastroChallenges;

internal sealed class GastroChallengeRepository : IGastroChallengeRepository
{
    private readonly GamesDbContext _dbContext;

    public GastroChallengeRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<GastroChallenge?> GetByIdAsync(Guid id)
    {
        return _dbContext.GastroChallenges.SingleOrDefaultAsync(challenge => challenge.Id == id);
    }

    public void Add(GastroChallenge challenge)
    {
        _dbContext.GastroChallenges.Add(challenge);
    }
}
