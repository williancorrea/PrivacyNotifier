using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace CamMicIndicator.Core.Tests.Security;

/// <summary>
/// Static check of RNF03 (no network access): reads the metadata of our own assemblies without loading them and fails
/// when any type reference or assembly reference points to a networking API. Nothing here uses the network.
/// </summary>
public class NoNetworkAccessTests
{
    private const string AppTargetFramework = "net10.0-windows10.0.19041.0";
    private const string ToastPackageAssembly = "Microsoft.Toolkit.Uwp.Notifications";

    private static readonly string[] ForbiddenNamespacePrefixes =
    [
        "System.Net",
        "Windows.Networking",
        "Windows.Web",
    ];

    private static readonly string[] ForbiddenAssemblies =
    [
        "System.Net.Http",
        "System.Net.Sockets",
        "System.Net.Requests",
        "System.Net.WebClient",
        "System.Net.WebSockets",
        "System.Net.WebSockets.Client",
        "System.Net.Quic",
        "System.Net.Mail",
        "System.Net.NameResolution",
        "System.Net.NetworkInformation",
        "System.Net.Ping",
    ];

    [Fact]
    public void Given_CoreAssembly_When_MetadataScanned_Then_ReferencesNoNetworkingApi()
    {
        var path = typeof(AppConstants).Assembly.Location;

        var references = ReadReferences(path);

        AssertNoNetworking(references, path);
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void Given_AppAssembly_When_MetadataScanned_Then_ReferencesNoNetworkingApi()
    {
        var path = FindAppAssembly();
        if (path is null)
        {
            // The App was not built (e.g. the CI runner builds only the tests): there is nothing to scan.
            return;
        }

        var references = ReadReferences(path);

        // Guards against scanning the wrong file: the App is the only assembly that uses the toast package.
        Assert.Contains(ToastPackageAssembly, references.AssemblyNames);
        AssertNoNetworking(references, path);
    }

    private static void AssertNoNetworking(AssemblyReferences references, string path)
    {
        var offending = new List<string>();
        offending.AddRange(references.AssemblyNames
            .Where(name => ForbiddenAssemblies.Contains(name, StringComparer.OrdinalIgnoreCase))
            .Select(name => "assembly " + name));
        offending.AddRange(references.TypeNames
            .Where(IsNetworkingType)
            .Select(name => "type " + name));

        Assert.True(
            offending.Count == 0,
            $"'{Path.GetFileName(path)}' references networking APIs (RNF03):{Environment.NewLine}"
            + string.Join(Environment.NewLine, offending.Distinct().Order(StringComparer.Ordinal)));
    }

    private static bool IsNetworkingType(string fullName)
    {
        foreach (var prefix in ForbiddenNamespacePrefixes)
        {
            if (fullName.StartsWith(prefix + ".", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static AssemblyReferences ReadReferences(string path)
    {
        using var stream = File.OpenRead(path);
        using var peReader = new PEReader(stream);
        var reader = peReader.GetMetadataReader();

        var typeNames = new List<string>();
        foreach (var handle in reader.TypeReferences)
        {
            var typeReference = reader.GetTypeReference(handle);
            var ns = reader.GetString(typeReference.Namespace);
            var name = reader.GetString(typeReference.Name);
            typeNames.Add(ns.Length == 0 ? name : ns + "." + name);
        }

        var assemblyNames = new List<string>();
        foreach (var handle in reader.AssemblyReferences)
        {
            assemblyNames.Add(reader.GetString(reader.GetAssemblyReference(handle).Name));
        }

        return new AssemblyReferences(typeNames, assemblyNames);
    }

    private static string? FindAppAssembly()
    {
        var testBin = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        // The test output is <...>/bin/<Configuration>/<tfm>/: the configuration folder is the parent of the tfm folder.
        var configuration = testBin.Parent?.Name;

        var root = testBin;
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "CamMicIndicator.slnx")))
        {
            root = root.Parent;
        }

        if (root is null || configuration is null)
        {
            return null;
        }

        var path = Path.Combine(
            root.FullName, "src", "CamMicIndicator.App", "bin", configuration, AppTargetFramework, "CamMicIndicator.dll");
        return File.Exists(path) ? path : null;
    }

    private sealed record AssemblyReferences(IReadOnlyList<string> TypeNames, IReadOnlyList<string> AssemblyNames);
}
