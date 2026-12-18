import { accountHandler } from "../_shared/accounts.ts";

Deno.serve(accountHandler("accounts-set-status"));
