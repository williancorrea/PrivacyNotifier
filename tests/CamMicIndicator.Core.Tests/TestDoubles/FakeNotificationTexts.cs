using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Notifications;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Deterministic toast texts; <see cref="Failure"/> makes <c>Started</c> throw.</summary>
internal sealed class FakeNotificationTexts : INotificationTexts
{
    public Exception? Failure { get; set; }

    public string PrivacySettingsButton => "privacy";

    public string Started(UsageState devices, string appName)
    {
        if (Failure is not null)
        {
            throw Failure;
        }

        return $"started:{devices}:{appName}";
    }

    public string Stopped(UsageState devices, string appName) => $"stopped:{devices}:{appName}";
}
