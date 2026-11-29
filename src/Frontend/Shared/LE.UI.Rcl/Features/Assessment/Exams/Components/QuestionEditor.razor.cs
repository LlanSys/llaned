using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Validation.Features.Assessment.Validators;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Assessment.Exams.Components;

/// <summary>Edits one question; structured parts are edited as rows with a nesting level and rebuilt as a tree.</summary>
public partial class QuestionEditor
{
    private readonly QuestionRequestValidator _validator = new();
    private readonly List<PartRow> _parts = [];

    private decimal PartsTotal => _parts.Where(row => row.Level == 0).Sum(row => row.MaxMarks);
    private string? _options;

    [Parameter]
    [EditorRequired]
    public QuestionRequest Model { get; set; } = default!;

    [Parameter]
    public EventCallback<QuestionRequest> Saved { get; set; }

    [Parameter]
    public EventCallback Cancelled { get; set; }

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    public static QuestionRequest ToRequest(QuestionResponse question)
    {
        ArgumentNullException.ThrowIfNull(question);
        return new QuestionRequest
        {
            Number = question.Number,
            Order = question.Order,
            Type = question.Type,
            Stem = question.Stem,
            MaxMarks = question.MaxMarks,
            Options = question.Options.Select(option => option.Text).ToList(),
            Parts = question.Parts.Select(ToRequest).ToList()
        };
    }

    protected override void OnParametersSet()
    {
        _options = string.Join('\n', Model.Options);
        _parts.Clear();
        Flatten(Model.Parts, 0);
    }

    private static PartRequest ToRequest(PartResponse part)
    {
        return new PartRequest
        {
            Label = part.Label,
            Stem = part.Stem,
            MaxMarks = part.MaxMarks,
            Type = part.Type,
            Options = part.Options.Select(option => option.Text).ToList(),
            Children = part.Children.Select(ToRequest).ToList()
        };
    }

    private static bool IsChoice(string type)
    {
        return type is "Mcq" or "MultiSelect";
    }

    private void Flatten(IEnumerable<PartRequest> parts, int level)
    {
        foreach (var part in parts)
        {
            _parts.Add(new PartRow { Level = level, Label = part.Label, Stem = part.Stem, MaxMarks = part.MaxMarks, Type = part.Type, Options = string.Join('\n', part.Options) });
            Flatten(part.Children, level + 1);
        }
    }

    private void AddPart()
    {
        var label = ((char)('a' + _parts.Count(row => row.Level == 0))).ToString();
        _parts.Add(new PartRow { Label = label });
    }

    private async Task SaveAsync()
    {
        Model.Options = IsChoice(Model.Type) ? Lines(_options) : [];
        Model.Parts = Model.Type == "Structured" ? BuildTree() : [];
        var validation = await _validator.ValidateAsync(Model);

        if (!validation.IsValid)
        {
            Snackbar.Add(validation.Errors[0].ErrorMessage, Severity.Warning);
            return;
        }

        await Saved.InvokeAsync(Model);
    }

    private List<PartRequest> BuildTree()
    {
        var roots = new List<PartRequest>();
        var stack = new List<PartRequest>();

        foreach (var row in _parts)
        {
            var part = new PartRequest { Label = row.Label, Stem = row.Stem, MaxMarks = row.MaxMarks, Type = row.Type, Options = IsChoice(row.Type) ? Lines(row.Options) : [] };
            var level = Math.Clamp(row.Level, 0, Math.Min(2, stack.Count));

            if (level == 0)
            {
                roots.Add(part);
            }
            else
            {
                stack[level - 1].Children.Add(part);
            }

            stack.RemoveRange(level, stack.Count - level);
            stack.Add(part);
        }

        return roots;
    }

    private static List<string> Lines(string? text)
    {
        return (text ?? string.Empty).Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).ToList();
    }

    private sealed class PartRow
    {
        public int Level { get; set; }
        public string Label { get; set; } = string.Empty;
        public string Stem { get; set; } = string.Empty;
        public decimal MaxMarks { get; set; } = 1;
        public string Type { get; set; } = "ShortText";
        public string? Options { get; set; }
    }
}
