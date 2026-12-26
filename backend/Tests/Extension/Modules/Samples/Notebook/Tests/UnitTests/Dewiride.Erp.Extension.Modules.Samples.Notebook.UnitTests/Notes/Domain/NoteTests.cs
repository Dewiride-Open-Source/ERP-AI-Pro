using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Domain;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.UnitTests.Notes.Domain;

public sealed class NoteTests
{
    [Fact]
    public void Create_NameWithSpacesAround_KeepsItTrimmedUnderAVersion7Id()
    {
        var result = Note.Create("  First note ");

        Assert.True(result.IsSuccess);
        Assert.Equal("First note", result.Value.Name);
        Assert.Equal(7, result.Value.Id.Value.Version);
    }

    [Fact]
    public void Create_DecomposedLettersAndRunsOfWhiteSpace_KeepsTheNameInOneForm()
    {
        var result = Note.Create("Cafe\u0301\t  de\u00a0Flore\n");

        Assert.True(result.IsSuccess);
        Assert.Equal("Caf\u00e9 de Flore", result.Value.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankName_FailsWithNameRequiredKeyedByName(string name)
    {
        var result = Note.Create(name);

        Assert.True(result.IsFailure);
        Assert.Equal("note.name-required", result.Error!.Code);
        Assert.Equal(nameof(Note.Name), Assert.Single(result.Error.Fields.Keys));
    }

    [Fact]
    public void Create_NameOfTheLimitWithSpacesAround_KeepsTheTrimmedName()
    {
        var name = new string('a', Note.NameMaxLength);

        var result = Note.Create($" {name} ");

        Assert.True(result.IsSuccess);
        Assert.Equal(name, result.Value.Name);
    }

    [Fact]
    public void Create_NameLongerThanTheLimit_FailsWithNameTooLongKeyedByName()
    {
        var result = Note.Create(new string('a', Note.NameMaxLength + 1));

        Assert.True(result.IsFailure);
        Assert.Equal("note.name-too-long", result.Error!.Code);
        Assert.Equal(nameof(Note.Name), Assert.Single(result.Error.Fields.Keys));
    }
}
