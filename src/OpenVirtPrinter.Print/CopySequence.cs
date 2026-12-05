namespace OpenVirtPrinter.Print;

/// <summary>
/// The order the sides of several copies go to the printer in.
/// <para>
/// Copies are not left to the driver. What a driver does with "copies" varies:
/// some repeat each sheet before the next (uncollated), some repeat the whole
/// job - and printing double-sided, some carry straight on, so with an odd
/// number of sides the first page of copy two lands on the back of the last
/// page of copy one. Sending every copy as part of the job, in order, with an
/// empty back where one is needed, gives the same result on every printer.
/// </para>
/// </summary>
public static class CopySequence
{
    /// <summary>
    /// The sides to print, in order: a zero-based sheet index, or null for an
    /// empty side. Printing <paramref name="doubleSided"/>, a copy with an odd
    /// number of sides gets an empty back, so every copy starts on a new piece
    /// of paper. Nothing is added after the last copy.
    /// </summary>
    public static IReadOnlyList<int?> Build(int sheets, int copies, bool doubleSided)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sheets, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(copies, 1);

        bool padEach = doubleSided && sheets % 2 == 1;
        var order = new List<int?>(copies * (sheets + 1));
        for (int copy = 0; copy < copies; copy++)
        {
            if (copy > 0 && padEach) order.Add(null);
            for (int sheet = 0; sheet < sheets; sheet++) order.Add(sheet);
        }
        return order;
    }
}
