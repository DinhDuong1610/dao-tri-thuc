using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using DaoTriThuc.Domain.Content;
using NUnit.Framework;

namespace DaoTriThuc.Tests.Content
{
    public class ContentModelTests
    {
        private static Question Short(string code, QuestionRole role, string answer = "6")
        {
            return new Question(code, role, "Lệnh in ra gì?", "print(3 * 2)", Array.Empty<ChoiceOption>(),
                new ShortAnswerKey(new[] { answer }, true, false, false), "Giải thích.", null);
        }

        private static Requirement Req(string code, int wave, int order)
        {
            return new Requirement(code, "Yêu cầu " + code, wave, order, false,
                new[] { Short(code + "-o", QuestionRole.Original), Short(code + "-v1", QuestionRole.Variant), Short(code + "-v2", QuestionRole.Variant) });
        }

        private static QuestionSet Set(params Requirement[] requirements)
        {
            return new QuestionSet("set", "scope", "Bộ", "python", 7, 1, 1, new[] { 3, 3, 2 }, requirements);
        }

        [Test]
        public void RequirementsInWaveFiltersAndSortsByOrderThenCode()
        {
            QuestionSet set = Set(Req("c", 1, 3), Req("x", 2, 1), Req("b", 1, 2), Req("a", 1, 2));

            Assert.That(set.RequirementsInWave(1).Select(r => r.Code), Is.EqualTo(new[] { "a", "b", "c" }));
            Assert.That(set.RequirementsInWave(2).Select(r => r.Code), Is.EqualTo(new[] { "x" }));
            Assert.That(set.RequirementsInWave(3), Is.Empty);
            Assert.That(set.WaveCount, Is.EqualTo(3));
        }

        [Test]
        public void RequirementSplitsOriginalAndVariantsInFileOrder()
        {
            var requirement = new Requirement("r", "t", 1, 1, true, new[]
            {
                Short("v1", QuestionRole.Variant), Short("o", QuestionRole.Original), Short("v2", QuestionRole.Variant),
            });

            Assert.That(requirement.Original.Code, Is.EqualTo("o"));
            Assert.That(requirement.Variants.Select(q => q.Code), Is.EqualTo(new[] { "v1", "v2" }));
            Assert.That(requirement.Questions.Count, Is.EqualTo(3));
            Assert.That(requirement.IsMandatory, Is.True);
        }

        [Test]
        public void RequirementRejectsZeroOrTwoOriginals()
        {
            Assert.Throws<ArgumentException>(() => new Requirement("r", "t", 1, 1, false, new[] { Short("v", QuestionRole.Variant) }));
            Assert.Throws<ArgumentException>(() => new Requirement("r", "t", 1, 1, false,
                new[] { Short("o1", QuestionRole.Original), Short("o2", QuestionRole.Original) }));
        }

        [Test]
        public void QuestionKindFollowsKeyAndOptionsMatchKind()
        {
            var choice = new Question("q", QuestionRole.Original, "Chọn", null,
                new[] { new ChoiceOption("a", "7"), new ChoiceOption("b", "12") }, new SingleChoiceKey("a"), "Vì 3 + 4 = 7.", null);
            Assert.That(choice.Kind, Is.EqualTo(QuestionKind.SingleChoice));
            Assert.That(new TrueFalseKey(true).Kind, Is.EqualTo(QuestionKind.TrueFalse));

            Assert.Throws<ArgumentException>(() => new Question("q", QuestionRole.Original, "p", null,
                Array.Empty<ChoiceOption>(), new SingleChoiceKey("a"), "e", null));
            Assert.Throws<ArgumentException>(() => new Question("q", QuestionRole.Original, "p", null,
                new[] { new ChoiceOption("a", "x") }, new TrueFalseKey(false), "e", null));
        }

        [Test]
        public void ShortAnswerKeyNeedsAnAnswer()
        {
            Assert.Throws<ArgumentException>(() => new ShortAnswerKey(Array.Empty<string>(), true, false, false));
            Assert.Throws<ArgumentNullException>(() => new ShortAnswerKey(null!, true, false, false));
        }

