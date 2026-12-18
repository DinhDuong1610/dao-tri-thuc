using System;
using System.Text.RegularExpressions;
using DaoTriThuc.Domain.Content;

namespace DaoTriThuc.Domain.Learning.Grading
{
    /// <summary>Development mock only. Production clients consume the server verdict.</summary>
    public static class MockGrader
    {
        public static bool Grade(AnswerKey key, string? optionId = null, bool? value = null, string? text = null)
        {
            switch (key)
            {
                case SingleChoiceKey choice when value == null && text == null:
                    return optionId != null && optionId == choice.CorrectOptionId;
                case TrueFalseKey boolean when optionId == null && text == null:
                    return value == boolean.CorrectAnswer;
                case ShortAnswerKey shortKey when optionId == null && value == null && text != null:
                    string submitted = Normalize(text, shortKey);
                    foreach (string accepted in shortKey.Accepted)
                    {
                        if (submitted == Normalize(accepted, shortKey))
                        {
                            return true;
                        }
                    }

                    return false;
                default:
                    return false;
            }
        }

        private static string Normalize(string text, ShortAnswerKey key)
        {
            string result = text.Normalize();
            if (key.TrimEdges)
            {
                result = result.Trim();
            }

            if (key.CollapseSpaces)
            {
                result = Regex.Replace(result, @"\s+", " ");
            }

            return key.IgnoreCase ? result.ToUpperInvariant() : result;
        }
    }
}
