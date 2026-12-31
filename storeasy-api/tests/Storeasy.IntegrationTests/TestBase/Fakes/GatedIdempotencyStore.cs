using Milvasoft.Middlewares.Idempotency;

namespace Storeasy.IntegrationTests.TestBase.Fakes;

/// <summary>
/// Wraps the real <see cref="IIdempotencyStore"/> and holds <see cref="CompleteAsync"/> until <see cref="Gate.Release"/>
/// is called, so a test can send a retry while the first attempt is still running (between its claim and its stored
/// response). Everything else is the real store.
/// </summary>
/// <param name="inner"></param>
/// <param name="gate"></param>
public sealed class GatedIdempotencyStore(IIdempotencyStore inner, GatedIdempotencyStore.Gate gate) : IIdempotencyStore
{
    private readonly IIdempotencyStore _inner = inner;
    private readonly Gate _gate = gate;

    /// <summary>
    /// The shared switch of a test: <see cref="Reached"/> completes when the first attempt waits to store its response,
    /// <see cref="Release"/> lets it continue.
    /// </summary>
    public sealed class Gate
    {
        private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Completes when an attempt is held before storing its response.</summary>
        public Task Reached => _reached.Task;

        /// <summary>Lets the held attempt store its response.</summary>
        public void Release() => _released.TrySetResult();

        internal Task WaitAsync()
        {
            _reached.TrySetResult();

            return _released.Task;
        }
    }

    /// <inheritdoc/>
    public Task<IdempotencyReservation> ReserveAsync(string key, string fingerprint, TimeSpan duration, CancellationToken cancellationToken)
        => _inner.ReserveAsync(key, fingerprint, duration, cancellationToken);

    /// <inheritdoc/>
    public async Task<bool> CompleteAsync(IdempotencyReservation reservation, IdempotentResponse response, TimeSpan retentionPeriod, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync();

        return await _inner.CompleteAsync(reservation, response, retentionPeriod, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<bool> ReleaseAsync(IdempotencyReservation reservation, CancellationToken cancellationToken) => _inner.ReleaseAsync(reservation, cancellationToken);
}
