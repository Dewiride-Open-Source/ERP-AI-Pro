using Dewiride.Erp.BuildingBlocks.Encryption.Keys;
using Microsoft.Extensions.Options;

namespace Dewiride.Erp.BuildingBlocks.Encryption.Fields;

internal sealed class FieldProtectionOptionsValidator : IValidateOptions<FieldProtectionOptions>
{
    public ValidateOptionsResult Validate(string? name, FieldProtectionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return EncryptionKeys.TryValidate(options, out var problem) ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(problem);
    }
}
