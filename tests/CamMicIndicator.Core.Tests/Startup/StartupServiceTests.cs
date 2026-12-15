using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Startup;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Startup;

public sealed class StartupServiceTests
{
    private const string ValueName = "CamMicIndicatorTest";
    private const string ExePath = @"C:\Program Files\CamMic\CamMicIndicator.exe";
    private const string ExpectedCommand = "\"C:\\Program Files\\CamMic\\CamMicIndicator.exe\" --autostart";

    private readonly InMemoryRegistryReader _store = new();
    private readonly InMemoryRegistryWriter _writer;
    private readonly RecordingDebugLog _log = new();

    public StartupServiceTests()
    {
        _writer = new InMemoryRegistryWriter(_store);
    }

    private StartupService Create(string? executablePath = ExePath) =>
        new(_store, _writer, _log, ValueName, executablePath);

    private object? RunValue => _store.GetValue(StartupService.RunKeyPath, ValueName);

    private void SetRun(object value) => _store.SetValue(StartupService.RunKeyPath, ValueName, value);

    private void SetApproved(object value) => _store.SetValue(StartupService.ApprovedKeyPath, ValueName, value);

    private void AssertOnlyRunKeyTouched()
    {
        Assert.All(_writer.SetCalls, call => Assert.Equal(StartupService.RunKeyPath, call.KeyPath));
        Assert.All(_writer.DeleteCalls, call => Assert.Equal(StartupService.RunKeyPath, call.KeyPath));
    }

    // Constructor

