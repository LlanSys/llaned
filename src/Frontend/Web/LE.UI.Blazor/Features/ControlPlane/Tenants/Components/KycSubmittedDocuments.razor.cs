using LE.SharedKernel.Features.ControlPlane.Kyc.Dtos;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Tenants.Components;

/// <summary>Uploaded documents with their status and feedback, one page at a time. The pager shows only when there is more than one page.</summary>
public partial class KycSubmittedDocuments
{
    private int _page = 1;

    [Parameter]
    [EditorRequired]
    public IReadOnlyList<KycSubmittedDocumentResponse> Documents { get; set; } = [];

    /// <summary>Shows each document's type, for lists that mix types.</summary>
    [Parameter]
    public bool ShowType
    {
        get; set;
    }

    private IEnumerable<KycSubmittedDocumentResponse> PageItems => Documents.Skip((_page - 1) * Presentation.PageSize).Take(Presentation.PageSize);

    protected override void OnParametersSet()
    {
        _page = Math.Clamp(_page, 1, Math.Max(1, (int)Math.Ceiling(Documents.Count / (double)Presentation.PageSize)));
    }
}
