import { isAxiosError } from 'axios';

interface ApiErrorBody {
  error?: string;
  errors?: Record<string, string[]>;
}

/**
 * Extrai a mensagem de erro padronizada da API ({ error, errors }) ou usa o fallback.
 */
export function getApiErrorMessage(error: unknown, fallback: string): string {
  if (isAxiosError<ApiErrorBody>(error)) {
    const data = error.response?.data;
    if (data?.error) return data.error;
    const firstFieldError = data?.errors && Object.values(data.errors).flat()[0];
    if (firstFieldError) return firstFieldError;
    if (!error.response) return 'Não foi possível conectar à API.';
  }
  return fallback;
}
