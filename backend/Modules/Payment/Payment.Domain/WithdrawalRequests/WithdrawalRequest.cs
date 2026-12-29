using Payment.Domain.Requests;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.WithdrawalRequests;

public sealed class WithdrawalRequest : AggregateRoot
{
    public Guid WalletId { get; private set; }
    public decimal Amount { get; private set; }
    public WalletRequestStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public string? RejectionReason { get; private set; }

    /// <summary>The record of the decision, or <c>null</c> while the request waits and for decisions made before records existed.</summary>
    public RequestDecision? Decision { get; private set; }

    private WithdrawalRequest() { }

    public WithdrawalRequest(Guid walletId, decimal amount) : base(Guid.NewGuid())
    {
        if (amount <= 0)
        {
            throw new DomainException("A withdrawal request requires an amount greater than zero.");
        }

        WalletId = walletId;
        Amount = amount;
        Status = WalletRequestStatus.Pending;
        CreatedAt = DateTime.UtcNow;
    }

    public void Approve(RequestDecision decision)
    {
        if (Status != WalletRequestStatus.Pending)
        {
            throw new DomainException("A withdrawal request that has been decided cannot be decided again.");
        }

        Status = WalletRequestStatus.Approved;
        Decision = decision;
    }

    public void Reject(string reason, RequestDecision decision)
    {
        if (Status != WalletRequestStatus.Pending)
        {
            throw new DomainException("A withdrawal request that has been decided cannot be decided again.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("A rejected withdrawal request requires a reason.");
        }

        Status = WalletRequestStatus.Rejected;
        RejectionReason = reason;
        Decision = decision;
    }
}
