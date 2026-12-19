import config from "./config.json" with { type: "json" };
export const { combat, economy, island, learning, contest } = config;
const standard = combat.layouts.find((layout) => layout.id === "standard")!;
const reservedCells = new Set([
  ...standard.spawnPoints,
  ...standard.rallyPoints,
  ...standard.structures.filter((s) => s.type === "gate"),
].map((point) => point.cell.join()));
export function reservedCombatCell(column: number, row: number) {
  return reservedCells.has([column, row].join());
}
export type Answer = { optionId?: string; value?: boolean; text?: string };
export type Key = {
  kind: string;
  correctOptionId?: string;
  correctAnswer?: boolean;
  acceptedAnswers?: string[];
  trimEdges?: boolean;
  collapseSpaces?: boolean;
  ignoreCase?: boolean;
};
export function normalize(text: string, q: Key) {
  let s = text.normalize("NFC");
  if (q.trimEdges ?? true) {
    s = s.replace(/^\p{White_Space}+|\p{White_Space}+$/gu, "");
  }
  if (q.collapseSpaces) s = s.replace(/\p{White_Space}+/gu, " ");
  return q.ignoreCase ? s.toUpperCase() : s;
}
export function grade(q: Key, a: Answer) {
  if (Object.keys(a).length !== 1) return false;
  switch (q.kind) {
    case "singleChoice":
      return typeof a.optionId === "string" && a.optionId === q.correctOptionId;
    case "trueFalse":
      return typeof a.value === "boolean" && a.value === q.correctAnswer;
    case "shortAnswer":
      return typeof a.text === "string" &&
        !!q.acceptedAnswers?.some((x) =>
          normalize(x, q) === normalize(a.text!, q)
        );
    default:
      return false;
  }
}
export class Funds {
  balance: number;
  per: number;
  grantedThisWave = 0;
  credited: string[] = [];
  phase = "Questions";
  constructor(initial: number, per: number) {
    this.balance = initial;
    this.per = per;
  }
  met(id: string) {
    if (
      this.phase !== "Questions" || !id.trim() || this.credited.includes(id)
    ) return 0;
    this.credited.push(id);
    this.balance += this.per;
    this.grantedThisWave += this.per;
    return this.per;
  }
  spend(n: number) {
    if (this.phase !== "Deploying" || n <= 0 || n > this.balance) return false;
    this.balance -= n;
    return true;
  }
  enter(next: string) {
    if (
      next !== "Ended" &&
      !({
        Questions: ["Deploying"],
        Deploying: ["WaveRunning"],
        WaveRunning: ["Questions", "Review"],
      } as Record<string, string[]>)[this.phase]?.includes(next)
    ) return false;
    if (next === "Ended") this.balance = 0;
    if (next !== "Deploying") this.grantedThisWave = 0;
    this.phase = next;
    return true;
  }
}
type Scope = { studentId: string; rewardScopeId: string };
export type First = Scope & { condition: string; attemptId: string };
export type Practice = {
  studentId: string;
  serviceDay: string;
  slot: number;
  attemptId: string;
};
const scoped = (a: Scope, history: First[]) =>
  history.filter((x) =>
    x.studentId === a.studentId && x.rewardScopeId === a.rewardScopeId
  );
export function rewards(
  a: Scope & {
    mode: string;
    attemptId: string;
    serviceDay: string;
    learningPassed: boolean;
    won: boolean;
  },
  first: First[],
  practice: Practice[],
) {
  const claims = scoped(a, first),
    learned = claims.find((x) => x.condition === "learning");
  const previous = learned && learned.attemptId !== a.attemptId;
  const history = practice.filter((x) => x.studentId === a.studentId);
  const amount = economy.practice.materialsPerPass;
  const available = Array.from({
    length: Math.floor(economy.practice.dailyCap / amount),
  }, (_, i) => i + 1).filter((i) =>
    !history.some((x) => x.serviceDay === a.serviceDay && x.slot === i)
  );
  const training = a.mode === "practice" || a.mode === "contest" && previous;
  const slot = training && previous && a.learningPassed &&
      !history.some((x) => x.attemptId === a.attemptId)
    ? available.shift() ?? null
    : null;
  return {
    learning: !training && a.learningPassed && !learned
      ? economy.firstTimeRewards.learning
      : 0,
    combat: !training && a.won && !claims.some((x) => x.condition === "combat")
      ? economy.firstTimeRewards.combat
      : 0,
    practice: slot ? amount : 0,
    slot,
    rewardsLeftToday: available.length,
  };
}
export function rankReward(
  x: {
    rank: number;
    score: number;
    finalized: boolean;
    alreadyClaimed: boolean;
  },
) {
  const tier = x.finalized && !x.alreadyClaimed && x.score > 0
    ? contest.badgeTiers[x.rank - 1] ?? null
    : null;
  return { materials: tier ? economy.contestRankBonus[x.rank - 1] : 0, tier };
}
export function regrade(
  x: Scope & { previouslyPassed: boolean; nowPassed: boolean; first: First[] },
) {
  return !x.previouslyPassed && x.nowPassed &&
      !scoped(x, x.first).some((c) => c.condition === "learning")
    ? economy.firstTimeRewards.learning
    : 0;
}
export type Structure = {
  id: string;
  type: string;
  level: number;
  paidValue?: number;
};
export type Counts = Record<string, number>;
export const maxHp = (s: Structure) =>
  combat.structures.find((t) => t.id === s.type)!.hpByLevel[s.level - 1];
export function repair(
  structures: Structure[],
  hp: Counts,
  cap = combat.repair.maxPerAttempt,
) {
  const rows = structures.filter((s) => !["wall", "gate"].includes(s.type))
    .sort((a, b) => a.id < b.id ? -1 : 1).map((s) => {
      const status = hp[s.id] === 0
        ? "ruined"
        : hp[s.id] * 2 <= maxHp(s)
        ? "damaged"
        : "intact";
      const value = s.paidValue ?? (combat.repair.baseValue as Counts)[s.type];
      const pct = status === "ruined"
        ? combat.repair.ruinedPct
        : combat.repair.damagedPct;
      return {
        structureId: s.id,
        status,
        cost: status === "intact"
          ? 0
          : Math.max(1, Math.ceil(value * pct / 100)),
      };
    });
  const damaged = rows.filter((r) => r.cost);
  const total = damaged.reduce((sum, r) => sum + r.cost, 0);
  if (total > cap) {
    const min = damaged.length <= cap ? 1 : 0;
    const shares = damaged.map((r) => r.cost * cap);
    let left = cap;
    damaged.forEach((r, i) => {
      r.cost = Math.max(min, Math.floor(shares[i] / total));
      left -= r.cost;
    });
    while (left) {
      const direction = Math.sign(left);
      let best = -1, priority = -Infinity;
      damaged.forEach((r, i) => {
        if (direction < 0 && r.cost <= min) return;
        const score = direction * (shares[i] - r.cost * total);
        if (score > priority || direction < 0 && score === priority) {
          best = i;
          priority = score;
        }
      });
      damaged[best].cost += direction;
      left -= direction;
    }
  }
  return rows;
}
