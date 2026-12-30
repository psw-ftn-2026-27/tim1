using Payment.Domain.Receipts;

namespace Payment.Application.Receipts;

public interface IReceiptRepository
{
    void Add(Receipt receipt);
}
