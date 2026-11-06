namespace TypeStrike.Input
{
    /// <summary>
    /// Command encapsulating a typed character directed to an ITypingTarget.
    /// </summary>
    public class TypeLetterCommand : IGameCommand
    {
        public char Letter { get; }
        private readonly ITypingTarget _target;

        public TypeLetterCommand(ITypingTarget target, char letter)
        {
            _target = target;
            Letter = letter;
        }

        public void Execute()
        {
            _target?.HandleLetter(Letter);
        }
    }
}
