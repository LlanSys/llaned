namespace LE.SharedKernel.Features.AcademicRegistry.Rosters;

/// <summary>The roster CSV contract shared by the API, the template download and the UI.</summary>
public static class RosterCsvFormat
{
    public const string Header = "RegistrationNumber,FullName,Email,ProgrammeCode";
    public const int MaxRows = 5000;
    public const long MaxBytes = 2 * 1024 * 1024;
    public const string ContentType = "text/csv";
    public const string TemplateFileName = "roster-template.csv";

    public static IReadOnlyList<string> Columns { get; } = ["RegistrationNumber", "FullName", "Email", "ProgrammeCode"];

    public static string Template => Header + "\r\n" + "CSC/2026/001,Jane Wanjiru,jane.wanjiru@example.edu,BSC-CS\r\n";
}
