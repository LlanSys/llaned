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

    /// <summary>Why a copy ended when its device reported a wipe after too many wrong PINs.</summary>
    public const string WipedAfterWrongPins = "Wiped on the device after 5 wrong PINs.";

    /// <summary>
    /// The refusal (409) when the lecturer's own copy of the batch is still active on another device. The Take Offline
    /// dialog answers it with "End that copy and take the batch here".
    /// </summary>
    public const string HeldElsewhere =
        "This batch is already offline on another device. Sync and return it there, or end that copy and take the batch here.";

    /// <summary>Why a copy ended when its lecturer took the same batch offline on another device instead.</summary>
    public const string ReplacedByNewCopy = "Ended when you took this batch offline on another device. Changes not synced from this device are lost.";

    public const int MaxChangesPerSync = 500;
    public const int KeyMaxLength = 64;
    public const int DeviceLabelMaxLength = 120;
}