    [Fact]
    public void Given_NullReader_When_Create_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new StartupService(null!, _writer, _log, ValueName, ExePath));
    }

    [Fact]
    public void Given_NullWriter_When_Create_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new StartupService(_store, null!, _log, ValueName, ExePath));
    }

    [Fact]
    public void Given_NullLog_When_Create_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new StartupService(_store, _writer, null!, ValueName, ExePath));
    }

    [Fact]
    public void Given_NullValueName_When_Create_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new StartupService(_store, _writer, _log, null!, ExePath));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankValueName_When_Create_Then_ThrowsArgument(string valueName)
    {
        Assert.Throws<ArgumentException>(() => new StartupService(_store, _writer, _log, valueName, ExePath));
    }

    // Command and BuildCommand

    [Fact]
    public void Given_ValidExecutablePath_When_Create_Then_CommandIsQuotedWithAutostartSwitch()
    {
        Assert.Equal(ExpectedCommand, Create().Command);
    }

    [Fact]
    public void Given_PathWithSpacesAndAccents_When_Create_Then_PathIsQuoted()
    {
        var service = Create(@"C:\Temp\Pasta de Teste ção\CamMicIndicator.exe");

        Assert.Equal("\"C:\\Temp\\Pasta de Teste ção\\CamMicIndicator.exe\" --autostart", service.Command);
    }

    [Fact]
    public void Given_UpperCaseExtension_When_BuildCommand_Then_ReturnsCommand()
    {
        Assert.Equal("\"C:\\App\\Tool.EXE\" --autostart", StartupService.BuildCommand(@"C:\App\Tool.EXE"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(@"CamMicIndicator.exe")]
    [InlineData(@"relative\CamMicIndicator.exe")]
    [InlineData(@"C:\App\CamMicIndicator.dll")]
    [InlineData(@"C:\App\CamMicIndicator")]
    [InlineData(@"C:\Program Files\dotnet\dotnet.exe")]
    [InlineData(@"C:\Program Files\dotnet\DOTNET.EXE")]
    public void Given_UnusablePath_When_BuildCommand_Then_ReturnsNull(string? path)
    {
        Assert.Null(StartupService.BuildCommand(path));
    }

    // IsRegistered

    [Fact]
    public void Given_NoRunValue_When_IsRegistered_Then_ReturnsFalse()
    {
        Assert.False(Create().IsRegistered());
    }

    [Fact]
    public void Given_StringRunValue_When_IsRegistered_Then_ReturnsTrue()
    {
        SetRun(@"""D:\Other\App.exe"" --autostart");

        Assert.True(Create().IsRegistered());
    }

    [Fact]
    public void Given_NonStringRunValue_When_IsRegistered_Then_ReturnsFalse()
    {
        SetRun(new byte[] { 1, 2 });

        Assert.False(Create().IsRegistered());
    }

    // IsDisabledByWindows

    [Fact]
    public void Given_NoApprovedValue_When_IsDisabledByWindows_Then_ReturnsFalse()
    {
        Assert.False(Create().IsDisabledByWindows());
        Assert.Empty(_log.Messages);
    }

    [Fact]
    public void Given_DisabledMarker_When_IsDisabledByWindows_Then_ReturnsTrue()
    {
        SetApproved(new byte[] { StartupService.ApprovedDisabledMarker, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 });

        Assert.True(Create().IsDisabledByWindows());
    }

    [Fact]
    public void Given_EnabledMarker_When_IsDisabledByWindows_Then_ReturnsFalse()
    {
        SetApproved(new byte[] { StartupService.ApprovedEnabledMarker, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 });

        Assert.False(Create().IsDisabledByWindows());
        Assert.Empty(_log.Messages);
    }

    [Fact]
    public void Given_UnknownMarker_When_IsDisabledByWindows_Then_LogsAndReturnsFalse()
    {
        SetApproved(new byte[] { 0x06, 0, 0 });

        Assert.False(Create().IsDisabledByWindows());
        Assert.Contains(_log.Messages, m => m.Contains("Unexpected StartupApproved value (3 bytes, first 06)", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_EmptyBinaryValue_When_IsDisabledByWindows_Then_LogsAndReturnsFalse()
    {
        SetApproved(Array.Empty<byte>());

        Assert.False(Create().IsDisabledByWindows());
        Assert.Contains(_log.Messages, m => m.Contains("0 bytes, first none", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_NonBinaryValue_When_IsDisabledByWindows_Then_LogsAndReturnsFalse()
    {
        SetApproved("text");

        Assert.False(Create().IsDisabledByWindows());
        Assert.Contains(_log.Messages, m => m.Contains("Unexpected StartupApproved value type String", StringComparison.Ordinal));
    }

    // GetEffectiveState

    [Fact]
    public void Given_NoRunValue_When_GetEffectiveState_Then_ReturnsDisabled()
    {
        SetApproved(new byte[] { StartupService.ApprovedDisabledMarker });

        Assert.Equal(StartupState.Disabled, Create().GetEffectiveState());
    }

    [Fact]
    public void Given_RunValueAndNoDisable_When_GetEffectiveState_Then_ReturnsEnabled()
    {
        SetRun(ExpectedCommand);

        Assert.Equal(StartupState.Enabled, Create().GetEffectiveState());
    }

    [Fact]
    public void Given_RunValueDisabledByWindows_When_GetEffectiveState_Then_ReturnsDisabledByWindows()
    {
        SetRun(ExpectedCommand);
        SetApproved(new byte[] { StartupService.ApprovedDisabledMarker });

        Assert.Equal(StartupState.DisabledByWindows, Create().GetEffectiveState());
    }

    // Enable and Disable

    [Fact]
    public void Given_ValidExecutable_When_Enable_Then_WritesCommandToRunKey()
    {
        var result = Create().Enable();

        Assert.True(result);
        Assert.Equal(ExpectedCommand, RunValue);
        Assert.Single(_writer.SetCalls);
        AssertOnlyRunKeyTouched();
    }

    [Fact]
    public void Given_WriterFails_When_Enable_Then_ReturnsFalse()
    {
        _writer.Fails = true;

        Assert.False(Create().Enable());
        Assert.Null(RunValue);
    }

    [Fact]
    public void Given_NoCommand_When_Enable_Then_LogsAndDoesNotWrite()
    {
        var result = Create(@"C:\Program Files\dotnet\dotnet.exe").Enable();

        Assert.False(result);
        Assert.Empty(_writer.SetCalls);
        Assert.Contains(_log.Messages, m => m.Contains("not the app executable", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_RunValue_When_Disable_Then_DeletesIt()
    {
        SetRun(ExpectedCommand);

        var result = Create().Disable();

        Assert.True(result);
        Assert.Null(RunValue);
        AssertOnlyRunKeyTouched();
    }

    [Fact]
    public void Given_WriterFails_When_Disable_Then_ReturnsFalse()
    {
        SetRun(ExpectedCommand);
        _writer.Fails = true;

        Assert.False(Create().Disable());
        Assert.Equal(ExpectedCommand, RunValue);
    }

    [Fact]
    public void Given_NoCommand_When_Disable_Then_StillDeletesRunValue()
    {
        SetRun(ExpectedCommand);

        var result = Create(null).Disable();

        Assert.True(result);
        Assert.Null(RunValue);
    }

    // Reconcile

    [Fact]
    public void Given_FirstRunWithPreferenceOn_When_Reconcile_Then_WritesRunValue()
    {
        Create().Reconcile(preferenceEnabled: true);

        Assert.Equal(ExpectedCommand, RunValue);
        Assert.Single(_writer.SetCalls);
        Assert.Contains(_log.Messages, m => m.Contains("no Run value", StringComparison.Ordinal));
        AssertOnlyRunKeyTouched();
    }

    [Fact]
    public void Given_ExecutableMoved_When_Reconcile_Then_RewritesRunValue()
    {
        SetRun("\"C:\\Old\\CamMicIndicator.exe\" --autostart");

        Create().Reconcile(preferenceEnabled: true);

        Assert.Equal(ExpectedCommand, RunValue);
        Assert.Single(_writer.SetCalls);
        Assert.Contains(_log.Messages, m => m.Contains("differs", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_SameValueWithDifferentCase_When_Reconcile_Then_DoesNotWrite()
    {
        SetRun(ExpectedCommand.ToUpperInvariant());

        Create().Reconcile(preferenceEnabled: true);

        Assert.Empty(_writer.SetCalls);
        Assert.Empty(_writer.DeleteCalls);
        Assert.Equal(ExpectedCommand.ToUpperInvariant(), RunValue);
    }

    [Fact]
    public void Given_SameValueDisabledByWindows_When_Reconcile_Then_LogsAndDoesNotWrite()
    {
        SetRun(ExpectedCommand);
        SetApproved(new byte[] { StartupService.ApprovedDisabledMarker });

        Create().Reconcile(preferenceEnabled: true);

        Assert.Empty(_writer.SetCalls);
        Assert.Empty(_writer.DeleteCalls);
        Assert.Contains(_log.Messages, m => m.Contains("disabled in the Windows startup settings", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_ExecutableMovedAndDisabledByWindows_When_Reconcile_Then_RewritesRunButNeverWritesApproved()
    {
        SetRun("\"C:\\Old\\CamMicIndicator.exe\" --autostart");
        var approved = new byte[] { StartupService.ApprovedDisabledMarker, 1, 2 };
        SetApproved(approved);

        Create().Reconcile(preferenceEnabled: true);

        Assert.Equal(ExpectedCommand, RunValue);
        Assert.Same(approved, _store.GetValue(StartupService.ApprovedKeyPath, ValueName));
        Assert.DoesNotContain(_writer.SetCalls, call => call.KeyPath == StartupService.ApprovedKeyPath);
        Assert.DoesNotContain(_writer.DeleteCalls, call => call.KeyPath == StartupService.ApprovedKeyPath);
        Assert.Contains(_log.Messages, m => m.Contains("disabled in the Windows startup settings", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_PreferenceOnAndNoCommand_When_Reconcile_Then_LogsAndDoesNotWrite()
    {
        var service = Create(@"C:\Program Files\dotnet\dotnet.exe");

        service.Reconcile(preferenceEnabled: true);

        Assert.Empty(_writer.SetCalls);
        Assert.Empty(_writer.DeleteCalls);
        Assert.Contains(_log.Messages, m => m.Contains("reconcile skipped", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_PreferenceOffWithRunValue_When_Reconcile_Then_DeletesRunValue()
    {
        SetRun(ExpectedCommand);

        Create().Reconcile(preferenceEnabled: false);

        Assert.Null(RunValue);
        Assert.Single(_writer.DeleteCalls);
        Assert.Empty(_writer.SetCalls);
        AssertOnlyRunKeyTouched();
    }

    [Fact]
    public void Given_PreferenceOffWithoutRunValue_When_Reconcile_Then_DoesNothing()
    {
        Create().Reconcile(preferenceEnabled: false);

        Assert.Empty(_writer.SetCalls);
        Assert.Empty(_writer.DeleteCalls);
    }

    [Fact]
    public void Given_PreferenceOffWithNoCommand_When_Reconcile_Then_StillDeletesRunValue()
    {
        SetRun(ExpectedCommand);

        Create(null).Reconcile(preferenceEnabled: false);

        Assert.Null(RunValue);
    }

    [Fact]
    public void Given_NonStringRunValueAndPreferenceOn_When_Reconcile_Then_RewritesIt()
    {
        SetRun(new byte[] { 1, 2, 3 });

        Create().Reconcile(preferenceEnabled: true);

        Assert.Equal(ExpectedCommand, RunValue);
        Assert.Contains(_log.Messages, m => m.Contains("differs", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_NonStringRunValueAndPreferenceOff_When_Reconcile_Then_DeletesIt()
    {
        SetRun(new byte[] { 1, 2, 3 });

        Create().Reconcile(preferenceEnabled: false);

        Assert.Null(RunValue);
    }

    [Fact]
    public void Given_NullDebugLog_When_UsedThroughInterface_Then_Works()
    {
        IStartupService service = new StartupService(_store, _writer, NullDebugLog.Instance, ValueName, ExePath);

        Assert.True(service.Enable());
        Assert.Equal(StartupState.Enabled, service.GetEffectiveState());
    }
}
