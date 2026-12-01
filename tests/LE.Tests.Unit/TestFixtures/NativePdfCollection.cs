namespace LE.Tests.Unit.TestFixtures;

/// <summary>
/// Test classes that render PDFs with PDFium or QuestPDF (native code). They run one at a time, never alongside each
/// other: concurrent native PDF work intermittently crashed the Linux test host. Production code serialises the same
/// work through NativePdfLock.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class NativePdfCollection
{
    public const string Name = "Native PDF";
}
