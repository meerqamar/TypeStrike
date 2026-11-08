using TypeStrike.UI;

namespace TypeStrike.Input
{
    /// <summary>
    /// Command triggered when F1 is pressed.
    /// Toggles the Boolean Protocol Help overlay screen via ScreenController.
    /// </summary>
    public class ShowHelpCommand : IGameCommand
    {
        public void Execute()
        {
            if (ScreenController.Instance != null)
            {
                ScreenController.Instance.ToggleHelpPanel();
            }
        }
    }
}
