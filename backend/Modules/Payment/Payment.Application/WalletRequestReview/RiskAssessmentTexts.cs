using Payment.Domain.Requests;

namespace Payment.Application.WalletRequestReview;

/// <summary>
/// Turns an assessment into the reasons shown to the administrator. Only kind, value and skip
/// reason are stored; the wording is made here when read, so old records follow a new wording.
/// </summary>
public static class RiskAssessmentTexts
{
    public static RiskAssessmentDto ToDto(RiskAssessment assessment)
    {
        return new RiskAssessmentDto(
            assessment.Level,
            assessment.Score,
            MainReasonOf(assessment),
            [.. assessment.Signals.Select(ToDto)]);
    }

    private static string MainReasonOf(RiskAssessment assessment)
    {
        if (assessment.Level == RiskLevel.Unknown)
        {
            return "Korisnik nema istoriju";
        }

        var strongest = assessment.StrongestSignal;
        return strongest is null || strongest.Contribution == 0 ? "Nema upozorenja" : TextOf(strongest);
    }

    private static RiskSignalDto ToDto(RiskSignal signal)
    {
        return new RiskSignalDto(signal.Kind, signal.Value, signal.Contribution, signal.SkippedBecause, TextOf(signal));
    }

    private static string TextOf(RiskSignal signal)
    {
        if (signal.SkippedBecause is not null)
        {
            return $"{NameOf(signal.Kind)}: preskočeno, {SkipTextOf(signal.SkippedBecause.Value)}";
        }

        var value = signal.Value!.Value;
        return signal.Kind switch
        {
            RiskSignalKind.PendingAmount => $"Zahtevi na čekanju iznose {value:0.##} puta prosek odobrenih",
            RiskSignalKind.TimeSinceFirstTransaction => $"Prva transakcija je pre {value:0.##} dana",
            RiskSignalKind.WithdrawalsAgainstTopUps => $"Isplate koje zarada ne pokriva su {value:0.##} dopuna",
            RiskSignalKind.UnspentTopUps => $"Nepotrošeno je {value:0.##} dopunjenog novca",
            _ => $"Odbijeno je {value:0.##} rešenih zahteva"
        };
    }

    private static string NameOf(RiskSignalKind kind)
    {
        return kind switch
        {
            RiskSignalKind.PendingAmount => "Iznos zahteva",
            RiskSignalKind.TimeSinceFirstTransaction => "Vreme od prve transakcije",
            RiskSignalKind.WithdrawalsAgainstTopUps => "Isplate prema dopunama",
            RiskSignalKind.UnspentTopUps => "Potrošnja dopunjenog novca",
            _ => "Odbijeni zahtevi"
        };
    }

    private static string SkipTextOf(SkipReason reason)
    {
        return reason switch
        {
            SkipReason.NoApprovedRequests => "nema odobrenih zahteva iste vrste",
            SkipReason.NoTransactions => "nema transakcija",
            SkipReason.NoTopUpsAndNoEarnings => "nema dopuna ni zarade od prodaje",
            SkipReason.NoTopUps => "nema dopuna",
            SkipReason.NoResolvedRequests => "nema ranije rešenih zahteva",
            _ => "ne odnosi se na ovaj zahtev"
        };
    }
}
