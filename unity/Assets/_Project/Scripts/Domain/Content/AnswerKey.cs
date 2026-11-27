namespace DaoTriThuc.Domain.Content
{
    /// <summary>Server-side answer data. Never sent to the game client (GAME_RULES 2.1).</summary>
    public abstract record AnswerKey
    {
        public abstract QuestionKind Kind { get; }
    }
}
