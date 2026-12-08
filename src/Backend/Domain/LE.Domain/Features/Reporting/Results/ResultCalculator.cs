namespace LE.Domain.Features.Reporting.Results;

/// <summary>
/// Combines a student's final marks into a course result: the average CAT percentage and the main exam percentage, by
/// weight, with only the total rounded. A missing mark is never zero, and contradictory marks give no result.
/// </summary>
public static class ResultCalculator
{
    public static CourseResult Calculate(IReadOnlyCollection<ResultExam> exams, IReadOnlyCollection<ResultMark> marks, int catPercent, GradingScale scale)
    {
        ArgumentNullException.ThrowIfNull(exams);
        ArgumentNullException.ThrowIfNull(marks);
        ArgumentNullException.ThrowIfNull(scale);

        var cats = exams.Where(exam => exam.Kind == ResultExamKind.Cat).ToList();
        var mains = exams.Where(exam => exam.Kind == ResultExamKind.MainExam).ToList();
        var supplementaries = exams.Where(exam => exam.Kind == ResultExamKind.Supplementary).ToList();

        // An exam that carries no weight cannot hold up the result.
        var needsCats = catPercent > 0;
        var needsMain = catPercent < 100;

        var counted = (needsCats ? cats : []).Concat(needsMain ? mains : []).Concat(supplementaries).ToList();

        if (needsMain && mains.Count > 1)
        {
            return Unclear("More than one main exam");
        }

        if (counted.FirstOrDefault(exam => marks.Count(mark => mark.ExamId == exam.ExamId) > 1) is { } repeated)
        {
            return Unclear($"More than one mark for {repeated.Title}");
        }

        var sat = supplementaries.Select(exam => Percent(exam, marks)).OfType<decimal>().ToList();

        if (sat.Count > 1)
        {
            return Unclear("More than one supplementary mark");
        }

        decimal? supplementary = sat.Count == 1 ? sat[0] : null;
        var catMarks = cats.Select(exam => Percent(exam, marks)).ToList();
        decimal? cat = needsCats && catMarks.Count > 0 && catMarks.All(mark => mark is not null) ? Weighted(catMarks.Average()!.Value, catPercent) : null;
        decimal? exam = needsMain && mains.Count == 1 && Percent(mains[0], marks) is { } mainPercent ? Weighted(mainPercent, 100 - catPercent) : null;

        if (MissingNote(cats, mains, marks, needsCats && cat is null, needsMain && exam is null) is { } missing)
        {
            return new CourseResult(Shown(cat), Shown(exam), Shown(supplementary), null, null, ResultStatus.Missing, missing);
        }

        var total = Whole((cat ?? 0m) + (exam ?? 0m));
        string? note = null;

        if (total < scale.PassMark && supplementary is { } second)
        {
            total = Math.Min(Whole(second), scale.PassMark);
            note = "Supplementary";
        }

        return new CourseResult(Shown(cat), Shown(exam), Shown(supplementary), total, scale.GradeFor(total),
            total >= scale.PassMark ? ResultStatus.Pass : ResultStatus.Fail, note);
    }

    private static string? MissingNote(List<ResultExam> cats, List<ResultExam> mains, IReadOnlyCollection<ResultMark> marks, bool noCat, bool noMain)
    {
        var titles = new List<string>();

        if (noCat)
        {
            titles.AddRange(cats.Count == 0 ? ["CAT"] : cats.Where(exam => Percent(exam, marks) is null).Select(exam => exam.Title));
        }

        if (noMain)
        {
            titles.Add(mains.Count == 0 ? "Main exam" : mains[0].Title);
        }

        return titles.Count == 0 ? null : "Missing: " + string.Join(", ", titles);
    }

    private static CourseResult Unclear(string note)
    {
        return new CourseResult(null, null, null, null, null, ResultStatus.Unclear, note);
    }

    private static decimal? Percent(ResultExam exam, IReadOnlyCollection<ResultMark> marks)
    {
        return marks.FirstOrDefault(mark => mark.ExamId == exam.ExamId) is { MaxMarks: > 0m } found ? found.Marks / found.MaxMarks * 100m : null;
    }

    private static decimal Weighted(decimal percent, int weight)
    {
        return percent * weight / 100m;
    }

    /// <summary>Thirds and sevenths leave a tail that could drop an exact half below itself, so it is trimmed before rounding.</summary>
    private static int Whole(decimal value)
    {
        return (int)Math.Round(Math.Round(value, 6, MidpointRounding.AwayFromZero), 0, MidpointRounding.AwayFromZero);
    }

    private static decimal? Shown(decimal? value)
    {
        return value is { } mark ? Math.Round(mark, 1, MidpointRounding.AwayFromZero) : null;
    }
}
