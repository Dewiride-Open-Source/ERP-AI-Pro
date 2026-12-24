namespace Dewiride.Erp.BuildingBlocks.Email.Delivery;

internal sealed record EmailFolder(string Path)
{
    public static EmailFolder OfThisComputer() =>
        new(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ERP-AI-Pro", "Emails"));
}
