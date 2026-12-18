using System;
using System.IO;
using System.Text.Json;
using DaoTriThuc.Domain.Economy;
using DaoTriThuc.Tests.Ports;
using NUnit.Framework;

namespace DaoTriThuc.Tests.Economy
{
    public class RewardTests
    {
        private static readonly JsonSerializerOptions _options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        };

        [Test]
        public void SharedRewardVectors()
        {
            string root = Path.Combine(TestPaths.RepositoryRoot(), "content");
            var rules = RewardRules.Parse(File.ReadAllText(Path.Combine(root, "config", "economy.json")));
            using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "test-vectors", "rewards.json")));
            JsonElement data = document.RootElement;
            Assert.That(rules.ConfigVersion, Is.EqualTo(data.GetProperty("configVersion").GetString()));
            foreach (JsonElement row in data.GetProperty("cases").EnumerateArray())
            {
                var result = rules.Preview(row.GetProperty("attempt").Deserialize<RewardAttempt>(_options)!,
                    row.GetProperty("first").Deserialize<FirstClaim[]>(_options)!,
                    row.GetProperty("practice").Deserialize<PracticeClaim[]>(_options)!);
                Assert.That(result, Is.EqualTo(row.GetProperty("expected").Deserialize<RewardPreview>(_options)), row.GetProperty("id").GetString());
            }

            foreach (JsonElement row in data.GetProperty("ranks").EnumerateArray())
            {
                string contest = row.GetProperty("contestId").GetString()!;
                var result = rules.PreviewRank(contest, row.GetProperty("rank").GetInt32(), row.GetProperty("score").GetInt32(),
                    row.GetProperty("finalized").GetBoolean(), row.GetProperty("alreadyClaimed").GetBoolean());
                string? tier = row.GetProperty("tier").GetString();
                Assert.That(result, Is.EqualTo(new RankPreview(row.GetProperty("materials").GetInt32(),
                    tier == null ? null : new Badge(contest, tier))));
            }

            foreach (JsonElement row in data.GetProperty("regrades").EnumerateArray())
            {
                Assert.That(rules.PreviewRegrade(row.GetProperty("studentId").GetString()!, row.GetProperty("rewardScopeId").GetString()!,
                    row.GetProperty("previouslyPassed").GetBoolean(), row.GetProperty("nowPassed").GetBoolean(),
                    row.GetProperty("first").Deserialize<FirstClaim[]>(_options)!),
                    Is.EqualTo(row.GetProperty("bonus").GetInt32()));
            }
        }

        [Test]
        public void MaterialsCannotDrawOnBadgesOrReinforcement()
        {
            var wallet = new Wallet(10, new AttemptBalance("a", 99), new[] { new Badge("c", "gold") });
            var after = wallet.PreviewDelta(-10);
            Assert.That(wallet.Materials, Is.EqualTo(10));
            Assert.That(after.Materials, Is.Zero);
            Assert.That(after.Attempt, Is.EqualTo(wallet.Attempt));
            Assert.That(after.Badges, Is.EqualTo(wallet.Badges));
            Assert.Throws<ArgumentOutOfRangeException>(() => after.PreviewDelta(-1));
            Assert.Throws<OverflowException>(() => wallet.PreviewDelta(int.MaxValue));
        }
    }
}
