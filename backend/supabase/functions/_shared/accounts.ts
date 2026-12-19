import { fail, invalid, object } from "./combat.ts";
import {
  errorResponse,
  id,
  pinPassword,
  type Services,
  supabase,
  v4,
  version,
} from "./http.ts";

type Operation =
  | "accounts-create"
  | "accounts-reset-pin"
  | "accounts-set-status";
type Plan = { studentId: string; username: string; email: string };
type Result = {
  error?: string;
  response?: object;
  nonce?: string;
  expired?: string;
  accounts?: Plan[];
  cleanup?: string[];
};
export interface AccountServices
  extends Pick<Services, "minimum" | "identify"> {
  command(args: object): Promise<Result>;
  create(account: Plan, pin: string): Promise<void>;
  update(
    studentId: string,
    nonce: string,
    change: { pin: string } | { status: string },
  ): Promise<void>;
  remove(studentId: string): Promise<void>;
}

function services(): AccountServices {
  const api = supabase();
  const base = Deno.env.get("SUPABASE_URL")!,
    key = Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!;
  async function admin(method: string, path: string, body?: object) {
    const res = await fetch(base + "/auth/v1/admin/users" + path, {
      method,
      headers: {
        apikey: key,
        Authorization: "Bearer " + key,
        "Content-Type": "application/json",
      },
      body: body && JSON.stringify(body),
    });
    if (method === "DELETE" && res.status === 404) return;
    if (!res.ok) {
      const error = await res.json().catch(() => null);
      const code = error?.error_code ?? error?.code;
      if (
        method === "POST" &&
        ["email_exists", "user_already_exists"].includes(code)
      ) fail("USERNAME_TAKEN");
      fail("INTERNAL");
    }
    if (method !== "DELETE") return await res.json();
  }
  return {
    ...api,
    command: (args) => api.rpc("account_command", args),
    async create(a, pin) {
      const user = await admin("POST", "", {
        id: a.studentId,
        email: a.email,
        email_confirm: true,
        password: pinPassword(pin, base),
      });
      if (user.id !== a.studentId) {
        if (id.test(user.id)) await admin("DELETE", "/" + user.id);
        fail("INTERNAL");
      }
    },
    async update(studentId, nonce, change) {
      // The Auth transaction consumes this server-only marker in a database trigger.
      await admin("PUT", "/" + studentId, {
        app_metadata: { dtt_account_command: nonce },
        ...("pin" in change
          ? { password: pinPassword(change.pin, base) }
          : { ban_duration: change.status === "locked" ? "876000h" : "none" }),
      });
    },
    async remove(studentId) {
      await admin("DELETE", "/" + studentId);
    },
  };
}

export function weakPin(pin: string) {
  return /^(\d{1,3})\1+$/.test(pin) || "0123456789012345".includes(pin) ||
    "9876543210987654".includes(pin) || new Set(pin).size < 3;
}
export function newPin() {
  for (;;) {
    const n = crypto.getRandomValues(new Uint32Array(1))[0];
    if (n >= 4294000000) continue;
    const pin = String(n % 1000000).padStart(6, "0");
    if (!weakPin(pin)) return pin;
  }
}
function student(value: unknown) {
  if (!object(value) || typeof value.displayName !== "string") {
    invalid("students");
  }
  const displayName = value.displayName.trim().normalize();
  if (
    [...displayName].length < 2 || [...displayName].length > 40 ||
    /\p{Cc}/u.test(displayName)
  ) invalid("displayName");
  if (value.username !== undefined) {
    if (typeof value.username !== "string") invalid("username");
    const username = value.username.trim().toLowerCase();
    if (!/^[a-z0-9][a-z0-9._]{2,23}$/.test(username)) invalid("username");
    return { displayName, username };
  }
  const parts =
    displayName.toLowerCase().normalize("NFD").replace(/\p{M}/gu, "")
      .replaceAll("đ", "d")
      .match(/[a-z0-9]+/g) ?? [];
  const name = parts.length > 1
    ? parts.at(-1) + "." + parts[0]
    : parts[0] ?? "hs";
  return { displayName, base: name.slice(0, 20).padEnd(3, "0") };
}
function input(op: Operation, p: Record<string, unknown>) {
  const field = op === "accounts-create" ? "classId" : "studentId";
  if (typeof p[field] !== "string" || !id.test(p[field])) invalid(field);
  const key = p.idempotencyKey === undefined && op === "accounts-set-status"
    ? crypto.randomUUID()
    : p.idempotencyKey;
  if (typeof key !== "string" || !v4.test(key)) invalid("idempotencyKey");
  const common = { idempotencyKey: key.toLowerCase() };
  if (op === "accounts-create") {
    if (!Array.isArray(p.students) || !p.students.length) invalid("students");
    if (p.students.length > 16) fail("REGION_FULL");
    return {
      ...common,
      classId: p[field].toLowerCase(),
      students: p.students.map(student),
    };
  }
  const studentId = p[field].toLowerCase();
  if (op === "accounts-reset-pin") return { ...common, studentId };
  if (p.status !== "active" && p.status !== "locked") invalid("status");
  return { ...common, studentId, status: p.status };
}

