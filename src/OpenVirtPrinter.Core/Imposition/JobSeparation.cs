namespace OpenVirtPrinter.Core.Imposition;

/// <summary>
/// Lets every job start on a sheet of its own.
/// <para>
/// Without it the pool is one long run of pages: the second document carries on
/// in the next free cell, sharing a sheet - or the back of one - with the end of
/// the first. That saves paper, and is wrong as soon as the printouts go to
/// different people or into different folders.
/// </para>
/// </summary>
public static class JobSeparation
{
    /// <summary>
    /// Splits a page sequence into its jobs, in order. Pages arrive grouped by
    /// document (<see cref="SourcePage.DocumentIndex"/>), blanks included - a
    /// blank belongs to the document it was inserted into.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<SourcePage>> ByJob(IReadOnlyList<SourcePage> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);

        var jobs = new List<IReadOnlyList<SourcePage>>();
        List<SourcePage>? current = null;
        int document = int.MinValue;
        foreach (var page in pages)
        {
            if (current is null || page.DocumentIndex != document)
            {
                current = new List<SourcePage>();
                jobs.Add(current);
                document = page.DocumentIndex;
            }
            current.Add(page);
        }
        return jobs;
    }

    /// <summary>
    /// Pads <paramref name="pages"/> with empty cells so that every job after
    /// the first starts on a new sheet - on a new piece of paper, that is: when
    /// printing <paramref name="doubleSided"/>, a job that ends on a front side
    /// leaves the back empty, so the next one does not land on it. Nothing is
    /// added after the last job.
    /// </summary>
    /// <param name="pages">The pages to print, grouped by document.</param>
    /// <param name="cellsPerSide">Pages on one side of a sheet (rows × columns).</param>
    /// <param name="doubleSided">Whether both sides of the paper are printed.</param>
    public static IReadOnlyList<SourcePage?> StartEachJobOnNewSheet(
        IReadOnlyList<SourcePage> pages, int cellsPerSide, bool doubleSided)
    {
        ArgumentNullException.ThrowIfNull(pages);
        if (cellsPerSide < 1) throw new ArgumentOutOfRangeException(nameof(cellsPerSide));

        int perPaper = cellsPerSide * (doubleSided ? 2 : 1);
        var result = new List<SourcePage?>(pages.Count + perPaper);
        var jobs = ByJob(pages);
        for (int j = 0; j < jobs.Count; j++)
        {
            if (j > 0)
            {
                int used = result.Count % perPaper;
                if (used != 0) result.AddRange(Enumerable.Repeat<SourcePage?>(null, perPaper - used));
            }
            result.AddRange(jobs[j]);
        }
        return result;
    }

    /// <summary>Puts the sheets of several results one after the other.</summary>
    public static ImpositionResult Concatenate(IEnumerable<ImpositionResult> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        return new ImpositionResult { Sheets = results.SelectMany(result => result.Sheets).ToList() };
    }
}
