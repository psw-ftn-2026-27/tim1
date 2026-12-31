using Microsoft.EntityFrameworkCore;
using Payment.Application.ScratchCards;
using Payment.Domain.ScratchCards;

namespace Payment.Infrastructure.Persistence.ScratchCards;

internal sealed class ScratchCardRepository : IScratchCardRepository
{
    private readonly PaymentDbContext _dbContext;

    public ScratchCardRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ScratchCard?> GetByUserAndDateAsync(Guid userId, DateOnly scratchDate)
    {
        return _dbContext.ScratchCards.FirstOrDefaultAsync(card =>
            card.UserId == userId && card.ScratchDate == scratchDate);
    }

    public void Add(ScratchCard card)
    {
        _dbContext.ScratchCards.Add(card);
    }
}
