import { fail, Failure, invalid, object } from "./combat.ts";
import { type Context, type Input, transition } from "./game.ts";

const status: Record<string, number> = {
  UNAUTHENTICATED: 401,
  INVALID_CREDENTIALS: 401,
  FORBIDDEN: 403,
  NOT_FOUND: 404,
  VALIDATION_FAILED: 400,
  IMPLAUSIBLE_RESULT: 400,
  CLIENT_OUTDATED: 426,
  ACCOUNT_LOCKED: 423,
  RATE_LIMITED: 429,
  INTERNAL: 500,
};
export const id =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
export const v4 =
  /^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;
export function version(value: unknown, min: string) {
  if (typeof value !== "string" || !/^\d+\.\d+\.\d+$/.test(value)) {
    invalid("clientVersion");
  }
  const parts = value.split(".").map(Number),
    required = min.split(".").map(Number);
  for (let i = 0; i < 3; i++) {
    if (parts[i] < required[i]) fail("CLIENT_OUTDATED");
    if (parts[i] > required[i]) return;
  }
}
type RpcResponse = {
  error?: string;
  retryAfterSeconds?: number;
  profile?: { email: string; id: string };
  lease?: string;
  serverTime?: string;
  context?: Context;
  response?: object;
  version?: string;
};
export interface Services {
  minimum(): Promise<string>;
  rpc(name: string, params: object): Promise<RpcResponse>;
  identify(token: string): Promise<string>;
  password(
    email: string,
    pin: string,
  ): Promise<
    {
      user: { id: string };
      access_token: string;
      refresh_token: string;
      expires_at: number;
    } | null
  >;
}
export function supabase(): Services {
  const base = Deno.env.get("SUPABASE_URL")!,
    service = Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!,
    anon = Deno.env.get("SUPABASE_ANON_KEY")!;
  const call = (path: string, key: string, token: string, body?: object) =>
    fetch(base + path, {
      method: body ? "POST" : "GET",
      headers: {
        apikey: key,
        Authorization: token,
        "Content-Type": "application/json",
      },
      body: body ? JSON.stringify(body) : undefined,
    });
  async function internal(path: string, body?: object) {
    const res = await call(
      "/rest/v1/" + path,
      service,
      "Bearer " + service,
      body,
    );
    if (!res.ok) fail("INTERNAL");
    return res.json();
  }
  return {
    async minimum() {
      return (await internal(
        "app_config?key=eq.min_client_version&select=value",
      ))[0]?.value ?? "0.1.0";
    },
    rpc: (name, params) => internal("rpc/" + name, params),
    async identify(token) {
      const res = await call("/auth/v1/user", anon, token);
      if (!res.ok) fail(res.status >= 500 ? "INTERNAL" : "UNAUTHENTICATED");
      return (await res.json()).id ?? fail("UNAUTHENTICATED");
    },
    async password(email, pin) {
      const res = await call(
        "/auth/v1/token?grant_type=password",
        anon,
        "Bearer " + anon,
        { email, password: pinPassword(pin, base) },
      );
      if (res.status === 400 || res.status === 401) return null;
      if (res.status === 429) fail("RATE_LIMITED", { retryAfterSeconds: 60 });
      if (!res.ok) fail("INTERNAL");
      return res.json();
    },
  };
}
export function pinPassword(pin: string, base: string) {
  const local = ["localhost", "127.0.0.1", "kong", "supabase_kong_dao-tri-thuc"]
    .includes(new URL(base).hostname) && !Deno.env.get("DENO_DEPLOYMENT_ID");
  return pin + (Deno.env.get("DTT_PIN_PEPPER") ||
    (local ? "local-development-only" : fail("INTERNAL")));
}
function checked(x: RpcResponse) {
  if (x.error) {
    fail(
      x.error,
      x.retryAfterSeconds ? { retryAfterSeconds: x.retryAfterSeconds } : {},
    );
  }
  return x;
}
async function login(p: Record<string, unknown>, svc: Services, min: string) {
  version(p.clientVersion, min);
  if (
    typeof p.username !== "string" || !p.username.trim() ||
    p.username.length > 128 || typeof p.pin !== "string" ||
    !/^\d{4,6}$/.test(p.pin)
  ) fail("INVALID_CREDENTIALS");
  const p_name = p.username.trim().toLowerCase().normalize();
  const { profile, lease } = checked(await svc.rpc("game_login", { p_name }));
  const complete = (p_success: boolean | null) =>
    svc.rpc("game_login", { p_name, p_lease: lease, p_success });
  let token;
  try {
    token = await svc.password(
      profile?.email ?? "missing@unknown.dtt.invalid",
      p.pin,
    );
  } catch (e) {
    await complete(null);
    throw e;
  }
  const result = checked(
    await complete(!!profile && !!token && token.user.id === profile.id),
  );
  if (!profile || !token || token.user.id !== profile.id) {
    fail("INVALID_CREDENTIALS");
  }
  const { email: _, ...student } = profile;
  return {
    session: {
      accessToken: token.access_token,
      refreshToken: token.refresh_token,
      expiresAt: new Date(token.expires_at * 1000).toISOString(),
    },
    student,
    minClientVersion: min,
    serverTime: result.serverTime,
  };
}
async function game(
  endpoint: string,
  p: Record<string, unknown>,
  req: Request,
  svc: Services,
) {
  const token = req.headers.get("authorization");
  if (!token || !/^Bearer \S+$/i.test(token)) fail("UNAUTHENTICATED");
  const p_user = await svc.identify(token);
  const read = endpoint === "get-attempt-state";
  const field = endpoint === "attempt-start" ? "assignmentId" : "attemptId";
  if (typeof p[field] !== "string" || !id.test(p[field])) invalid(field);
  if (
    !read &&
    (typeof p.idempotencyKey !== "string" || !v4.test(p.idempotencyKey))
  ) invalid("idempotencyKey");
  if (read && p.idempotencyKey !== undefined) invalid("idempotencyKey");
  if (field === "assignmentId" && typeof p.practice !== "boolean") {
    invalid("practice");
  }
  if (
    endpoint === "answer-submit" &&
    (typeof p.questionVersionId !== "string" || !id.test(p.questionVersionId))
  ) invalid("questionVersionId");
  if (endpoint.startsWith("wave-")) {
    if (typeof p.wave !== "number" || !Number.isInteger(p.wave)) {
      invalid("wave");
    }
  } else if (p.wave !== undefined) invalid("wave");
  const args = { p_user, p_endpoint: endpoint, p };
  for (let retry = 0; retry < 3; retry++) {
    const prepared = checked(await svc.rpc("game_command", args));
    if (prepared.response) return prepared.response;
    const change = transition(endpoint, p as Input, prepared.context!);
    if (read) return change.response;
    const result = await svc.rpc("game_command", {
      ...args,
      p_version: prepared.version,
      p_change: change,
    });
    if (result.error !== "VERSION_CONFLICT") return checked(result).response;
  }
  fail("VERSION_CONFLICT");
}
export function handler(endpoint: string, svc = supabase()) {
  return async (req: Request) => {
    try {
      if (req.method !== "POST") invalid("method");
      const p = await req.json().catch(() => invalid("body"));
      if (!object(p)) invalid("body");
      const min = await svc.minimum();
      const header = req.headers.get("x-dtt-client");
      if (header || endpoint !== "auth-login") {
        version(header?.match(/^(?:game|web)\/(.+)$/)?.[1], min);
      }
      const data = endpoint === "auth-login"
        ? await login(p, svc, min)
        : await game(endpoint, p, req, svc);
      return Response.json(data);
    } catch (e) {
      return errorResponse(e);
    }
  };
}
export function errorResponse(e: unknown) {
  const error = e instanceof Failure ? e : new Failure("INTERNAL");
  const code = error.message;
  return Response.json({
    error: {
      code,
      message: code === "INTERNAL"
        ? "Lỗi máy chủ."
        : "Yêu cầu không được chấp nhận.",
      details: error.details,
    },
  }, { status: status[code] ?? 409 });
}