async function execute(
  op: Operation,
  user: string,
  p: ReturnType<typeof input>,
  api: AccountServices,
) {
  const command = async (phase: string, nonce?: string) => {
    const r = await api.command({
      p_user: user,
      p_endpoint: op,
      p,
      p_phase: phase,
      p_nonce: nonce,
    });
    if (r.error) {
      fail(r.error, r.error === "RATE_LIMITED" ? { retryAfterSeconds: 1 } : {});
    }
    return r;
  };
  async function abort(marker: string) {
    const stopped = await command("abort", marker);
    const cleanup = await Promise.allSettled(
      (stopped.cleanup ?? []).map((id) => api.remove(id)),
    );
    if (cleanup.some((r) => r.status === "rejected")) fail("INTERNAL");
    if (cleanup.length) {
      const confirmed = await command("abort", marker);
      if (confirmed.cleanup?.length) fail("INTERNAL");
      return confirmed.response;
    }
    return stopped.response;
  }
  let plan = await command("prepare");
  if (plan.expired) {
    const response = await abort(plan.expired);
    if (response) return response;
    plan = await command("prepare");
  }
  if (plan.response) return plan.response;
  const nonce = plan.nonce ?? fail("INTERNAL");
  try {
    if (plan.accounts) {
      const result = [];
      for (const a of plan.accounts) {
        const pin = newPin();
        await api.create(a, pin);
        result.push({ studentId: a.studentId, username: a.username, pin });
      }
      await command("finish", nonce);
      return result;
    }
    if (!("studentId" in p)) fail("INTERNAL");
    const change = "status" in p ? { status: p.status } : { pin: newPin() };
    await api.update(p.studentId, nonce, change);
    return change;
  } catch (e) {
    // Resolve an ambiguous timeout before deleting anything. A committed batch wins.
    const response = await abort(nonce);
    if (response) return response;
    throw e;
  }
}

const headers = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Headers":
    "authorization, apikey, content-type, x-client-info, x-dtt-client",
  "Access-Control-Allow-Methods": "POST, OPTIONS",
  "Cache-Control": "no-store",
};
export function accountHandler(op: Operation, api = services()) {
  return async (req: Request) => {
    if (req.method === "OPTIONS") {
      return new Response(null, { status: 204, headers });
    }
    try {
      if (req.method !== "POST") invalid("method");
      const token = req.headers.get("authorization");
      if (!token || !/^Bearer \S+$/i.test(token)) fail("UNAUTHENTICATED");
      const user = await api.identify(token);
      version(
        req.headers.get("x-dtt-client")?.match(/^web\/(.+)$/)?.[1],
        await api.minimum(),
      );
      const p = await req.json().catch(() => invalid("body"));
      if (!object(p)) invalid("body");
      return Response.json(await execute(op, user, input(op, p), api), {
        headers,
      });
    } catch (e) {
      const res = errorResponse(e);
      return new Response(res.body, {
        status: res.status,
        headers: { ...headers, "Content-Type": "application/json" },
      });
    }
  };
}
