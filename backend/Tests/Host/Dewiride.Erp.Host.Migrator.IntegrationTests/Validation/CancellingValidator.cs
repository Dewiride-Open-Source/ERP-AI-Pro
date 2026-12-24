using Microsoft.Extensions.Options;

namespace Dewiride.Erp.Host.Migrator.IntegrationTests.Validation;

public sealed class CancellingValidator(CancellationTokenSource run, RunRecorder recorder) : IAsyncValidateOptions<StartOptions>, IDisposable
{
    public ValidateOptionsResult Validate(string? name, StartOptions options) =>
        ValidateOptionsResult.Fail("These options are validated asynchronously only.");

    public async Task<ValidateOptionsResult> ValidateAsync(string? name, StartOptions options, CancellationToken cancellationToken = default)
    {
        recorder.Record(nameof(ValidateAsync));
        await run.CancelAsync();
        cancellationToken.ThrowIfCancellationRequested();

        return ValidateOptionsResult.Success;
    }

    public void Dispose() => recorder.Record(nameof(Dispose));
}
