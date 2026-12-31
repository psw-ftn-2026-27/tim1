using Payment.Domain.ScratchCards;

namespace Payment.Application.ScratchCards;

public interface IScratchCardRepository
{
    Task<ScratchCard?> GetByUserAndDateAsync(Guid userId, DateOnly scratchDate);
    void Add(ScratchCard card);
}
