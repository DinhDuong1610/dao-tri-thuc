using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using DaoTriThuc.Domain.Content;
using DaoTriThuc.Domain.Learning.Grading;
using NUnit.Framework;

namespace DaoTriThuc.Tests.Learning
{
    public class GradingTests
    {
        internal static JsonElement ReadContent(string path)
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AGENTS.md")))
            {
                dir = dir.Parent;
            }

            return JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(Path.Combine(dir!.FullName, "content", path)));
        }

        internal static AnswerKey Key(JsonElement q)
        {
            return q.GetProperty("kind").GetString() switch
            {
                "singleChoice" => new SingleChoiceKey(q.GetProperty("correctOptionId").GetString()!),
                "trueFalse" => new TrueFalseKey(q.GetProperty("correctAnswer").GetBoolean()),
                "shortAnswer" => new ShortAnswerKey(q.GetProperty("acceptedAnswers").Deserialize<string[]>()!,
                    q.GetProperty("trimEdges").GetBoolean(), q.GetProperty("ignoreCase").GetBoolean(),
                    q.GetProperty("collapseSpaces").GetBoolean()),
                _ => throw new InvalidDataException(),
            };
        }

        private static IEnumerable<TestCaseData> Cases()
        {
            JsonElement cases = ReadContent("test-vectors/grading.json").GetProperty("cases");
            if (cases.GetArrayLength() < 40)
            {
                throw new InvalidDataException("Too few grading cases.");
            }

            return cases.EnumerateArray().Select(c => new TestCaseData(c).SetName("Grade_" + c.GetProperty("id").GetString()));
        }

        [TestCaseSource(nameof(Cases))]
        public void Grade(JsonElement item)
        {
            JsonElement answer = item.GetProperty("answer");
            bool actual = MockGrader.Grade(Key(item.GetProperty("question")),
                answer.TryGetProperty("optionId", out JsonElement option) ? option.GetString() : null,
                answer.TryGetProperty("value", out JsonElement value) ? value.GetBoolean() : null,
                answer.TryGetProperty("text", out JsonElement text) ? text.GetString() : null);
            Assert.That(actual, Is.EqualTo(item.GetProperty("correct").GetBoolean()));
        }

        [Test]
        public void InvalidAnswerShapeIsNeverCorrect()
        {
            Assert.That(MockGrader.Grade(new TrueFalseKey(false)), Is.False);
            Assert.That(MockGrader.Grade(new TrueFalseKey(true), value: true, text: "true"), Is.False);
            Assert.That(MockGrader.Grade(new SingleChoiceKey("a"), text: "a"), Is.False);
        }
    }
}
