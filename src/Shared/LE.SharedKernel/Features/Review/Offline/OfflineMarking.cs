using LE.SharedKernel.Features.Shared.OrgSettings;

namespace LE.SharedKernel.Features.Review.Offline;

/// <summary>Names shared by the offline marking API and the browser app that uses it.</summary>
public static class OfflineMarking
{
    /// <summary>The Authorization header scheme for device tokens: <c>Authorization: OfflineDevice &lt;token&gt;</c>.</summary>
    public const string DeviceScheme = "OfflineDevice";

    /// <summary>The organisation setting that turns offline marking on for the whole institution.</summary>
    public const string SettingKey = OrganizationSettingCatalog.OfflineMarking;

    public const string SettingOn = "on";
    public const string SettingOff = "off";

    /// <summary>Change kinds a device can send.</summary>
    public const string SaveAnswer = "SaveAnswer";
    public const string ApproveScript = "ApproveScript";

    /// <summary>What happened to each change.</summary>
    public const string Applied = "Applied";
    public const string AlreadyApplied = "AlreadyApplied";
    public const string Conflict = "Conflict";
    public const string Refused = "Refused";

    public const int MaxChangesPerSync = 500;
    public const int KeyMaxLength = 64;
    public const int DeviceLabelMaxLength = 120;
}
