import {
  type Answer,
  combat,
  contest,
  type First,
  Funds,
  grade,
  type Key,
  learning as learningConfig,
  normalize,
  type Practice,
  repair,
  rewards,
} from "./rules.ts";
import {
  type Building,
  checkpoint,
  type Command,
  deploy,
  fail,
  invalid,
  object,
  type Report,
  snapshot,
} from "./combat.ts";

type Question = {
  questionVersionId: string;
  role: string;
  kind: string;
  prompt: string;
  codeBlock: string | null;
  options: { id: string; text: string }[] | null;
};
type Requirement = {
  requirementId: string;
  title: string;
  mandatory: boolean;
  wave: number;
  questions: Question[];
  last?: string;
};
type Result = { requirementId: string; outcome: string };
type Wave = { wave: number; reinforcement: number; commands: Command[] };
type Reward = { kind: string; amount: number };
export type Input = Report & {
  assignmentId: string;
  practice: boolean;
  attemptId: string;
  questionVersionId: string;
  answer: Answer;
  commands: Command[];
  idempotencyKey: string;
  configVersion?: string;
};
export type Context = {
  studentId: string;
  serviceDay: string;
  balance: number;
  rewardScopeId: string;
  first: First[];
  practice: Practice[];
  kind: string;
  played: boolean;
  contestState: string;
  closesAt: string | null;
  threshold: number;
  requirements: Requirement[];
  buildings: Building[];
  game?: Game;
  status: string;
  key: Key;
  display: string;
  explanation: string;
  scores: number[];
  configVersion: string;
};
function create(c: Context, r: Input) {
  let mode = r.practice && c.first.some((x) => x.condition === "learning")
    ? "practice"
    : "mission";
  if (c.kind === "contest") {
    if (c.played) fail("CONTEST_ALREADY_PLAYED");
    if (c.contestState === "open") mode = "contest";
    else if (c.contestState === "finalized") mode = "makeup";
    else fail("CONTEST_NOT_OPEN");
  }
  const battle = snapshot(c.buildings, mode === "contest");
  const list = c.requirements.map((req) => {
    const variants = req.questions.filter((q) => q.role === "variant");
    const index = mode === "practice"
      ? (variants.findIndex((x) => x.questionVersionId === req.last) + 1) %
        variants.length
      : 0;
    const primary = mode === "practice"
      ? variants[index]
      : req.questions.find((q) => q.role === "original");
    if (
      !primary || variants.length < learningConfig.minVariantsPerRequirement
    ) {
      fail("CONFIG_MISMATCH");
    }
    return {
      requirementId: req.requirementId,
      title: req.title,
      wave: req.wave,
      mandatory: req.mandatory,
      primary,
      retry: variants[mode === "practice" ? (index + 1) % variants.length : 0],
    };
  });
  const waveCount = Math.max(...list.map((x) => x.wave));
  if (
    !list.length || waveCount > combat.waves.length ||
    Array.from({ length: waveCount }, (_, i) => i + 1).some((wave) =>
      !list.some((r) => r.wave === wave)
    )
  ) fail("CONFIG_MISMATCH");
  const funds = new Funds(
    combat.reinforcement.initial,
    combat.reinforcement.perRequirementMet,
  );
  return {
    attemptId: crypto.randomUUID(),
    seed: crypto.getRandomValues(new Uint32Array(1))[0],
    mode,
    battle,
    list,
    waveCount,
    funds,
    threshold: c.threshold,
    phase: "questions",
    currentWave: 1,
    baseHp: battle.baseHp,
    results: [] as Result[],
    retry: false,
    expectedSeq: 1,
    waves: [] as Wave[],
    combatOutcome: "pending",
    paid: [] as Reward[],
    score: 0,
    configVersion: combat.configVersion,
  };
}
export type Game = ReturnType<typeof create>;
function question(q: Question) {
  return {
    questionVersionId: q.questionVersionId,
    kind: q.kind,
    prompt: q.prompt,
    codeBlock: q.codeBlock,
    options: q.options?.map(({ id, text }) => ({ id, text })) ?? null,
  };
}
function pending(g: Game) {
  const req = g.list[g.results.length];
  if (!req || !["questions", "review"].includes(g.phase)) return null;
  const q = g.retry ? req.retry : req.primary;
  return { requirementId: req.requirementId, role: q.role, ...question(q) };
}
function learning(g: Game) {
  const met = new Set(
    g.results.filter((x) => x.outcome !== "not_met").map((x) =>
      x.requirementId
    ),
  );
  const mandatoryMissing = g.list.filter((x) =>
    x.mandatory && !met.has(x.requirementId)
  ).map((x) => x.requirementId);
  return {
    met: met.size,
    threshold: g.threshold,
    passed: met.size >= g.threshold && !mandatoryMissing.length,
    mandatoryMissing,
  };
}
function state(g: Game, c: Context) {
  const {
    attemptId,
    currentWave,
    phase,
    baseHp,
    results,
    expectedSeq,
    waves,
    combatOutcome,
  } = g;
  const status = c.status ?? "active", active = status === "active";
  return {
    attemptId,
    state: status,
    phase: active ? phase : "result",
    currentWave,
    reinforcement: active ? g.funds.balance : 0,
    baseHp,
    results,
    pendingQuestion: active ? pending(g) : null,
    expectedSeq,
    waves,
    combatOutcome,
    learning: learning(g),
    contestClosesAt: g.mode === "contest" ? c.closesAt : null,
  };
}
function start(g: Game, c: Context) {
  const { attemptId, mode, seed, configVersion, waveCount, battle } = g;
  const { workshopLevel, workshopPct, baseHp } = battle;
  return {
    attemptId,
    resumed: !!c.game,
    mode,
    seed,
    configVersion,
    layoutId: combat.layouts[0].id,
    workshopLevel,
    workshopPct,
    baseHp,
    baseHpDisplayMultiplier: combat.baseHpDisplayMultiplier,
    buildings: battle.buildings.map((
      { id, type, level, cell, rotation, stored, status, repairCost },
    ) => ({ id, type, level, cell, rotation, stored, status, repairCost })),
    reinforcement: combat.reinforcement.initial,
    waveCount,
    passThreshold: g.threshold,
    requirementCount: g.list.length,
    mandatoryRequirementIds: g.list.filter((x) => x.mandatory).map((x) =>
      x.requirementId
    ),
    groups: Array.from(
      { length: waveCount },
      (_, i) => ({
        wave: i + 1,
        requirements: g.list.filter((x) => x.wave === i + 1).map((x) => ({
          requirementId: x.requirementId,
          title: x.title,
          question: question(x.primary),
        })),
      }),
    ),
    state: state(g, c),
  };
}
function grant(g: Game, c: Context) {
  const preview = rewards(
    {
      ...c,
      mode: g.mode,
      attemptId: g.attemptId,
      learningPassed: learning(g).passed,
      won: g.combatOutcome === "won",
    },
    c.first,
    c.practice,
  );
  const amount = preview.learning || preview.practice || preview.combat;
  if (!amount) return [];
  const kind = preview.learning
    ? "learning_first"
    : preview.combat
    ? "combat_first"
    : "practice";
  g.paid.push({ kind, amount });
  return [{ kind, amount, balanceAfter: c.balance + amount }];
}
function answer(g: Game, c: Context, r: Input) {
  const q = pending(g) ?? fail("WRONG_PHASE");
  if (q.questionVersionId !== r.questionVersionId) {
    fail("QUESTION_NOT_EXPECTED");
  }
  const key = { ...c.key, kind: q.kind }, a = r.answer;
  if (
    !object(a) || Object.keys(a).length !== 1 ||
    !(q.kind === "singleChoice"
      ? typeof a.optionId === "string"
      : q.kind === "trueFalse"
      ? typeof a.value === "boolean"
      : typeof a.text === "string")
  ) invalid("answer");
  const correct = grade(key, a);
  const requirementId = q.requirementId;
  const requirementOutcome = correct
    ? (g.retry ? "after_retry" : "first_try")
    : g.retry
    ? "not_met"
    : "pending_retry";
  const reinforcementGranted = correct ? g.funds.met(requirementId) : 0;
  g.retry = requirementOutcome === "pending_retry";
  if (!g.retry) {
    g.results.push({ requirementId, outcome: requirementOutcome });
    const next = g.list[g.results.length];
    if (g.phase === "questions" && next?.wave !== g.currentWave) {
      g.phase = "deploying";
      g.funds.enter("Deploying");
    } else if (!next) g.phase = "result";
  }
  return {
    submission: {
      ...q,
      answer: a.text === undefined ? a : { text: normalize(a.text, key) },
    },
    response: {
      correct,
      requirementId,
      requirementOutcome,
      explanation: c.explanation,
      correctAnswerDisplay: correct ? null : c.display,
      nextQuestion: pending(g),
      reinforcementGranted,
      reinforcement: g.funds.balance,
      learning: learning(g),
      rewards: grant(g, c),
      phase: g.phase,
    },
  };
}
function finish(g: Game, c: Context) {
  if (!["result", "review"].includes(g.phase)) fail("WRONG_PHASE");
  const { met, threshold, passed } = learning(g);
  const results = g.list.map(({ requirementId, title }, i) => ({
    requirementId,
    title,
    outcome: g.results[i]?.outcome ?? "not_met",
  }));
  const hp = { ...g.battle.hp };
  for (const b of g.battle.buildings) {
    if (b.type === "town_hall") hp[b.id] = g.baseHp;
    if (b.status === "ruined") hp[b.id] = 0;
  }
  const quotes = g.mode === "contest" || !g.waves.length
    ? []
    : repair(g.battle.buildings, hp).filter((x) => x.status !== "intact").map((
      { structureId, status, cost },
    ) => ({ buildingId: structureId, status, cost }));
  g.phase = "result";
  g.funds.enter("Ended");
  return {
    learning: { met, threshold, passed, results },
    combat: { outcome: g.combatOutcome, baseHp: g.baseHp },
    rewards: g.paid,
    balance: c.balance,
    contest: g.mode === "contest"
      ? {
        score: g.score,
        provisionalRank: 1 + c.scores.filter((n) => n > g.score).length,
      }
      : null,
    repair: quotes,
  };
}
export function transition(endpoint: string, r: Input, c: Context) {
  const starting = endpoint === "attempt-start";
  const g = c.game
    ? structuredClone(c.game)
    : starting
    ? create(c, r)
    : fail("NOT_FOUND");
  if (
    g.configVersion !== combat.configVersion ||
    starting &&
      (r.configVersion && r.configVersion !== g.configVersion ||
        c.configVersion !== g.configVersion)
  ) fail("CONFIG_MISMATCH");
  g.funds = Object.assign(new Funds(0, 0), g.funds);
  const change: {
    response: object;
    submission?: object;
    commands?: object[];
    flags?: string[];
  } = { response: {} };
  if (starting) change.response = start(g, c);
  else if (endpoint === "get-attempt-state") change.response = state(g, c);
  else {
    if (c.status === "locked") fail("CONTEST_CLOSED");
    if (c.status !== "active") fail("ATTEMPT_NOT_ACTIVE");
    switch (endpoint) {
      case "answer-submit":
        Object.assign(change, answer(g, c, r));
        break;
      case "wave-start": {
        if (g.phase !== "deploying" || r.wave !== g.currentWave) {
          fail("WRONG_PHASE");
        }
        const deployment = {
          wave: r.wave,
          reinforcement: r.wave === 1
            ? g.funds.balance
            : g.funds.grantedThisWave,
          commands: r.commands,
        };
        change.commands = deploy(g.battle, g.funds, r.commands, g.expectedSeq);
        g.expectedSeq += r.commands.length;
        g.waves.push(deployment);
        g.phase = "wave_running";
        g.funds.enter("WaveRunning");
        change.response = {
          accepted: true,
          reinforcement: g.funds.balance,
          deployment,
          phase: g.phase,
        };
        break;
      }
      case "wave-checkpoint": {
        if (g.phase !== "wave_running" || r.wave !== g.currentWave) {
          fail("WRONG_PHASE");
        }
        const intact = checkpoint(g.battle, r, g.baseHp);
        g.baseHp = r.townHallHpAfter;
        if (!g.baseHp || g.currentWave === g.waveCount) {
          g.combatOutcome = g.baseHp ? "won" : "lost";
          g.funds.enter("Review");
          g.phase = g.results.length === g.list.length ? "result" : "review";
        } else {
          g.currentWave++;
          g.phase = "questions";
          g.funds.enter("Questions");
        }
        change.flags = g.combatOutcome === "won" && g.expectedSeq === 1
          ? ["win_without_commands"]
          : !g.baseHp && intact
          ? ["loss_without_damage"]
          : [];
        change.response = {
          accepted: true,
          phase: g.phase,
          currentWave: g.currentWave,
          baseHp: g.baseHp,
          combatOutcome: g.combatOutcome,
          rewards: grant(g, c),
          flagged: change.flags.length > 0,
        };
        break;
      }
      case "attempt-finish":
        change.response = finish(g, c);
        break;
      default:
        fail("NOT_FOUND");
    }
  }
  const score = contest.score;
  g.score = g.results.reduce(
    (sum, x) =>
      sum +
      (x.outcome === "first_try"
        ? score.perFirstTry
        : x.outcome === "after_retry"
        ? score.perAfterRetry
        : 0),
    0,
  ) + Math.floor(g.baseHp * 10 / combat.baseHp) * score.perBaseHp +
    (g.combatOutcome === "won" ? score.winBonus : 0);
  return {
    ...change,
    game: g,
    passed: learning(g).passed,
    pending: pending(g),
    config: starting && !c.game ? combat : undefined,
  };
}
