namespace LE.Application.Features.Assessment.Booklets.Contracts;

/// <summary>Renders answer booklets: one cover plus answer pages per student, with a signed QR on every page.</summary>
public interface IExamBookletRenderer
{
    byte[] Render(BookletDocument document);
}
