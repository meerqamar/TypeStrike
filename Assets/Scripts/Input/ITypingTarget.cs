namespace TypeStrike.Input
{
    /// <summary>
    /// Target interface receiving processed typing actions from input commands.
    /// Decouples commands from concrete MonoBehaviour implementations (such as TypingInput)
    /// to enable isolated unit testing with fake targets.
    /// </summary>
    public interface ITypingTarget
    {
        void HandleLetter(char c);
        void HandleCancel();
    }
}

