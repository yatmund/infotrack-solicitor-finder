import type {
  NewSolicitorAlert,
  SemanticSearchParams,
  SemanticSearchResponse,
  SolicitorSearchResult,
} from '../types';

// Aspire injects VITE_API_URL pointing at the API. When unset (standalone `npm run dev`),
// requests go to a relative path and Vite's dev proxy forwards them (see vite.config.ts).
const API_BASE = (import.meta.env.VITE_API_URL ?? '').replace(/\/$/, '');

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${API_BASE}${path}`, {
    headers: { 'Content-Type': 'application/json' },
    ...init,
  });

  if (!response.ok) {
    let detail = `Request failed with status ${response.status}`;
    try {
      const problem = await response.json();
      detail = problem.detail ?? problem.title ?? detail;
    } catch {
      // Non-JSON error body; keep the default message.
    }
    throw new Error(detail);
  }

  return (await response.json()) as T;
}

export function getDefaultLocations(): Promise<string[]> {
  return request<string[]>('/api/locations');
}

export function getAllCities(): Promise<string[]> {
  return request<string[]>('/api/locations/all');
}

export function searchSolicitors(locations: string[]): Promise<SolicitorSearchResult> {
  return request<SolicitorSearchResult>('/api/search', {
    method: 'POST',
    body: JSON.stringify({ locations }),
  });
}

/** Reads the latest report from already-persisted data (no live scrape). */
export function getReport(): Promise<SolicitorSearchResult> {
  return request<SolicitorSearchResult>('/api/report');
}

export function semanticSearch(params: SemanticSearchParams): Promise<SemanticSearchResponse> {
  return request<SemanticSearchResponse>('/api/search/semantic', {
    method: 'POST',
    body: JSON.stringify({
      query: params.query,
      location: params.location || null,
      minRating: params.minRating ?? null,
      maxRating: params.maxRating ?? null,
      limit: params.limit ?? null,
    }),
  });
}

export function getRecentNotifications(): Promise<NewSolicitorAlert[]> {
  return request<NewSolicitorAlert[]>('/api/notifications');
}

/** Absolute URL for the Server-Sent Events stream of new-solicitor alerts. */
export function notificationsStreamUrl(): string {
  return `${API_BASE}/api/notifications/stream`;
}
