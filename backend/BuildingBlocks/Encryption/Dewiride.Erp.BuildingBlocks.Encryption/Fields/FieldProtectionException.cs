namespace Dewiride.Erp.BuildingBlocks.Encryption.Fields;

public sealed class FieldProtectionException : Exception
{
    public FieldProtectionException()
    {
    }

    public FieldProtectionException(string message)
        : base(message)
    {
    }

    public FieldProtectionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
