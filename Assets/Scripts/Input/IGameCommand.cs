namespace TypeStrike.Input
{
    /// <summary>
    /// Command interface for the Command pattern. Decouples input detection from action execution.
    /// </summary>
    public interface IGameCommand
    {
        void Execute();
    }
}
