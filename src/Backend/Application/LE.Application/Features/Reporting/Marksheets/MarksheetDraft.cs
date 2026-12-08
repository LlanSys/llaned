using LE.Domain.Features.Reporting.Settings.Entities;

namespace LE.Application.Features.Reporting.Marksheets;

/// <summary>An offering's results as they stand now, with the exams that could count and the weight that applied.</summary>
internal sealed record MarksheetDraft(MarksheetContent Content, IReadOnlyList<MarksheetExam> Exams, WeightingRule? Weighting);
