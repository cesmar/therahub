/** Error thrown for every failed API request. `message` is a user-facing text in Spanish. */
export class ApiError extends Error {
  declare readonly message: string;

  constructor(
    readonly status: number,
    readonly code: string,
    message: string,
    readonly fieldErrors: Record<string, string[]> = {},
  ) {
    super(message);
    this.name = 'ApiError';
  }
}
