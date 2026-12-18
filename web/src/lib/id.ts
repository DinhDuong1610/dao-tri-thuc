/** Khóa idempotency: UUID v4 sinh một lần cho mỗi ý định (API_CONTRACT §1.3). */
export function newIdempotencyKey(): string {
  return crypto.randomUUID()
}
