import { handler } from "../_shared/http.ts";

Deno.serve(handler("attempt-start"));
