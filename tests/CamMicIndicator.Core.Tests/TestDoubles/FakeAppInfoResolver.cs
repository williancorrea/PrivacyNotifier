using CamMicIndicator.Core.Apps;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>
/// App info resolver that names each app after the file name of its app id, unless a name was configured; it records
/// every call.
/// </summary>
internal sealed class FakeAppInfoResolver : IAppInfoResolver
{
    private readonly Dictionary<string, string> _names = [];
    private readonly List<(string AppId, string? PackageFamilyName)> _calls = [];

    public IReadOnlyList<(string AppId, string? PackageFamilyName)> Calls => _calls;

    public void SetName(string appId, string displayName) => _names[appId] = displayName;

    public AppInfo Resolve(string appId, string? packageFamilyName)
    {
        _calls.Add((appId, packageFamilyName));
        return new AppInfo(_names.TryGetValue(appId, out var name) ? name : Path.GetFileName(appId), IsBrowser: false);
    }
}
