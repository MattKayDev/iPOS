namespace iPOS.Shared.Services;

public enum CardTerminalProvider
{
    StandaloneExternal = 0, // Any existing Dojo / SumUp / Square / Tyl / Worldpay PDQ
    StripeTerminal = 1,
    DojoCloud = 2,
    VivaWalletPos = 3
}

public sealed record TerminalPaymentResult(
    bool Approved,
    string? TransactionReference,
    string? ErrorMessage = null);

/// <summary>
/// Abstraction for pushing counter/kiosk card totals to an integrated PDQ terminal
/// (Stripe Terminal / Tap to Pay, Dojo Cloud API, Viva Wallet POS) or confirming on a standalone reader.
/// </summary>
public interface IPaymentTerminalService
{
    CardTerminalProvider Provider { get; }
    Task<TerminalPaymentResult> RequestPaymentAsync(decimal amount, string currencyCode, string orderReference, CancellationToken ct = default);
    Task CancelPendingAsync(CancellationToken ct = default);
}

/// <summary>
/// Default card-reader-agnostic implementation for takeaways using their existing countertop PDQ.
/// </summary>
public sealed class StandaloneExternalTerminalService : IPaymentTerminalService
{
    public CardTerminalProvider Provider => CardTerminalProvider.StandaloneExternal;

    public Task<TerminalPaymentResult> RequestPaymentAsync(decimal amount, string currencyCode, string orderReference, CancellationToken ct = default)
        => Task.FromResult(new TerminalPaymentResult(true, $"EXT-{orderReference}"));

    public Task CancelPendingAsync(CancellationToken ct = default) => Task.CompletedTask;
}
