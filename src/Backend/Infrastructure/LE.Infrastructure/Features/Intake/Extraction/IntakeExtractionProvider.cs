namespace LE.Infrastructure.Features.Intake.Extraction;

internal enum IntakeExtractionProvider
{
    Auto = 1,
    Fake = 2,
    PdfText = 3,
    IronOcr = 4,
    AzureDocumentIntelligence = 5,
    AwsTextract = 6
}
