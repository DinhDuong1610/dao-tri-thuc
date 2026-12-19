const functions = new URL("../", import.meta.url);
const backend = new URL("../../", functions);
const repo = new URL("../", backend);
const mirror = new URL("_shared/content/", functions);
const header =
  "// GENERATED from web/src/content — do not edit; run tools/backend/sync-content-validator.py\n";

function* modules(source: string) {
  const pattern = /\b(?:from\s*|import\s*(?:\(\s*)?)['"`]([^'"`\n]+)['"`]/g;
  for (const match of source.matchAll(pattern)) yield match[1];
}

Deno.test("content-import bundle matches the web validator and JSON dependencies", () => {
  const seen = new Set<string>();
  function compare(source: URL) {
    if (seen.has(source.href)) return;
    seen.add(source.href);
    const path = source.href.slice(repo.href.length);
    if (
      !source.href.startsWith(repo.href) ||
      !(path.startsWith("web/src/content/") && path.endsWith(".ts") ||
        path === "content/schema/question-set.schema.json" ||
        path === "content/config/learning.json")
    ) throw Error(`Unexpected validator dependency: ${source}`);
    const original = Deno.readTextFileSync(source).replaceAll("\r\n", "\n");
    const ts = path.endsWith(".ts");
    const copy = new URL(path, mirror);
    if (Deno.readTextFileSync(copy) !== (ts ? header : "") + original) {
      throw Error(
        `Stale ${copy}: run python tools/backend/sync-content-validator.py`,
      );
    }
    if (ts) {
      for (const specifier of modules(original)) {
        compare(new URL(specifier, source));
      }
    }
  }
  compare(new URL("web/src/content/validate.ts", repo));
  compare(new URL("web/src/content/canonical.ts", repo));
});

Deno.test("function imports stay inside backend", () => {
  function scan(dir: URL) {
    for (const entry of Deno.readDirSync(dir)) {
      if (entry.isDirectory) {
        scan(new URL(entry.name + "/", dir));
      } else if (/\.[cm]?[jt]sx?$/.test(entry.name)) {
        const file = new URL(entry.name, dir);
        for (const specifier of modules(Deno.readTextFileSync(file))) {
          const target = new URL(specifier, file);
          if (
            target.protocol === "file:" && !target.href.startsWith(backend.href)
          ) {
            throw Error(`${file} imports outside backend: ${specifier}`);
          }
        }
      }
    }
  }
  scan(functions);
});
