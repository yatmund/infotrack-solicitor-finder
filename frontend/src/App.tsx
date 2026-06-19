import { useCallback, useEffect, useState } from 'react';
import AppBar from '@mui/material/AppBar';
import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import CircularProgress from '@mui/material/CircularProgress';
import Container from '@mui/material/Container';
import IconButton from '@mui/material/IconButton';
import Toolbar from '@mui/material/Toolbar';
import Typography from '@mui/material/Typography';
import AutoAwesomeIcon from '@mui/icons-material/AutoAwesome';
import RefreshIcon from '@mui/icons-material/Refresh';
import infoTrackLogo from './assets/infotrack-logo.png';
import { getAllCities, getDefaultLocations, getReport, searchSolicitors } from './api/client';
import { LocationEditor } from './components/LocationEditor';
import { NotificationsBell } from './components/NotificationsBell';
import { ReportView } from './components/ReportView';
import { SemanticSearchDrawer } from './components/SemanticSearchDrawer';
import { useReportUpdates } from './hooks/useReportUpdates';
import type { SolicitorSearchResult } from './types';

const FALLBACK_LOCATIONS = [
  'London',
  'Birmingham',
  'Leeds',
  'Manchester',
  'Sheffield',
  'Bradford',
  'Liverpool',
  'Bristol',
];

export default function App() {
  const [defaults, setDefaults] = useState<string[]>(FALLBACK_LOCATIONS);
  const [locations, setLocations] = useState<string[]>(FALLBACK_LOCATIONS);
  const [result, setResult] = useState<SolicitorSearchResult | null>(null);
  const [loading, setLoading] = useState(false);
  const [citiesLoading, setCitiesLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [smartSearchOpen, setSmartSearchOpen] = useState(false);
  const [refreshing, setRefreshing] = useState(false);

  useEffect(() => {
    getDefaultLocations()
      .then((locs) => {
        setDefaults(locs);
        setLocations(locs);
      })
      .catch(() => {
        // API not reachable yet — keep the built-in fallback list.
      });
  }, []);

  // Re-read the latest persisted report (no live scrape). Used on first load and whenever the
  // background monitor signals — over SSE — that the data changed, so the dashboard stays live.
  const refreshReport = useCallback(async () => {
    setRefreshing(true);
    try {
      const latest = await getReport();
      // Keep the "run a search" prompt until there's actually seeded data to show.
      if (latest.solicitors.length > 0) {
        setResult(latest);
      }
    } catch {
      // Nothing persisted yet (or API not ready) — leave the current view in place.
    } finally {
      setRefreshing(false);
    }
  }, []);

  useEffect(() => {
    refreshReport();
  }, [refreshReport]);

  useReportUpdates(refreshReport);

  const runSearch = async () => {
    setLoading(true);
    setError(null);
    try {
      setResult(await searchSolicitors(locations));
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Search failed');
    } finally {
      setLoading(false);
    }
  };

  const loadAllCities = async () => {
    setCitiesLoading(true);
    setError(null);
    try {
      const cities = await getAllCities();
      // Merge into the current list, de-duplicating case-insensitively.
      const seen = new Set(locations.map((l) => l.toLowerCase()));
      const merged = [...locations];
      for (const city of cities) {
        if (!seen.has(city.toLowerCase())) {
          merged.push(city);
          seen.add(city.toLowerCase());
        }
      }
      setLocations(merged);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed to load cities');
    } finally {
      setCitiesLoading(false);
    }
  };

  return (
    <Box sx={{ minHeight: '100vh', bgcolor: 'background.default' }}>
      <AppBar
        position="sticky"
        elevation={0}
        sx={{ bgcolor: 'background.paper', color: 'text.primary', borderBottom: 1, borderColor: 'divider' }}
      >
        <Toolbar sx={{ gap: 2 }}>
          <Box component="img" src={infoTrackLogo} alt="InfoTrack" sx={{ height: 34, display: 'block' }} />
          <Typography variant="subtitle1" sx={{ color: 'text.secondary', display: { xs: 'none', sm: 'block' } }}>
            Conveyancing Solicitor Finder
          </Typography>
          <Box sx={{ flexGrow: 1 }} />
          <NotificationsBell />
          <IconButton
            onClick={refreshReport}
            disabled={refreshing}
            aria-label="Refresh report"
          >
            {refreshing ? <CircularProgress size={20} color="inherit" /> : <RefreshIcon />}
          </IconButton>
          <IconButton
            color="primary"
            onClick={() => setSmartSearchOpen(true)}
            aria-label="Open smart search"
          >
            <AutoAwesomeIcon />
          </IconButton>
        </Toolbar>
      </AppBar>

      <Container maxWidth="lg" sx={{ py: 4 }}>
        <LocationEditor
          locations={locations}
          loading={loading}
          citiesLoading={citiesLoading}
          onChange={setLocations}
          onSearch={runSearch}
          onReset={() => setLocations(defaults)}
          onLoadAllCities={loadAllCities}
        />

        {error && (
          <Alert severity="error" sx={{ mb: 3 }}>
            {error}
          </Alert>
        )}

        {result ? (
          <ReportView result={result} />
        ) : (
          !loading &&
          !refreshing && (
            <Typography color="text.secondary">
              No data yet — the monitor is seeding, or choose locations and run a search.
            </Typography>
          )
        )}
      </Container>

      <SemanticSearchDrawer open={smartSearchOpen} onClose={() => setSmartSearchOpen(false)} />
    </Box>
  );
}
