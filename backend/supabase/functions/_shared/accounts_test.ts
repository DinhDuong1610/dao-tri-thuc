import {
  accountHandler,
  type AccountServices,
  newPin,
  weakPin,
} from "./accounts.ts";
import { fail } from "./combat.ts";

function assert(value: unknown): asserts value {
  if (!value) throw Error("account assertion failed");
}
const classId = crypto.randomUUID(),
  studentId = crypto.randomUUID(),
  idempotencyKey = crypto.randomUUID();
const students = [{ displayName: "Đặng Quốc Bảo" }, {
  displayName: "Lê Na",
  username: "Na.Le",
}];
const batch = { classId, students, idempotencyKey };
const target = { studentId, idempotencyKey };
const accounts = ["bao.dang", "na.le"].map((username) => ({
  studentId: crypto.randomUUID(),
  email: username + "@cls.dtt.invalid",
  username,
}));
function fixture() {
  const created: string[] = [], removed: string[] = [], changes: object[] = [];
  let response: object | undefined;
  const api: AccountServices = {
    identify: (token) =>
      Promise.resolve(
        token === "Bearer valid" ? classId : fail("UNAUTHENTICATED"),
      ),
    minimum: () => Promise.resolve("0.1.0"),
    command: (args) => {
      const { p_endpoint, p_phase, p } = args as {
        p_endpoint: string;
        p_phase: string;
        p: typeof batch & { students: { base?: string; username?: string }[] };
      };
      if (response) return Promise.resolve({ response });
      if (p_phase === "abort") {
        return Promise.resolve({
          cleanup: created.filter((id) => !removed.includes(id)),
        });
      }
      if (p_phase === "finish") {
        response = accounts.map(({ username, studentId }) => ({
          username,
          studentId,
          pin: null,
          alreadyCreated: true,
        }));
        return Promise.resolve({ response });
      }
      if (p_endpoint === "accounts-create") {
        assert(
          p.students[0].base === "bao.dang" &&
            p.students[1].username === "na.le",
        );
        return Promise.resolve({ nonce: idempotencyKey, accounts });
      }
      return Promise.resolve({ nonce: idempotencyKey });
    },
    create: (a, pin) => {
      assert(/^\d{6}$/.test(pin) && !weakPin(pin));
      created.push(a.studentId);
      return Promise.resolve();
    },
    update: (id, nonce, change) => {
      assert(id === studentId && nonce === idempotencyKey);
      changes.push(change);
      response = "pin" in change ? { pin: null, alreadyCreated: true } : change;
      return Promise.resolve();
    },
    remove: (id) => {
      removed.push(id);
      return Promise.resolve();
    },
  };
  async function call(
    op: Parameters<typeof accountHandler>[0],
    body: object,
    token = "Bearer valid",
  ) {
    const res = await accountHandler(op, api)(
      new Request("http://localhost/", {
        method: "POST",
        headers: { authorization: token, "x-dtt-client": "web/0.1.0" },
        body: JSON.stringify(body),
      }),
    );
    assert(res.headers.get("cache-control") === "no-store");
    return { status: res.status, data: await res.json() };
  }
  return { api, created, removed, changes, call };
}

Deno.test("accounts: JWT, ownership, capacity, duplicate and key errors precede Auth", async () => {
  const { api, call, created, changes } = fixture();
  for (const token of ["", "Bearer invalid"]) {
    assert((await call("accounts-create", batch, token)).status === 401);
  }
  assert(
    (await call("accounts-create", {
      ...batch,
      students: Array(17).fill(students[0]),
    })).data.error.code === "REGION_FULL",
  );
  assert(
    (await call("accounts-set-status", { ...target, status: "other" }))
      .status === 400,
  );
  assert((await call("accounts-reset-pin", { studentId })).status === 400);
  for (
    const error of [
      "FORBIDDEN",
      "USERNAME_TAKEN",
      "REGION_FULL",
      "IDEMPOTENCY_MISMATCH",
    ]
  ) {
    api.command = () => Promise.resolve({ error });
    const res = await call("accounts-create", batch);
    assert(
      res.status === (error === "FORBIDDEN" ? 403 : 409) &&
        res.data.error.code === error,
    );
  }
  api.command = () => Promise.resolve({ error: "FORBIDDEN" });
  assert((await call("accounts-reset-pin", target)).status === 403);
  assert(
    (await call("accounts-set-status", { ...target, status: "locked" }))
      .status === 403,
  );
  assert(!created.length && !changes.length);
});

Deno.test("accounts: create preserves order and never replays credentials", async () => {
  const { call, created } = fixture();
  const first = await call("accounts-create", batch),
    second = await call("accounts-create", batch);
  assert(first.status === 200 && second.status === 200 && created.length === 2);
  accounts.forEach((a, i) => {
    assert(
      first.data[i].studentId === a.studentId &&
        first.data[i].username === a.username,
    );
    assert(first.data[i].pin && !first.data[i].email);
    assert(
      second.data[i].studentId === a.studentId && second.data[i].pin === null &&
        second.data[i].alreadyCreated,
    );
  });
});

Deno.test("accounts: failed Auth or database writes compensate only created users", async () => {
  for (const phase of ["create", "finish"]) {
    const { api, call, created, removed } = fixture();
    const { create, command } = api;
    api.create = (a, pin) => {
      if (phase === "create" && created.length) throw Error("private failure");
      return create(a, pin);
    };
    api.command = (args) =>
      phase === "finish" && (args as { p_phase: string }).p_phase === "finish"
        ? Promise.resolve({ error: "USERNAME_TAKEN" })
        : command(args);
    const result = await call("accounts-create", batch);
    assert(
      result.status === (phase === "create" ? 500 : 409) &&
        !JSON.stringify(result).includes("private failure"),
    );
    assert(
      created.length === (phase === "create" ? 1 : 2) &&
        created.join() === removed.join(),
    );
  }
});

Deno.test("accounts: lost commit response preserves committed users", async () => {
  const { api, call, removed } = fixture();
  const command = api.command;
  api.command = async (args) => {
    const result = await command(args);
    if ((args as { p_phase: string }).p_phase === "finish") throw Error();
    return result;
  };
  const res = await call("accounts-create", batch);
  assert(res.status === 200 && res.data[0].pin === null && !removed.length);
});

Deno.test("accounts: one reset, status lock and unlock", async () => {
  const { call, changes } = fixture();
  const first = await call("accounts-reset-pin", target),
    second = await call("accounts-reset-pin", target);
  assert(
    /^\d{6}$/.test(first.data.pin) && second.data.pin === null &&
      second.data.alreadyCreated && changes.length === 1,
  );
  for (const status of ["locked", "active"]) {
    const f = fixture();
    assert(
      (await f.call("accounts-set-status", { studentId, status })).data
            .status === status && f.changes.length === 1,
    );
  }
});

Deno.test("accounts: reject predictable PINs", () => {
  for (
    const pin of [
      "0000",
      "1234",
      "111111",
      "121212",
      "123123",
      "123456",
      "654321",
      "890123",
    ]
  ) assert(weakPin(pin));
  for (let i = 0; i < 1000; i++) {
    const pin = newPin();
    assert(/^\d{6}$/.test(pin) && !weakPin(pin));
  }
});
