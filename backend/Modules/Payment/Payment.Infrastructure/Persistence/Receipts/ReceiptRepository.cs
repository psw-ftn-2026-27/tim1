using Payment.Application.Receipts;
using Payment.Domain.Receipts;

namespace Payment.Infrastructure.Persistence.Receipts;

internal sealed class ReceiptRepository : IReceiptRepository
{
    private readonly PaymentDbContext _dbContext;

    public ReceiptRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(Receipt receipt)
    {
        _dbContext.Receipts.Add(receipt);
    }
}
