using Dewiride.Erp.BuildingBlocks.Email.Domain;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Email.Domain;

public sealed class EmailSubjectsTests
{
    [Theory]
    [InlineData("Invoice INV/26-27/0001", "Invoice INV/26-27/0001")]
    [InlineData("  Invoice 7  ", "Invoice 7")]
    [InlineData("Invoice 7\r\nBcc: ravi@example.com", "Invoice 7 Bcc: ravi@example.com")]
    [InlineData("Invoice\t7\u2028for\u00a0Asha", "Invoice 7 for Asha")]
    [InlineData("Invoice\0 7\u0085", "Invoice 7")]
    public void Normalise_AnyWhiteSpaceOrControlCharacters_AnswersOneLine(string subject, string expected)
    {
        Assert.Equal(expected, EmailSubjects.Normalise(subject));
    }

    [Fact]
    public void Normalise_LongestSubject_IsKeptWhole()
    {
        var subject = new string('a', EmailMessage.SubjectMaxLength);

        Assert.Equal(subject, EmailSubjects.Normalise(subject));
    }

    [Fact]
    public void Normalise_LongerSubject_IsCutWithAnEllipsis()
    {
        var subject = EmailSubjects.Normalise(new string('a', EmailMessage.SubjectMaxLength + 1));

        Assert.Equal(new string('a', EmailMessage.SubjectMaxLength - 1) + "…", subject);
    }

    [Fact]
    public void Normalise_CutInsideASurrogatePair_LeavesThePairOut()
    {
        var subject = EmailSubjects.Normalise(new string('a', EmailMessage.SubjectMaxLength - 2) + "😀😀");

        Assert.Equal(new string('a', EmailMessage.SubjectMaxLength - 2) + "…", subject);
    }

    [Fact]
    public void Normalise_CutAfterASpace_LeavesTheSpaceOut()
    {
        var subject = EmailSubjects.Normalise(new string('a', EmailMessage.SubjectMaxLength - 2) + " bcd");

        Assert.Equal(new string('a', EmailMessage.SubjectMaxLength - 2) + "…", subject);
    }
}
