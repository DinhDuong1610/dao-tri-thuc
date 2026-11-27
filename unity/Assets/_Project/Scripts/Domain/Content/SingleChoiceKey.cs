namespace DaoTriThuc.Domain.Content
{
    public sealed record SingleChoiceKey(string CorrectOptionId) : AnswerKey
    {
        public override QuestionKind Kind => QuestionKind.SingleChoice;
    }
}
