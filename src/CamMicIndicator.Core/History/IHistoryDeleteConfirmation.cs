namespace CamMicIndicator.Core.History;

/// <summary>Asks the user before the history is deleted (implemented in the App with a dialog; ATV-31).</summary>
public interface IHistoryDeleteConfirmation
{
    /// <summary>"Apagar histórico" (delete history): true when the user confirms the deletion.</summary>
    bool ConfirmDeleteAll();

    /// <summary>The option was turned off and there is a history: true when the user also wants it deleted.</summary>
    bool ConfirmDeleteOnDisable();
}
