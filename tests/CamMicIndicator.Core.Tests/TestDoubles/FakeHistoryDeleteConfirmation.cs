using CamMicIndicator.Core.History;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>History deletion confirmation with configurable answers; counts how often it was asked.</summary>
internal sealed class FakeHistoryDeleteConfirmation : IHistoryDeleteConfirmation
{
    public bool DeleteAllAnswer { get; set; } = true;

    public bool DeleteOnDisableAnswer { get; set; } = true;

    public int DeleteAllAsked { get; private set; }

    public int DeleteOnDisableAsked { get; private set; }

    public bool ConfirmDeleteAll()
    {
        DeleteAllAsked++;
        return DeleteAllAnswer;
    }

    public bool ConfirmDeleteOnDisable()
    {
        DeleteOnDisableAsked++;
        return DeleteOnDisableAnswer;
    }
}
