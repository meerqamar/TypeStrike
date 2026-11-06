namespace TypeStrike.Input
{
    /// <summary>
    /// Command encapsulating target lock cancellation directed to an ITypingTarget.
    /// </summary>
    public class CancelLockCommand : IGameCommand
    {
        private readonly ITypingTarget _target;

        public CancelLockCommand(ITypingTarget target)
        {
            _target = target;
        }

        public void Execute()
        {
            _target?.HandleCancel();
        }
    }
}
