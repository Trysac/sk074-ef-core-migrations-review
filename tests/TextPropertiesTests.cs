using FsCheck;
using FsCheck.Xunit;

namespace Trysac.EfCoreMigrationsReview.Tests;

/// <summary>Property tests of the scanner.</summary>
public class ScannerPropertiesTests
{
    [Property]
    public bool ScanningIsDeterministic(NonNull<string> input)
    {
        return Scanner.ScanSource("f.cs", input.Get).SequenceEqual(Scanner.ScanSource("f.cs", input.Get));
    }
}
