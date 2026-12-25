namespace LE.Domain.Features.ControlPlane.Billing;

/// <summary>What a paid provider call, or a client's bill, is measured in.</summary>
public static class UsageUnits
{
    public const string Token = "token";
    public const string Page = "page";

    /// <summary>One student script, the first time LlanEd grades it successfully.</summary>
    public const string ScriptGraded = "script-graded";
}
