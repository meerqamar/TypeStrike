namespace TypeStrike.Input
{
    /// <summary>
    /// Invoker class for the Command pattern. Dispatches and executes input commands safely.
    /// </summary>
    public class InputHandler
    {
        /// <summary>
        /// Executes the given game command safely. Does nothing if command is null.
        /// </summary>
        public void ExecuteCommand(IGameCommand command)
        {
            command?.Execute();
        }
    }
}
