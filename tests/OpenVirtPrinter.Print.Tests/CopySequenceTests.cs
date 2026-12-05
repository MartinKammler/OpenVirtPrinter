using OpenVirtPrinter.Print;
using Xunit;

namespace OpenVirtPrinter.Print.Tests;

public class CopySequenceTests
{
    [Fact]
    public void OneCopy_IsTheSheetsOnce()
    {
        Assert.Equal(new int?[] { 0, 1, 2 }, CopySequence.Build(3, 1, doubleSided: true));
    }

    [Fact]
    public void Copies_AreCollated()
    {
        Assert.Equal(new int?[] { 0, 1, 0, 1 }, CopySequence.Build(2, 2, doubleSided: false));
    }

    [Fact]
    public void DoubleSided_OddCopies_GetAnEmptyBack_SoTheNextStartsOnNewPaper()
    {
        // Three sides: without the gap, copy two's first side would print on the
        // back of copy one's last.
        Assert.Equal(new int?[] { 0, 1, 2, null, 0, 1, 2, null, 0, 1, 2 },
                     CopySequence.Build(3, 3, doubleSided: true));
    }

    [Fact]
    public void DoubleSided_EvenSides_NeedNoGap()
    {
        Assert.Equal(new int?[] { 0, 1, 0, 1 }, CopySequence.Build(2, 2, doubleSided: true));
    }

    [Fact]
    public void SingleSided_NeverWastesPaper()
    {
        Assert.DoesNotContain(null, CopySequence.Build(3, 4, doubleSided: false));
    }

    [Fact]
    public void ASingleSideDoubleSided_StillStartsEachCopyOnItsOwnPaper()
    {
        Assert.Equal(new int?[] { 0, null, 0 }, CopySequence.Build(1, 2, doubleSided: true));
    }
}
