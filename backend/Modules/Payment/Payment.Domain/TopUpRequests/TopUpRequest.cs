using Payment.Domain.Requests;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.TopUpRequests;

public sealed class TopUpRequest : AggregateRoot
{
    public Guid WalletId { get; private set; }
    public decimal Amount { get; private set; }
    public WalletRequestStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public string? RejectionReason { get; private set; }

    /// <summary>The record of the decision, or <c>null</c> while the request waits and for decisions made before records existed.</summary>
    public RequestDecision? Decision { get; private set; }

    /// <summary>True when the request is approved and its record says the system decided.</summary>
    public bool IsApprovedBySystem => Status == WalletRequestStatus.Approved && Decision?.DecidedBy == DecisionMaker.System;

    /// <summary>
    /// True when the request is approved and the system did not decide it. An approval without a
    /// record, made before risk was assessed, counts as an administrator's.
    /// </summary>
    public bool IsApprovedByAdministrator => Status == WalletRequestStatus.Approved && !IsApprovedBySystem;

    private TopUpRequest() { }

    public TopUpRequest(Guid walletId, decimal amount) : base(Guid.NewGuid())
    {
        if (amount <= 0)
        {
            throw new DomainException("A top-up request requires an amount greater than zero.");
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
            throw new DomainException("A top-up request that has been decided cannot be decided again.");
        }

        Status = WalletRequestStatus.Approved;
        Decision = decision;
    }

    public void Reject(string reason, RequestDecision decision)
    {
        if (Status != WalletRequestStatus.Pending)
        {
            throw new DomainException("A top-up request that has been decided cannot be decided again.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("A rejected top-up request requires a reason.");
        }

        Status = WalletRequestStatus.Rejected;
        RejectionReason = reason;
        Decision = decision;
    }
}
