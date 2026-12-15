using CamMicIndicator.Core.Platform;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Writer over an <see cref="InMemoryRegistryReader"/> store that records every call; can be made to fail.</summary>
internal sealed class InMemoryRegistryWriter(InMemoryRegistryReader store) : IRegistryWriter
{
    public List<(string KeyPath, string ValueName, string Value)> SetCalls { get; } = [];

    public List<(string KeyPath, string ValueName)> DeleteCalls { get; } = [];

    /// <summary>When true, every call fails (returns false) and the store is left untouched.</summary>
    public bool Fails { get; set; }

    public bool SetString(string keyPath, string valueName, string value)
    {
        SetCalls.Add((keyPath, valueName, value));
        if (Fails)
        {
            return false;
        }

        store.SetValue(keyPath, valueName, value);
        return true;
    }

    public bool DeleteValue(string keyPath, string valueName)
    {
        DeleteCalls.Add((keyPath, valueName));
        if (Fails)
        {
            return false;
        }

        store.RemoveValue(keyPath, valueName);
        return true;
    }
}
