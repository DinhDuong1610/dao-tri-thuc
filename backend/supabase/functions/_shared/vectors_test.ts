import { Funds, grade, rankReward, regrade, repair, rewards } from "./rules.ts";
import config from "./config.json" with { type: "json" };
function read(path: string) {
  return JSON.parse(
    Deno.readTextFileSync(
      new URL("../../../../content/" + path + ".json", import.meta.url),
    ),
  );
}
function canonical(x: unknown): unknown {
  if (Array.isArray(x)) return x.map(canonical);
  return x && typeof x === "object"
    ? Object.fromEntries(
      Object.entries(x).sort(([a], [b]) => a.localeCompare(b)).map((
        [k, v],
      ) => [k, canonical(v)]),
    )
    : x;
}
export function equal(a: unknown, b: unknown, id = "") {
  const stringify = (v: unknown) => JSON.stringify(canonical(v));
  if (stringify(a) !== stringify(b)) {
    throw Error(id + " " + stringify(a) + " != " + stringify(b));
  }
}
Deno.test("deployment bundle matches repository config", () => {
  for (const [name, value] of Object.entries(config)) {
    equal(value, read("config/" + name), name);
  }
});
Deno.test("grading", () => {
  for (const t of read("test-vectors/grading").cases) {
    equal(grade(t.question, t.answer), t.correct, t.id);
  }
});
Deno.test("reinforcement", () => {
  for (const t of read("test-vectors/reinforcement").attempts) {
    const f = new Funds(t.initial, t.perRequirementMet);
    for (const s of t.steps) {
      const result = s.action === "enter"
        ? f.enter(s.input)
        : s.action === "met"
        ? f.met(s.input)
        : f.spend(s.input);
      equal([result, f.balance, f.grantedThisWave], [
        s.result,
        s.balance,
        s.grantedThisWave,
      ], t.attemptId);
    }
  }
});
Deno.test("repair", () => {
  for (const t of read("test-vectors/repair").cases) {
    equal(repair(t.structures, t.lowestHp, t.maxPerAttempt), t.expected, t.id);
  }
});
Deno.test("rewards", () => {
  const v = read("test-vectors/rewards");
  for (const t of v.cases) {
    equal(rewards(t.attempt, t.first, t.practice), t.expected, t.id);
  }
  for (const t of v.ranks) {
    equal(rankReward(t), { materials: t.materials, tier: t.tier });
  }
  for (const t of v.regrades) equal(regrade(t), t.bonus);
});
