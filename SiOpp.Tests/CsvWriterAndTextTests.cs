using SiOpp.Core.Models;
using SiOpp.Core.Reporting;
using SiOpp.Core.Text;

namespace SiOpp.Tests;

/// <summary>Verifies the reusable CSV, text and choice-list helpers.</summary>
public class CsvWriterAndTextTests
{
    [Fact]
    public void Escape_QuotesValuesWithCommasAndQuotes()
    {
        Assert.Equal("\"Smith, John\"", CsvWriter.Escape("Smith, John"));
        Assert.Equal("\"He said \"\"hi\"\"\"", CsvWriter.Escape("He said \"hi\""));
    }

    [Theory]
    [InlineData("=SUM(A1:A2)", "'=SUM(A1:A2)")]
    [InlineData("+1", "'+1")]
    [InlineData("@cmd", "'@cmd")]
    public void Escape_GuardsAgainstFormulaInjection(string input, string expected)
    {
        Assert.Equal(expected, CsvWriter.Escape(input));
    }

    [Fact]
    public void Escape_LeavesPlainTextAlone()
    {
        Assert.Equal("Project Red", CsvWriter.Escape("Project Red"));
        Assert.Equal(string.Empty, CsvWriter.Escape(null));
    }

    [Fact]
    public void Build_WritesHeaderAndRows()
    {
        var csv = CsvWriter.Build(new[] { "A", "B" }, new[] { new[] { "1", "x,y" } });

        Assert.Equal("A,B\r\n1,\"x,y\"\r\n", csv);
    }

    [Fact]
    public void Normalize_CollapsesWhitespaceAndTrims()
    {
        Assert.Equal("Sally Jones", TextNormalizer.Normalize("  Sally    Jones \t"));
    }

    [Fact]
    public void Normalize_CombinesUnicodeForms()
    {
        Assert.Equal("José", TextNormalizer.Normalize("José"));
    }

    [Fact]
    public void DigitsOnly_StripsFormatting()
    {
        Assert.Equal("9035550101", TextNormalizer.DigitsOnly("(903) 555-0101"));
    }

    [Fact]
    public void Canonical_ReturnsListSpelling()
    {
        Assert.Equal("C#", ChoiceLists.Canonical(ChoiceLists.ProgrammingLanguages, " c# "));
        Assert.Null(ChoiceLists.Canonical(ChoiceLists.ProgrammingLanguages, "COBOL"));
    }
}
