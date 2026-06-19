import { useEffect, useRef, useState } from 'react';
import AppBar from '@mui/material/AppBar';
import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Collapse from '@mui/material/Collapse';
import Container from '@mui/material/Container';
import IconButton from '@mui/material/IconButton';
import InputAdornment from '@mui/material/InputAdornment';
import TextField from '@mui/material/TextField';
import Toolbar from '@mui/material/Toolbar';
import Typography from '@mui/material/Typography';
import CloseIcon from '@mui/icons-material/Close';
import SearchIcon from '@mui/icons-material/Search';
import AutoAwesomeIcon from '@mui/icons-material/AutoAwesome';
import infoTrackLogo from './assets/infotrack-logo.png';
import { getAllCities, getDefaultLocations, searchSolicitors } from './api/client';
import { LocationEditor } from './components/LocationEditor';
import { NotificationsBell } from './components/NotificationsBell';
import { ReportView } from './components/ReportView';
import { SemanticSearchDrawer } from './components/SemanticSearchDrawer';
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

  const [searchOpen, setSearchOpen] = useState(false);
  const [query, setQuery] = useState('');
  const [smartSearchOpen, setSmartSearchOpen] = useState(false);
  const searchInputRef = useRef<HTMLInputElement>(null);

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

  useEffect(() => {
    if (searchOpen) {
      searchInputRef.current?.focus();
    }
  }, [searchOpen]);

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
            color="primary"
            onClick={() => setSmartSearchOpen(true)}
            aria-label="Open smart search"
          >
            <AutoAwesomeIcon />
          </IconButton>
          <IconButton
            color={searchOpen ? 'primary' : 'default'}
            onClick={() => setSearchOpen((open) => !open)}
            aria-label="Toggle search"
          >
            {searchOpen ? <CloseIcon /> : <SearchIcon />}
          </IconButton>
        </Toolbar>

        <Collapse in={searchOpen}>
          <Box sx={{ px: 2, pb: 2, bgcolor: 'background.paper' }}>
            <Container maxWidth="lg" disableGutters>
              <TextField
                fullWidth
                inputRef={searchInputRef}
                placeholder="What are you looking for? (filters the results below)"
                value={query}
                onChange={(e) => setQuery(e.target.value)}
                slotProps={{
                  input: {
                    startAdornment: (
                      <InputAdornment position="start">
                        <SearchIcon color="action" />
                      </InputAdornment>
                    ),
                    endAdornment: query ? (
                      <InputAdornment position="end">
                        <IconButton size="small" aria-label="Clear search" onClick={() => setQuery('')}>
                          <CloseIcon fontSize="small" />
                        </IconButton>
                      </InputAdornment>
                    ) : undefined,
                  },
                }}
              />
            </Container>
          </Box>
        </Collapse>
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
          <ReportView result={result} query={query} />
        ) : (
          !loading && (
            <Typography color="text.secondary">
              Choose locations and run a search to generate a report.
            </Typography>
          )
        )}
      </Container>

      <SemanticSearchDrawer open={smartSearchOpen} onClose={() => setSmartSearchOpen(false)} />
    </Box>
  );
}