        [Test]
        public void PassThresholdMustBeWithinRequirementCount()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new QuestionSet("s", "s", "t", "python", 7, 1, 0, new[] { 1 }, new[] { Req("a", 1, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new QuestionSet("s", "s", "t", "python", 7, 1, 2, new[] { 1 }, new[] { Req("a", 1, 1) }));
        }

        [Test]
        public void ListsAreDefensivelyCopiedAndReadOnly()
        {
            var questions = new List<Question> { Short("o", QuestionRole.Original), Short("v1", QuestionRole.Variant) };
            var requirement = new Requirement("r", "t", 1, 1, false, questions);
            questions.Add(Short("v2", QuestionRole.Variant));

            Assert.That(requirement.Questions.Count, Is.EqualTo(2));
            Assert.That(requirement.Questions, Is.Not.InstanceOf<List<Question>>());
            Assert.Throws<ArgumentException>(() => new Requirement("r", "t", 1, 1, false, new Question[] { null! }));
        }

        [Test]
        public void ModelTypesHaveNoPublicSetters()
        {
            Type[] types = { typeof(QuestionSet), typeof(Requirement), typeof(Question), typeof(ChoiceOption),
                typeof(SingleChoiceKey), typeof(TrueFalseKey), typeof(ShortAnswerKey) };
            foreach (Type type in types)
            {
                foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    MethodInfo? setter = property.SetMethod;
                    bool isInitOnly = setter != null && setter.ReturnParameter.GetRequiredCustomModifiers()
                        .Any(m => m.FullName == "System.Runtime.CompilerServices.IsExternalInit");
                    bool settableAfterConstruction = setter != null && setter.IsPublic && !isInitOnly;
                    Assert.That(settableAfterConstruction, Is.False, $"{type.Name}.{property.Name}");
                }
            }
        }

        [Test]
        public void DemoSetFromRepoMapsToModel()
        {
            QuestionSet set = LoadSet(Path.Combine(RepoRoot(), "content", "examples", "sets", "demo-python-operators.json"));

            Assert.That(set.Requirements.Count, Is.EqualTo(8));
            Assert.That(set.PassThreshold, Is.EqualTo(6));
            for (int wave = 1; wave <= set.WaveCount; wave++)
            {
                Assert.That(set.RequirementsInWave(wave).Count, Is.EqualTo(set.WaveGroupSizes[wave - 1]), $"wave {wave}");
            }

            foreach (Requirement requirement in set.Requirements)
            {
                Assert.That(requirement.Variants.Count, Is.GreaterThanOrEqualTo(2), requirement.Code);
            }
        }

        private static string RepoRoot()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AGENTS.md")))
            {
                dir = dir.Parent;
            }

            return dir?.FullName ?? throw new InvalidOperationException("Repo root not found.");
        }

        // Test-only mapper; the real JSON loader belongs to Infrastructure (T-210).
        private static QuestionSet LoadSet(string path)
        {
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement root = doc.RootElement;
            var mandatory = new HashSet<string>(root.GetProperty("mandatoryRequirementCodes").EnumerateArray().Select(e => e.GetString()!));
            var requirements = new List<Requirement>();
            foreach (JsonElement r in root.GetProperty("requirements").EnumerateArray())
            {
                var questions = r.GetProperty("questions").EnumerateArray().Select(MapQuestion).ToList();
                string code = r.GetProperty("code").GetString()!;
                requirements.Add(new Requirement(code, r.GetProperty("title").GetString()!, r.GetProperty("waveGroup").GetInt32(),
                    r.GetProperty("order").GetInt32(), mandatory.Contains(code), questions));
            }

            return new QuestionSet(root.GetProperty("code").GetString()!, root.GetProperty("rewardScopeId").GetString()!,
                root.GetProperty("title").GetString()!, root.GetProperty("subject").GetString()!, root.GetProperty("grade").GetInt32(),
                root.GetProperty("version").GetInt32(), root.GetProperty("passThreshold").GetInt32(),
                root.GetProperty("waveGroupSizes").EnumerateArray().Select(e => e.GetInt32()).ToList(), requirements);
        }

        private static Question MapQuestion(JsonElement q)
        {
            string kind = q.GetProperty("kind").GetString()!;
            AnswerKey key;
            var options = new List<ChoiceOption>();
            switch (kind)
            {
                case "singleChoice":
                    key = new SingleChoiceKey(q.GetProperty("correctOptionId").GetString()!);
                    options.AddRange(q.GetProperty("options").EnumerateArray()
                        .Select(o => new ChoiceOption(o.GetProperty("id").GetString()!, o.GetProperty("text").GetString()!)));
                    break;
                case "trueFalse":
                    key = new TrueFalseKey(q.GetProperty("correctAnswer").GetBoolean());
                    break;
                case "shortAnswer":
                    key = new ShortAnswerKey(q.GetProperty("acceptedAnswers").EnumerateArray().Select(e => e.GetString()!).ToList(),
                        Flag(q, "trimEdges", true), Flag(q, "ignoreCase", false), Flag(q, "collapseSpaces", false));
                    break;
                default:
                    throw new InvalidDataException("Unknown kind " + kind);
            }

            QuestionRole role = q.GetProperty("role").GetString() == "original" ? QuestionRole.Original : QuestionRole.Variant;
            return new Question(q.GetProperty("code").GetString()!, role, q.GetProperty("prompt").GetString()!,
                Optional(q, "codeBlock"), options, key, q.GetProperty("explanation").GetString()!, Optional(q, "answerDisplay"));
        }

        private static bool Flag(JsonElement q, string name, bool fallback)
        {
            return q.TryGetProperty(name, out JsonElement v) ? v.GetBoolean() : fallback;
        }

        private static string? Optional(JsonElement q, string name)
        {
            return q.TryGetProperty(name, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        }
    }
}
