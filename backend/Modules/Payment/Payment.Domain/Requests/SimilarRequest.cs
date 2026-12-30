namespace Payment.Domain.Requests;

/// <summary>A resolved request found similar to the one being reviewed: its identifier and how alike they are, from 0 to 1.</summary>
public sealed record SimilarRequest(Guid RequestId, decimal Similarity);
