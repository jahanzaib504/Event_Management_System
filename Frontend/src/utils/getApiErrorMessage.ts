type ErrorRecord = Record<string, unknown>;

function isRecord(value: unknown): value is ErrorRecord {
  return typeof value === 'object' && value !== null;
}

export function getApiErrorMessage(error: unknown, fallback: string): string {
  if (isRecord(error) && isRecord(error.response) && isRecord(error.response.data)) {
    const data = error.response.data;
    const message = data.message ?? data.Message ?? data.title ?? data.Title;
    if (typeof message === 'string' && message.trim()) return message;

    if (isRecord(data.errors)) {
      const details = Object.values(data.errors)
        .flatMap((value) => Array.isArray(value) ? value : [])
        .filter((value): value is string => typeof value === 'string' && value.trim().length > 0);
      if (details.length) return details.join(' ');
    }
  }

  return error instanceof Error && error.message ? error.message : fallback;
}
