import { Failure, snapshot } from "./combat.ts";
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
function sqlFixture(file: string, tag: string) {
  const sql = Deno.readTextFileSync(new URL("../../" + file, import.meta.url));
  return JSON.parse(sql.split("$" + tag + "$")[1]);
}

Deno.test("pgTAP runs the repository costs and contest vectors", () => {
  for (const [file, tag] of [["island", "costs"], ["contest", "contest"]]) {
    equal(
      sqlFixture("tests/" + file + ".sql", tag),
      read("test-vectors/" + tag),
      "Run python backend/sync-test-vectors.py for " + tag,
    );
  }
  // The two damage steps stand in for attempt-finish in pgTAP.
  const buildings = config.island.starting.map(({ type, level }) => ({
    id: type,
    type,
    level,
    paidValue: undefined as number | undefined,
  }));
  const quotes = [];
  for (const { command: c, expected: e } of read("test-vectors/costs").steps) {
    if (e.error) continue;
    if (c.kind === "build") {
      buildings.push({ id: c.id, type: c.type, level: 1, paidValue: e.cost });
    } else if (c.kind === "upgrade") {
      const b = buildings.find((b) => b.id === c.buildingId)!;
      b.level++;
      b.paidValue = (b.paidValue ?? 0) + e.cost;
    } else if (c.kind === "damage") {
      quotes.push(repair(buildings, c.lowestHp).filter((r) => r.cost));
    }
  }
  equal(quotes, [
    [{ structureId: "barracks", status: "damaged", cost: 2 }, {
      structureId: "workshop",
      status: "ruined",
      cost: 18,
    }],
    [{ structureId: "town_hall", status: "ruined", cost: 18 }],
  ]);
});

Deno.test("SQL catalog and standard blocked cells match deployed config", () => {
  const { blocked, blockedWords, ...catalog } = sqlFixture(
    "migrations/20261218001600_island_group_b.sql",
    "catalog",
  );
  equal(catalog, config.island);
  const words = Deno.readTextFileSync(
    new URL(
      "../../../../content/config/name-blocklist.txt",
      import.meta.url,
    ),
  )
    .split(/\r?\n/).map((w) => w.trim()).filter((w) => w && !w.startsWith("#"));
  equal(blockedWords, words);
  const layout = config.combat.layouts.find((l) => l.id === "standard")!;
  const { cols, rows, cellMm } = catalog.grid;
  const mask = new Set(layout.wallCells.map(String));
  for (const gate of layout.structures.filter((s) => s.type === "gate")) {
    mask.add(String(gate.cell));
  }
  for (const slot of layout.slots) {
    mask.add(String(slot.posMm.map((n) => Math.floor(n / cellMm))));
  }
  const path = layout.pathWaypointsMm;
  for (let x = 0; x < cols; x++) {
    for (let y = 0; y < rows; y++) {
      for (let i = 1; i < path.length; i++) {
        const [a, b] = path[i - 1];
        const dx = path[i][0] - a, dy = path[i][1] - b;
        const u = (x + 0.5) * cellMm - a, v = (y + 0.5) * cellMm - b;
        const t = Math.max(
          0,
          Math.min(1, (u * dx + v * dy) / (dx * dx + dy * dy)),
        );
        if (Math.hypot(u - t * dx, v - t * dy) <= layout.pathCorridorMm / 2) {
          mask.add(String([x, y]));
          break;
        }
      }
    }
  }
  equal(blocked.map(String).sort(), [...mask].sort());
});
Deno.test("battle uses catalog footprints and combat HP at every buildable level", () => {
  const hall = {
    id: "hall",
    type: "town_hall",
    level: 2,
    cell: [21, 6],
    rotation: 0,
    status: "intact",
    stored: false,
    repairCost: 0,
  };
  for (const { type, levels, footprint } of config.island.catalog) {
    if (type === "town_hall") continue;
    const hp = config.combat.structures.find((s) => s.id === type)!.hpByLevel;
    for (const { level } of levels) {
      const building = {
        ...hall,
        id: type,
        type,
        level,
        cell: [8, 1],
        rotation: 1,
      };
      const battle = snapshot([hall, building], false);
      const { width, height } = battle.structures[0];
      equal([width, height], [...footprint].reverse(), type);
      if (!(hp[level - 1] > 0)) throw Error("Missing HP for " + type);
      equal(battle.hp[type], hp[level - 1], type);
    }
  }
});
Deno.test("combat reserves every entrance and rally across the full footprint", () => {
  const layout = config.combat.layouts[0];
  const hall = {
    id: "hall",
    type: "town_hall",
    level: 1,
    cell: layout.townHallCell,
    rotation: 0,
    status: "intact",
    stored: false,
    repairCost: 0,
  };
  for (const { cell } of [...layout.spawnPoints, ...layout.rallyPoints]) {
    const dock = {
      ...hall,
      id: "dock",
      type: "dock",
      cell: [Math.max(0, cell[0] - 1), cell[1]],
    };
    try {
      snapshot([hall, dock], false);
      throw Error("Accepted reserved cell " + cell);
    } catch (error) {
      if (!(error instanceof Failure)) throw error;
      equal(error.message, "INVALID_PLACEMENT");
      equal(error.details.reason, "blocked_cell");
    }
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
