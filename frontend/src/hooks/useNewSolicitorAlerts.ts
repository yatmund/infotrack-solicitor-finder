import { useEffect, useState } from 'react';
import { getRecentNotifications, notificationsStreamUrl } from '../api/client';
import type { NewSolicitorAlert } from '../types';

const MAX_ALERTS = 50;

export interface NewSolicitorAlertsState {
  /** Alerts newest-first. */
  alerts: NewSolicitorAlert[];
  /** Count of live alerts received since the bell was last opened. */
  unread: number;
  /** The most recent live alert (drives the toast); null until one arrives. */
  latest: NewSolicitorAlert | null;
  markAllRead: () => void;
}

/**
 * Subscribes to the new-solicitor SSE stream, seeded with recent history. The browser's
 * EventSource auto-reconnects, so transient drops are handled for us.
 */
export function useNewSolicitorAlerts(): NewSolicitorAlertsState {
  const [alerts, setAlerts] = useState<NewSolicitorAlert[]>([]);
  const [unread, setUnread] = useState(0);
  const [latest, setLatest] = useState<NewSolicitorAlert | null>(null);

  useEffect(() => {
    let cancelled = false;

    getRecentNotifications()
      .then((history) => {
        if (!cancelled) {
          setAlerts([...history].reverse());
        }
      })
      .catch(() => {
        // No history available yet — ignore.
      });

    const source = new EventSource(notificationsStreamUrl());
    const onAlert = (event: MessageEvent) => {
      try {
        const alert = JSON.parse(event.data) as NewSolicitorAlert;
        setAlerts((prev) => [alert, ...prev].slice(0, MAX_ALERTS));
        setUnread((count) => count + 1);
        setLatest(alert);
      } catch {
        // Ignore malformed events.
      }
    };
    source.addEventListener('alert', onAlert);

    return () => {
      cancelled = true;
      source.removeEventListener('alert', onAlert);
      source.close();
    };
  }, []);

  return { alerts, unread, latest, markAllRead: () => setUnread(0) };
}
