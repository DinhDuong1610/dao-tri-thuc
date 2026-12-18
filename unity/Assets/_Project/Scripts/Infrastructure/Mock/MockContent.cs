#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using DaoTriThuc.Domain.Content;

namespace DaoTriThuc.Infrastructure.Mock
{
    internal static class MockContent
    {
        public static XElement Parse(string json)
        {
            using var reader = JsonReaderWriterFactory.CreateJsonReader(Encoding.UTF8.GetBytes(json), new XmlDictionaryReaderQuotas());
            return XElement.Load(reader);
        }

        public static QuestionSet LoadSet(string json)
        {
            var root = Parse(json);
            var mandatory = root.Element("mandatoryRequirementCodes")!.Elements().Select(x => x.Value).ToArray();
            return new QuestionSet(Text(root, "code"), Text(root, "rewardScopeId"), Text(root, "title"),
                Text(root, "subject"), (int)root.Element("grade")!, (int)root.Element("version")!,
                (int)root.Element("passThreshold")!, root.Element("waveGroupSizes")!.Elements().Select(x => (int)x).ToArray(),
                root.Element("requirements")!.Elements().Select(r => new Requirement(Text(r, "code"), Text(r, "title"),
                    (int)r.Element("waveGroup")!, (int)r.Element("order")!, mandatory.Contains(Text(r, "code")),
                    r.Element("questions")!.Elements().Select(MapQuestion).ToArray())).ToArray());
        }

        private static string Text(XElement node, string name) =>
            node.Element(name)?.Value ?? throw new InvalidDataException(name);

        private static Question MapQuestion(XElement q)
        {
            AnswerKey key = Text(q, "kind") switch
            {
                "singleChoice" => new SingleChoiceKey(Text(q, "correctOptionId")),
                "trueFalse" => new TrueFalseKey((bool)q.Element("correctAnswer")!),
                "shortAnswer" => new ShortAnswerKey(q.Element("acceptedAnswers")!.Elements().Select(x => x.Value).ToArray(),
                    (bool?)q.Element("trimEdges") ?? true, (bool?)q.Element("ignoreCase") ?? false,
                    (bool?)q.Element("collapseSpaces") ?? false),
                _ => throw new InvalidDataException("Unknown question kind.")
            };
            var options = q.Element("options")?.Elements().Select(o => new ChoiceOption(Text(o, "id"), Text(o, "text")));
            return new Question(Text(q, "code"), Text(q, "role") == "original" ? QuestionRole.Original : QuestionRole.Variant,
                Text(q, "prompt"), (string?)q.Element("codeBlock"), options?.ToArray() ?? Array.Empty<ChoiceOption>(),
                key, Text(q, "explanation"), (string?)q.Element("answerDisplay"));
        }
    }
}
#endif
