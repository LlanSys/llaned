using LE.Infrastructure.Features.Documents;
using LE.Infrastructure.Features.Documents.IronTools;
using LE.Infrastructure.Features.Intake.Reading;
using LE.Tests.Unit.Features.Intake;
using LE.Tests.Unit.TestFixtures;

namespace LE.Tests.Unit.Features.Documents.IronTools;

/// <summary>The same checks with IronPDF and IronQR. They run only with IncludeIronTools=true and LLANED_IRON_LICENSE_KEY.</summary>
[Collection(NativePdfCollection.Name)]
public sealed class IronPdfBookletReadingTests : BookletReadingTests
{
    private protected override IScriptPageReader Pages { get; } = new IronPdfPageReader(IronFactAttribute.Key);

    private protected override IQrReader Qr { get; } = new IronQrReader(IronFactAttribute.Key);
}
