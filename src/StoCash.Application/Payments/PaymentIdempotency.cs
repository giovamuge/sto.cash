namespace StoCash.Application.Payments;

/// <param name="Key">The Idempotency-Key header, as the integrator sent it.</param>
/// <param name="Fingerprint">A digest of the request body, so a reused key with a different request is caught.</param>
public sealed record PaymentIdempotency(string Key, string Fingerprint);
