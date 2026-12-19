import { validateQuestionSet } from "../_shared/content/web/src/content/validate.ts";
import { canonicalJson } from "../_shared/content/web/src/content/canonical.ts";

const headers = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Headers":
    "authorization, apikey, content-type, x-client-info, x-dtt-client",
  "Access-Control-Allow-Methods": "POST, OPTIONS",
};
function error(code: string, status: number, details = {}) {
  return Response.json({
    error: { code, message: "Không thể nhập bộ đề.", details },
  }, { headers, status });
}

export async function handle(
  req: Request,
  url: string,
  service: string,
  call = fetch,
) {
  if (req.method === "OPTIONS") return new Response(null, { headers });
  if (req.method !== "POST") return error("VALIDATION_FAILED", 400);
  const authorization = req.headers.get("authorization");
  if (!authorization?.match(/^Bearer \S+$/i)) {
    return error("UNAUTHENTICATED", 401);
  }
  try {
    const auth = await call(url + "/auth/v1/user", {
      headers: { apikey: service, authorization },
    });
    if (!auth.ok) {
      return auth.status >= 500
        ? error("INTERNAL", 500)
        : error("UNAUTHENTICATED", 401);
    }
    const { id } = await auth.json();
    if (!id) return error("UNAUTHENTICATED", 401);
    const rpc = (name: string, body: object) =>
      call(url + "/rest/v1/rpc/" + name, {
        method: "POST",
        headers: {
          apikey: service,
          authorization: name === "teacher_import"
            ? "Bearer " + service
            : authorization,
          "Content-Type": "application/json",
        },
        body: JSON.stringify(body),
      });
    const version = req.headers.get("x-dtt-client")?.match(
      /^web\/(\d+\.\d+\.\d+)$/,
    )?.[1];
    if (!version) return error("VALIDATION_FAILED", 400);
    const config = await rpc("get_app_config", {});
    if (!config.ok) return error("INTERNAL", 500);
    const min = (await config.json()).minClientVersion.split(".").map(Number);
    const parts = version.split(".").map(Number);
    const diff = parts.findIndex((n, i) => n !== min[i]);
    if (diff >= 0 && parts[diff] < min[diff]) {
      return error("CLIENT_OUTDATED", 426);
    }
    const body = await req.json().catch(() => null);
    if (typeof body?.idempotencyKey !== "string") {
      return error("VALIDATION_FAILED", 400);
    }
    const { file, idempotencyKey } = body;
    if (
      file?.status === "draft" ||
      (file?.status === "approved" && !file.approval)
    ) {
      return error("NOT_APPROVED", 400);
    }
    const issues = validateQuestionSet(file);
    if (issues.length) {
      return error("CONTENT_INVALID", 400, {
        errors: issues.map(({ path, code }) => ({ path, code })),
      });
    }
    const hash = await crypto.subtle.digest(
      "SHA-256",
      new TextEncoder().encode(canonicalJson(file)),
    );
    const digest = Array.from(
      new Uint8Array(hash),
      (b) => b.toString(16).padStart(2, "0"),
    ).join("");
    const response = await rpc("teacher_import", {
      p_user: id,
      p: { file, digest, idempotencyKey },
    });
    const result = await response.json();
    if (response.ok) return Response.json(result, { headers });
    const statuses: Record<string, number> = {
      VERSION_CONFLICT: 409,
      IDEMPOTENCY_MISMATCH: 409,
      FORBIDDEN: 403,
      VALIDATION_FAILED: 400,
      NOT_APPROVED: 400,
    };
    if (result.code === "P0001" && Object.hasOwn(statuses, result.message)) {
      return error(result.message, statuses[result.message]);
    }
    return error("INTERNAL", 500);
  } catch {
    return error("INTERNAL", 500);
  }
}

if (import.meta.main) {
  Deno.serve((req) =>
    handle(
      req,
      Deno.env.get("SUPABASE_URL")!,
      Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!,
    )
  );
}
