using OpenVirtPrinter.Core;
using OpenVirtPrinter.Core.Imposition;
using Xunit;

namespace OpenVirtPrinter.Core.Tests;

public class JobSeparationTests
{
    private static readonly PtSize A4 = PaperSizes.A4;

    /// <summary>Document <paramref name="document"/> with <paramref name="count"/> pages.</summary>
    private static IEnumerable<SourcePage> Job(int document, int count) =>
        Enumerable.Range(0, count).Select(i => new SourcePage(document, i, A4));

    private static ImpositionSettings FourUp => ImpositionSettings.NUp(2, 2) with { SheetSize = A4 };

    /// <summary>Which documents appear on each sheet, in order.</summary>
    private static List<int[]> DocumentsPerSheet(ImpositionResult result) =>
        result.Sheets.Select(sheet => sheet.Pages.Select(p => p.Source.DocumentIndex).Distinct().ToArray()).ToList();

    [Fact]
    public void SingleSided_EachJobStartsOnTheNextSheet()
    {
        // 3 + 2 pages, 4-up: without separation both share sheet one.
        var pages = Job(0, 3).Concat(Job(1, 2)).ToList();

        var result = new NUpImposer().Impose(JobSeparation.StartEachJobOnNewSheet(pages, 4, doubleSided: false), FourUp);

        Assert.Equal(new[] { new[] { 0 }, new[] { 1 } }, DocumentsPerSheet(result));
    }

    [Fact]
    public void DoubleSided_TheNextJobDoesNotLandOnTheBack()
    {
        // 3 pages fill the front of paper one; job two must start on paper two's front.
        var pages = Job(0, 3).Concat(Job(1, 2)).ToList();

        var result = new NUpImposer().Impose(JobSeparation.StartEachJobOnNewSheet(pages, 4, doubleSided: true), FourUp);

        Assert.Equal(3, result.SheetCount);
        Assert.Empty(result.Sheets[1].Pages);           // the back of paper one stays empty
        Assert.Equal(new[] { 1 }, DocumentsPerSheet(result)[2]);
    }

    [Fact]
    public void AJobEndingOnAFullSheet_GetsNoEmptySheet()
    {
        var pages = Job(0, 4).Concat(Job(1, 1)).ToList();

        var padded = JobSeparation.StartEachJobOnNewSheet(pages, 4, doubleSided: false);

        Assert.Equal(5, padded.Count);
    }

    [Fact]
    public void NothingIsAddedAfterTheLastJob()
    {
        var pages = Job(0, 1).Concat(Job(1, 1)).ToList();

        var padded = JobSeparation.StartEachJobOnNewSheet(pages, 4, doubleSided: true);

        Assert.Equal(9, padded.Count); // page, 7 empty cells, page
        Assert.NotNull(padded[^1]);
    }

    [Fact]
    public void BlanksStayWithTheirJob()
    {
        var pages = Job(0, 2).Append(new SourcePage(0, 2, A4) { IsBlank = true }).Concat(Job(1, 1)).ToList();

        var jobs = JobSeparation.ByJob(pages);

        Assert.Equal(2, jobs.Count);
        Assert.Equal(3, jobs[0].Count);
    }

    [Fact]
    public void Booklets_OnePerJob_NeverShareAPieceOfPaper()
    {
        // 5 pages make a booklet of 8 (two papers, four sides); 2 pages one of 4.
        var pages = Job(0, 5).Concat(Job(1, 2)).ToList();

        var result = JobSeparation.Concatenate(JobSeparation.ByJob(pages)
            .Select(job => new BookletImposer().Impose(job, A4)));

        Assert.Equal(6, result.SheetCount);
        Assert.All(result.Sheets.Take(4), sheet => Assert.All(sheet.Pages, p => Assert.Equal(0, p.Source.DocumentIndex)));
        Assert.All(result.Sheets.Skip(4), sheet => Assert.All(sheet.Pages, p => Assert.Equal(1, p.Source.DocumentIndex)));
    }
}
