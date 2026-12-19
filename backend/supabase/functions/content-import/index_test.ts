import { handle } from "./index.ts";

const demo = JSON.parse(Deno.readTextFileSync(
  new URL(
    "../../../../content/examples/sets/demo-python-operators.json",
    import.meta.url,
  ),
));

function request(file: unknown) {
  return new Request("https://example.invalid", {
    method: "POST",
    headers: { authorization: "Bearer test", "x-dtt-client": "web/0.1.0" },
    body: JSON.stringify({ file, idempotencyKey: crypto.randomUUID() }),
  });
}
Deno.test("content-import validates JSON and binds the user to the immutable version", async () => {
  const hashes: string[] = [];
  const mock = (async (url, init) => {
    if (String(url).endsWith("/user")) return Response.json({ id: "owner" });
    if (String(url).endsWith("/get_app_config")) {
      return Response.json({ minClientVersion: "0.1.0" });
    }
    const { p_user, p } = await new Response(init?.body).json();
    if (p_user !== "owner" || p.file.status !== "synthetic") {
      throw Error("unexpected request");
    }
    hashes.push(p.digest);
    return hashes.length === 1
      ? Response.json({ warnings: ["SYNTHETIC_SET"] })
      : Response.json({ code: "P0001", message: "VERSION_CONFLICT" }, {
        status: 400,
      });
  }) as typeof fetch;
  const run = (file: unknown) =>
    handle(request(file), "https://example.invalid", "test", mock);
  if ((await (await run(demo)).json()).warnings[0] !== "SYNTHETIC_SET") {
    throw Error("warning");
  }
  const conflict = await run({ ...demo, title: "Changed" });
  if (
    conflict.status !== 409 ||
    (await conflict.json()).error.code !== "VERSION_CONFLICT"
  ) throw Error("conflict");
  if (
    (await (await run({ ...demo, status: "draft" })).json()).error.code !==
      "NOT_APPROVED"
  ) throw Error("approval");
  if (
    (await (await run({ ...demo, passThreshold: 0 })).json()).error.code !==
      "CONTENT_INVALID"
  ) throw Error("invalid");
  if (hashes.length !== 2 || hashes[0] === hashes[1]) throw Error("digest");
});
