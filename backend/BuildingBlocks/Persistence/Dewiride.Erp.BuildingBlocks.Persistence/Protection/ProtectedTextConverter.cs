using Dewiride.Erp.BuildingBlocks.Encryption.Fields;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Dewiride.Erp.BuildingBlocks.Persistence.Protection;

internal sealed class ProtectedTextConverter(IFieldProtector protector, string purpose) : ValueConverter<string, byte[]>(
    text => protector.ProtectText(text, purpose),
    stored => protector.UnprotectText(stored, purpose));
