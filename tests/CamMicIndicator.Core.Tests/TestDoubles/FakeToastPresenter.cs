using CamMicIndicator.Core.Notifications;

namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Toast presenter that records every call, in order, and can fail on <c>Show</c>.</summary>
internal sealed class FakeToastPresenter : IToastPresenter
{
    public List<string> Calls { get; } = [];

    public List<ToastMessage> Shown { get; } = [];

    public List<string> Removed { get; } = [];

    public int RemoveAllCalls { get; private set; }

    public Exception? ShowException { get; set; }

    public void Show(ToastMessage message)
    {
        Calls.Add("show:" + message.Tag);
        if (ShowException is not null)
        {
            throw ShowException;
        }

        Shown.Add(message);
    }

    public void Remove(string tag)
    {
        Calls.Add("remove:" + tag);
        Removed.Add(tag);
    }

    public void RemoveAll()
    {
        Calls.Add("removeall");
        RemoveAllCalls++;
    }
}
