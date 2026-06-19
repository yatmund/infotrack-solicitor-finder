import { useEffect, useRef } from 'react';
import { notificationsStreamUrl } from '../api/client';

/**
 * Invokes `onUpdate` whenever the backend signals (over the SSE stream) that the persisted
 * dataset changed — e.g. after the background monitor completes a scrape cycle. The browser's
 * EventSource auto-reconnects, so transient drops are handled for us.
 */
export function useReportUpdates(onUpdate: () => void): void {
  const callbackRef = useRef(onUpdate);
  callbackRef.current = onUpdate;

  useEffect(() => {
    const source = new EventSource(notificationsStreamUrl());
    const handler = () => callbackRef.current();
    source.addEventListener('report-updated', handler);

    return () => {
      source.removeEventListener('report-updated', handler);
      source.close();
    };
  }, []);
}
