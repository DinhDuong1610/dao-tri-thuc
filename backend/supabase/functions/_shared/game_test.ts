import { handler, type Services } from "./http.ts";
import { type Context, type Game, type Input, transition } from "./game.ts";
import {
  type Building,
  checkpoint,
  type Command,
  deploy,
  Failure,
  snapshot,
} from "./combat.ts";
import { Funds } from "./rules.ts";
import bundle from "./config.json" with { type: "json" };

function equal(a: unknown, b: unknown) {
  if (JSON.stringify(a) !== JSON.stringify(b)) {
    throw Error(JSON.stringify(a) + " != " + JSON.stringify(b));
  }
}
const fixture = (name: string) =>
  JSON.parse(
    Deno.readTextFileSync(
      new URL(
        "../../../../content/examples/api/" + name + ".json",
        import.meta.url,
      ),
    ),
  );
const start = fixture("attempt-start.response");
const report = JSON.parse(
  Deno.readTextFileSync(
    new URL(
      "../../../../content/test-vectors/wave-checkpoint-v2.json",
      import.meta.url,
    ),
  ),
);
const commands = fixture("wave-start.request").commands;
const uuid = () => crypto.randomUUID();

Deno.test("contest win with no deployment is flagged, mandatory miss blocks learning only", async () => {
  const c = context();
  c.kind = "contest";
  c.scores = [100, 20];
  const { call, answer } = client(c);
  const a = await call("attempt-start");
  equal(a.mode, "contest");
  equal(a.buildings, start.buildings);
  const barracks = a.buildings.find((b: Building) => b.type === "barracks");
  await answer(false);
  equal((await answer(false)).requirementOutcome, "not_met");
  for (const wave of [1, 2, 3]) {
    for (let i = 0; i < (wave === 2 ? 3 : 2); i++) await answer();
    await call("wave-start", { wave, commands: [] });
    const result = await call("wave-checkpoint", {
      wave,
      townHallHpAfter: 45,
      lowestStructureHp: { ...c.game!.battle.hp, [barracks.id]: 0 },
      enemyKillsByType: { normal: 0, fast: 0, tank: 0, breaker: 0, flyer: 0 },
      robotsAliveBySquad: {},
      ticks: 1200,
      simHash: "b".repeat(64),
    });
    equal(result.flagged, wave === 3);
  }
  const end = await call("attempt-finish");
  equal(end.learning.passed, false);
  equal(end.learning.met, 7);
  equal(end.balance, 20);
  equal(end.repair, []);
  equal(end.contest, { score: 97, provisionalRank: 2 });
});
function context(): Context {
  return {
    studentId: uuid(),
    serviceDay: "2026-12-18",
    balance: 0,
    rewardScopeId: "set",
    first: [],
    practice: [],
    kind: "mission",
    played: false,
    contestState: "open",
    closesAt: null,
    threshold: 6,
    configVersion: bundle.combat.configVersion,
    requirements: Array.from({ length: 8 }, (_, i) => ({
      requirementId: uuid(),
      title: "Test",
      mandatory: i === 0,
      wave: i < 3 ? 1 : i < 6 ? 2 : 3,
      questions: ["original", "variant", "variant"].map((role) => ({
        questionVersionId: uuid(),
        role,
        kind: "trueFalse",
        prompt: "Test",
        codeBlock: null,
        options: null,
      })),
    })),
    buildings: start.buildings,
    status: "active",
    key: { kind: "trueFalse", correctAnswer: true },
    display: "Đúng",
    explanation: "Feedback",
    scores: [],
  };
}
// Fake only the two PostgREST calls. pgTAP exercises the actual lock and log.
function client(c = context()) {
  const log = new Map<string, { input: string; response: object }>();
  const svc: Services = {
    minimum: () => Promise.resolve("0.1.0"),
    identify: () => Promise.resolve(c.studentId),
    password: () => Promise.resolve(null),
    rpc: (_name, args) => {
      const { p, p_change, p_endpoint } = args as {
        p: Input;
        p_endpoint: string;
        p_change?: ReturnType<typeof transition>;
      };
      const input = JSON.stringify([p_endpoint, p]);
      const prior = log.get(p.idempotencyKey);
      if (prior) {
        return Promise.resolve(
          prior.input === input
            ? { response: prior.response }
            : { error: "IDEMPOTENCY_MISMATCH" },
        );
      }
      if (!p_change) return Promise.resolve({ context: c, version: "test" });
      const { game, response } = p_change;
      c.game = game;
      if (p_endpoint === "attempt-finish") c.status = "completed";
      for (const reward of game.paid.slice(logged)) {
        c.balance += reward.amount;
        c.first.push({
          studentId: c.studentId,
          rewardScopeId: c.rewardScopeId,
          attemptId: game.attemptId,
          condition: reward.kind.split("_")[0],
        });
      }
      logged = game.paid.length;
      log.set(p.idempotencyKey, { input, response });
      return Promise.resolve({ response });
    },
  };
  let logged = 0;
  async function call(endpoint: string, data: object = {}, error?: string) {
    const body = endpoint === "get-attempt-state"
      ? { attemptId: c.game?.attemptId }
      : {
        idempotencyKey: uuid(),
        ...(endpoint === "attempt-start"
          ? {
            assignmentId: fixture("attempt-start.request").assignmentId,
            practice: false,
          }
          : { attemptId: c.game?.attemptId }),
        ...data,
      };
    const res = await handler(endpoint, svc)(request(body));
    const json = await res.json();
    equal(json.error?.code, error);
    if (!error) equal(res.status, 200);
    return json;
  }
  async function answer(value = true) {
    const s = await call("get-attempt-state");
    return call("answer-submit", {
      answer: { value },
      questionVersionId: s.pendingQuestion.questionVersionId,
    });
  }
  return { call, answer, c };
}
function request(body: object, version = "0.1.0") {
  return new Request("http://localhost/", {
    method: "POST",
    headers: {
      authorization: "Bearer test",
      "x-dtt-client": "game/" + version,
    },
    body: JSON.stringify(body),
  });
}
Deno.test("auth-login normalizes username, hides email, checks version and lock", async () => {
  let locked = false;
  const svc: Services = {
    minimum: () => Promise.resolve("0.1.0"),
    identify: () => Promise.reject(),
    rpc: (_, args) => {
      const p = args as { p_name: string; p_lease?: string };
      equal(p.p_name, "ánh");
      return Promise.resolve(
        locked
          ? { error: "ACCOUNT_LOCKED", retryAfterSeconds: 300 }
          : p.p_lease
          ? { serverTime: "now" }
          : {
            profile: { id: "id", email: "test@example.invalid" },
            lease: "lease",
          },
      );
    },
    password: (email, pin) => {
      equal(email, "test@example.invalid");
      equal(pin, "0123");
      return Promise.resolve({
        access_token: "test",
        refresh_token: "refresh",
        expires_at: 123,
        user: { id: "id" },
      });
    },
  };
  const login = handler("auth-login", svc);
  const body = {
    username: " ÁNH ".normalize("NFD"),
    pin: "0123",
    clientVersion: "0.1.0",
  };
  equal((await login(request(body, "0.0.9"))).status, 426);
  const json = await (await login(request(body))).json();
  equal(json.student, { id: "id" });
  equal(json.session.accessToken, "test");
  locked = true;
  const res = await login(request(body));
  equal(res.status, 423);
  equal((await res.json()).error.details.retryAfterSeconds, 300);
});
Deno.test("mission, atomic deployment, reconnect, sample checkpoint, win and replay", async () => {
  const { call, answer, c } = client();
  const a = await call("attempt-start");
  equal(a.resumed, false);
  equal(JSON.stringify(a).includes("correctAnswer"), false);
  await call("wave-start", { wave: 1, commands }, "WRONG_PHASE");
  await call("answer-submit", {
    questionVersionId: uuid(),
    answer: { value: true },
  }, "QUESTION_NOT_EXPECTED");
  for (let wave = 1; wave <= 3; wave++) {
    for (let n = 0; n < (wave === 3 ? 2 : 3); n++) await answer();
    if (wave === 1) {
      await call("wave-start", {
        wave,
        commands: [commands[0], { ...commands[0], seq: 2 }],
      }, "OCCUPIED_SLOT");
      equal((await call("get-attempt-state")).expectedSeq, 1);
      await call("wave-start", { wave, commands: [commands[1]] }, "SEQ_GAP");
    }
    const batch = {
      wave,
      commands: wave === 1 ? commands : [],
      idempotencyKey: uuid(),
    };
    const accepted = await call("wave-start", batch);
    equal(await call("wave-start", batch), accepted);
    await call("wave-start", { ...batch, wave: 4 }, "IDEMPOTENCY_MISMATCH");
    const resumed = await call("attempt-start");
    const s = await call("get-attempt-state");
    equal(resumed.state, s);
    equal(resumed.resumed, true);
    equal(resumed.seed, a.seed);
    equal(s.phase, "wave_running");
    equal(s.expectedSeq, 5);
    equal(s.waves.length, wave);
    equal(s.waves[wave - 1].reinforcement, [12, 6, 4][wave - 1]);
    const data = {
      ...report,
      attemptId: a.attemptId,
      wave,
      idempotencyKey: uuid(),
      enemyKillsByType: wave === 1
        ? report.enemyKillsByType
        : { normal: 0, fast: 0, tank: 0, breaker: 0, flyer: 0 },
    };
    await call(
      "wave-checkpoint",
      { ...data, townHallHpAfter: 61 },
      "IMPLAUSIBLE_RESULT",
    );
    equal((await call("get-attempt-state")).phase, "wave_running");
    const result = await call("wave-checkpoint", data);
    equal(await call("wave-checkpoint", data), result);
    equal(result.phase, wave === 3 ? "result" : "questions");
  }
  const key = { idempotencyKey: uuid() };
  const end = await call("attempt-finish", key);
  equal(await call("attempt-finish", key), end);
  equal(end.learning.met, 8);
  equal(end.balance, 100);
  equal(c.balance, 100);
  equal(end.combat.outcome, "won");
  await call("attempt-finish", {}, "ATTEMPT_NOT_ACTIVE");
});
Deno.test("retry, early loss, review without reinforcement, repair including hall", async () => {
  const { call, answer, c } = client();
  const a = await call("attempt-start");
  const wrong = {
    idempotencyKey: uuid(),
    questionVersionId: a.state.pendingQuestion.questionVersionId,
    answer: { value: false },
  };
  const retry = await call("answer-submit", wrong);
  equal(await call("answer-submit", wrong), retry);
  equal(retry.nextQuestion.role, "variant");
  equal(retry.correctAnswerDisplay, "Đúng");
  equal((await answer()).requirementOutcome, "after_retry");
  await answer();
  await answer();
  await call("wave-start", { wave: 1, commands: [] });
  const result = await call("wave-checkpoint", {
    ...report,
    attemptId: a.attemptId,
    townHallHpAfter: 0,
    robotsAliveBySquad: {},
    lowestStructureHp: c.game!.battle.hp,
  });
  equal(result.phase, "review");
  equal(result.flagged, true);
  for (let i = 0; i < 5; i++) equal((await answer()).reinforcementGranted, 0);
  const end = await call("attempt-finish");
  equal(end.balance, 80);
  equal(end.repair, [{
    buildingId: a.buildings[0].id,
    status: "ruined",
    cost: 15,
  }]);
});
function rejects(code: string, fn: () => unknown) {
  try {
    fn();
  } catch (e) {
    if (e instanceof Failure) {
      equal(e.message, code);
      return;
    }
    throw e;
  }
  throw Error("Expected " + code);
}
Deno.test("deployment checks squad limit, reused IDs, towers, funds and rally points", () => {
  const battle = snapshot(start.buildings);
  function batch(items: object[], money = 50) {
    const funds = new Funds(money, 2);
    funds.enter("Deploying");
    return deploy(
      structuredClone(battle),
      funds,
      items.map((c, i) => ({ ...c, seq: i + 1 })) as Command[],
      1,
    );
  }
  const [tower, , squad, rally] = commands,
    upgrade = { kind: "upgradeTower", slotId: 1 };
  rejects("UNKNOWN_SLOT", () => batch([{ ...tower, slotId: 0 }]));
  rejects("UNKNOWN_TOWER_TYPE", () => batch([{ ...tower, towerType: "bad" }]));
  rejects("MISSING_TOWER", () => batch([upgrade]));
  rejects("TOWER_LEVEL_LIMIT", () => batch([tower, upgrade, upgrade, upgrade]));
  rejects("UNKNOWN_COMMAND", () => batch([{ kind: "place" }]));
  rejects("INSUFFICIENT_REINFORCEMENT", () => batch([tower], 2));
  rejects(
    "SQUAD_LIMIT",
    () => batch([squad, { ...squad, squadId: 2 }, { ...squad, squadId: 3 }]),
  );
  rejects("INVALID_SQUAD_ID", () => batch([squad, squad]));
  rejects("UNKNOWN_SQUAD_TYPE", () => batch([{ ...squad, squadType: "bad" }]));
  rejects("UNKNOWN_SQUAD", () => batch([rally]));
  rejects(
    "UNKNOWN_RALLY_POINT",
    () => batch([squad, { ...rally, rallyPointId: 5 }]),
  );
  battle.robots = { "1": 0, "2": 2 };
  rejects("INVALID_SQUAD_ID", () => batch([squad]));
  equal(batch([{ ...squad, squadId: 3 }])[0].cost, 4);
});
Deno.test("checkpoint checks all maps, previous HP, hash and tick count", () => {
  const b = snapshot(start.buildings);
  b.robots = { "1": 4 };
  checkpoint(b, report, 60);
  for (
    const patch of [
      { robotsAliveBySquad: { "1": 5 } },
      { lowestStructureHp: {} },
      { lowestStructureHp: { ...b.hp, west_gate: 1 } },
      { enemyKillsByType: { ...report.enemyKillsByType, normal: 17 } },
      { enemyKillsByType: { ...report.enemyKillsByType, extra: 0 } },
      { townHallHpAfter: 61 },
      { ticks: -1 },
      { simHash: "x" },
      { townHallHpAfter: 0, won: true },
    ]
  ) {
    rejects(
      "IMPLAUSIBLE_RESULT",
      () => checkpoint(b, { ...report, ...patch }, 60),
    );
  }
});
Deno.test("contest, makeup, practice rotation, locked and abandoned snapshots", () => {
  const c = context();
  c.kind = "contest";
  const [hall, barracks, storage] = start.buildings;
  c.buildings = [
    { ...hall, status: "damaged" },
    { ...barracks, status: "ruined" },
    { ...storage, type: "workshop", level: 2, cell: [12, 3] },
    { ...storage, id: uuid(), stored: true },
  ];
  const r = { practice: false } as Input;
  const begin = () => transition("attempt-start", r, c).game;
  c.contestState = "scheduled";
  rejects("CONTEST_NOT_OPEN", begin);
  c.contestState = "open";
  const contest = begin();
  equal(contest.mode, "contest");
  equal(contest.battle.buildings, c.buildings.slice(0, 3));
  equal(contest.battle.workshopPct, 30);
  equal(contest.battle.baseHp, Math.floor(bundle.combat.baseHp / 2));
  equal(contest.battle.structures[0].ruinedAtAttemptStart, true);
  equal(contest.battle.structures[1].column, 12);
  c.buildings[2].status = "ruined";
  equal(begin().battle.workshopPct, 0);
  c.contestState = "finalized";
  c.played = true;
  rejects("CONTEST_ALREADY_PLAYED", begin);
  c.played = false;
  c.buildings = start.buildings as Building[];
  equal(begin().mode, "makeup");
  c.kind = "mission";
  c.first = [{
    studentId: c.studentId,
    condition: "learning",
    rewardScopeId: c.rewardScopeId,
    attemptId: uuid(),
  }];
  r.practice = true;
  const first = begin();
  equal(first.mode, "practice");
  c.requirements[0].last = first.list[0].primary.questionVersionId;
  equal(
    begin().list[0].primary.questionVersionId,
    c.requirements[0].questions[2].questionVersionId,
  );
  c.game = contest as Game;
  c.status = "locked";
  rejects("CONTEST_CLOSED", () => transition("answer-submit", r, c));
  c.status = "abandoned";
  const state = transition("get-attempt-state", r, c).response as {
    state: string;
    reinforcement: number;
  };
  equal(state.state, "abandoned");
  equal(state.reinforcement, 0);
});
