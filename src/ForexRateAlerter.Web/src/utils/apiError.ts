import { isAxiosError } from 'axios';

/** The server's own explanation of a failed request, or the fallback when it gave none. */
export const apiError = (err: unknown, fallback: string): string => {
  if (!isAxiosError(err)) return fallback;
  const data = err.response?.data;
  const validation = data?.errors && Object.values(data.errors as Record<string, string[]>).flat()[0];
  return validation || data?.error || data?.message || fallback;
};
