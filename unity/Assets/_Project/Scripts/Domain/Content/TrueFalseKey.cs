namespace DaoTriThuc.Domain.Content
{
    public sealed record TrueFalseKey(bool CorrectAnswer) : AnswerKey
    {
        public override QuestionKind Kind => QuestionKind.TrueFalse;
    }
}
