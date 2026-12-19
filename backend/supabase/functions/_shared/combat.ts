import {
  combat,
  type Counts,
  type Funds,
  island,
  maxHp,
  reservedCombatCell,
  type Structure,
} from "./rules.ts";
export class Failure extends Error {
  details: Record<string, unknown>;
  constructor(code: string, details: Record<string, unknown> = {}) {
    super(code);
    this.details = details;
  }
}
export function fail(code: string, details?: Record<string, unknown>): never {
  throw new Failure(code, details);
}
export function invalid(field: string): never {
  return fail("VALIDATION_FAILED", { fields: [field] });
}
export const object = (x: unknown): x is Record<string, unknown> =>
  !!x && typeof x === "object" && !Array.isArray(x);
const integer = (x: unknown): x is number =>
  typeof x === "number" && Number.isInteger(x) && x >= 0 && x <= 2147483647;
const layout = combat.layouts[0];
export type Building = Structure & {
  cell: number[];
  rotation: number;
  status: string;
  repairCost: number;
  stored: boolean;
};
export function snapshot(real: Building[], contest: boolean) {
  const buildings: Building[] = contest
    ? layout.structures.filter((s) => s.type !== "gate" && s.type !== "wall")
      .map(({ id, type, level, cell }) => ({
        id,
        type,
        level,
        cell,
        rotation: 0,
        stored: false,
        status: "intact",
        repairCost: 0,
      }))
    : real.filter((b) => !b.stored);
  const occupied = new Set<string>();
  const placements = buildings.map((b) => {
    const [column, row] = b.cell;
    const footprint = contest
      ? layout.structures.find((s) => s.id === b.id)!.footprint
      : island.catalog.find((s) => s.type === b.type)!.footprint;
    const [width, height] = b.rotation % 2
      ? [...footprint].reverse()
      : footprint;
    const ruinedAtAttemptStart = b.status === "ruined";
    const startingHp = Math.max(
      1,
      Math.floor(
        maxHp(b) / (ruinedAtAttemptStart ? 4 : b.status === "damaged" ? 2 : 1),
      ),
    );
    if (b.type !== "town_hall") {
      for (let x = column; x < column + width; x++) {
        for (let y = row; y < row + height; y++) {
          if (reservedCombatCell(x, y)) {
            fail("INVALID_PLACEMENT", { reason: "blocked_cell" });
          }
          occupied.add([x, y].join());
        }
      }
    }
    return {
      id: b.id,
      type: b.type,
      level: b.level,
      column,
      row,
      width,
      height,
      startingHp,
      ruinedAtAttemptStart,
    };
  });
  const structures = placements.filter((p) => p.type !== "town_hall");
  const hp: Counts = Object.fromEntries(
    structures.map((s) => [s.id, s.startingHp]),
  );
  for (const [x, y] of layout.wallCells) {
    if (!occupied.has([x, y].join())) {
      hp["wall-" + x + "-" + y] = maxHp({ id: "", type: "wall", level: 1 });
    }
  }
  for (const s of layout.structures) {
    if (s.type === "gate" && !occupied.has(s.cell.join())) hp[s.id] = maxHp(s);
  }
  const workshopLevel = contest
    ? 0
    : buildings.find((b) => b.type === "workshop" && b.status !== "ruined")
      ?.level ?? 0;
  const workshopPct = workshopLevel *
    island.catalog.find((s) => s.type === "workshop")!.effect!
      .damagePctPerLevel;
  const baseHp = contest
    ? combat.baseHp
    : placements.find((p) => p.type === "town_hall")?.startingHp ??
      fail("CONFIG_MISMATCH");
  return {
    buildings,
    structures,
    hp,
    workshopLevel,
    workshopPct,
    baseHp,
    towers: {} as Counts,
    robots: {} as Counts,
  };
}
export type Battle = ReturnType<typeof snapshot>;
export type Command = {
  seq: number;
  kind: string;
  slotId: number;
  towerType: string;
  squadId: number;
  squadType: string;
  rallyPointId: number;
};
export function deploy(
  b: Battle,
  f: Funds,
  commands: Command[],
  expectedSeq: number,
) {
  if (!Array.isArray(commands)) invalid("commands");
  const level = b.buildings.find((x) => x.type === "barracks")?.level ?? 1;
  const limit = combat.squads.maxByBarracksLevel[level - 1];
  return commands.map((c) => {
    if (!object(c)) invalid("commands");
    if (c.seq !== expectedSeq) fail("SEQ_GAP", { expectedSeq });
    expectedSeq++;
    let cost = 0;
    function fields(...keys: string[]) {
      if (Object.keys(c).some((k) => !["kind", "seq", ...keys].includes(k))) {
        invalid("commands");
      }
    }
    switch (c.kind) {
      case "placeTower": {
        fields("slotId", "towerType");
        if (!layout.slots.some((x) => x.id === c.slotId)) fail("UNKNOWN_SLOT");
        if (b.towers[c.slotId]) fail("OCCUPIED_SLOT");
        cost = combat.towers.find((x) => x.id === c.towerType)?.cost ??
          fail("UNKNOWN_TOWER_TYPE");
        b.towers[c.slotId] = 1;
        break;
      }
      case "upgradeTower": {
        fields("slotId");
        if (!integer(c.slotId) || !b.towers[c.slotId]) fail("MISSING_TOWER");
        if (b.towers[c.slotId] >= combat.upgrade.maxLevel) {
          fail("TOWER_LEVEL_LIMIT");
        }
        cost = combat.upgrade.cost;
        b.towers[c.slotId]++;
        break;
      }
      case "buySquad": {
        fields("squadId", "squadType");
        if (
          !integer(c.squadId) || !c.squadId ||
          Object.hasOwn(b.robots, c.squadId)
        ) fail("INVALID_SQUAD_ID");
        if (Object.values(b.robots).filter((n) => n > 0).length >= limit) {
          fail("SQUAD_LIMIT");
        }
        const type = combat.squads.types.find((x) => x.id === c.squadType) ??
          fail("UNKNOWN_SQUAD_TYPE");
        cost = type.cost;
        b.robots[c.squadId] = type.robotCount;
        break;
      }
      case "setRally":
        fields("squadId", "rallyPointId");
        if (!integer(c.squadId) || !Object.hasOwn(b.robots, c.squadId)) {
          fail("UNKNOWN_SQUAD");
        }
        if (!layout.rallyPoints.some((x) => x.id === c.rallyPointId)) {
          fail("UNKNOWN_RALLY_POINT");
        }
        break;
      default:
        fail("UNKNOWN_COMMAND");
    }
    if (cost && !f.spend(cost)) fail("INSUFFICIENT_REINFORCEMENT");
    return { ...c, cost };
  });
}
export type Report = {
  wave: number;
  townHallHpAfter: number;
  enemyKillsByType: Counts;
  robotsAliveBySquad: Counts;
  lowestStructureHp: Counts;
  ticks: number;
  simHash: string;
  won?: boolean;
};
export function checkpoint(b: Battle, r: Report, before: number) {
  const reject = (rule: string) => fail("IMPLAUSIBLE_RESULT", { rule });
  const check = (rule: string, map: Counts, max: Counts) => {
    if (
      !object(map) || Object.keys(map).length !== Object.keys(max).length ||
      Object.entries(max).some(([k, n]) =>
        !Object.hasOwn(map, k) || !integer(map[k]) || map[k] > n
      )
    ) reject(rule);
  };
  if (
    !integer(r.townHallHpAfter) || r.townHallHpAfter > before ||
    r.won === true && !r.townHallHpAfter
  ) reject("townHallHpAfter");
  if (!integer(r.ticks) || !r.ticks) reject("ticks");
  if (typeof r.simHash !== "string" || !/^[a-f0-9]{64}$/.test(r.simHash)) {
    reject("simHash");
  }
  const sequence = combat.waves[r.wave - 1].sequence;
  check(
    "enemyKillsByType",
    r.enemyKillsByType,
    Object.fromEntries(
      combat.enemies.map((x) => [x.id, sequence.split(x.code).length - 1]),
    ),
  );
  check("robotsAliveBySquad", r.robotsAliveBySquad, b.robots);
  check("lowestStructureHp", r.lowestStructureHp, b.hp);
  for (const gate of layout.structures.filter((s) => s.type === "gate")) {
    if (r.lowestStructureHp[gate.id] !== b.hp[gate.id]) reject("gate");
  }
  b.robots = r.robotsAliveBySquad;
  b.hp = r.lowestStructureHp;
  return b.structures.every((s) => b.hp[s.id] === maxHp(s));
}
