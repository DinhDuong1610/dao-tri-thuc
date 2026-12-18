import { handler } from "../_shared/http.ts";

Deno.serve(handler("auth-login"));
