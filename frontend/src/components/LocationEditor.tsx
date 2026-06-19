import { useState } from 'react';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import CircularProgress from '@mui/material/CircularProgress';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import AddIcon from '@mui/icons-material/Add';
import PublicIcon from '@mui/icons-material/Public';
import RefreshIcon from '@mui/icons-material/Refresh';
import SearchIcon from '@mui/icons-material/Search';

interface LocationEditorProps {
  locations: string[];
  loading: boolean;
  citiesLoading: boolean;
  onChange: (locations: string[]) => void;
  onSearch: () => void;
  onReset: () => void;
  onLoadAllCities: () => void;
}

export function LocationEditor({
  locations,
  loading,
  citiesLoading,
  onChange,
  onSearch,
  onReset,
  onLoadAllCities,
}: LocationEditorProps) {
  const [draft, setDraft] = useState('');

  const addLocation = () => {
    const value = draft.trim();
    if (!value) return;
    if (!locations.some((l) => l.toLowerCase() === value.toLowerCase())) {
      onChange([...locations, value]);
    }
    setDraft('');
  };

  const removeLocation = (location: string) => onChange(locations.filter((l) => l !== location));

  return (
    <Card sx={{ mb: 3 }}>
      <CardHeader title={<Typography variant="h6">Locations</Typography>} />
      <CardContent>
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, mb: 2, minHeight: 32 }}>
          {locations.length === 0 ? (
            <Typography color="text.secondary">No locations — add at least one.</Typography>
          ) : (
            locations.map((location) => (
              <Chip
                key={location}
                label={location}
                onDelete={() => removeLocation(location)}
                color="primary"
                variant="outlined"
              />
            ))
          )}
        </Box>

        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5} sx={{ alignItems: { sm: 'center' } }}>
          <TextField
            fullWidth
            size="small"
            placeholder="Add a town, city or county…"
            value={draft}
            onChange={(e) => setDraft(e.target.value)}
            onKeyDown={(e) => {
              if (e.key === 'Enter') {
                e.preventDefault();
                addLocation();
              }
            }}
          />
          <Button
            variant="outlined"
            startIcon={<AddIcon />}
            onClick={addLocation}
            sx={{ flexShrink: 0, whiteSpace: 'nowrap' }}
          >
            Add
          </Button>
          <Button
            variant="outlined"
            startIcon={<PublicIcon />}
            onClick={onLoadAllCities}
            disabled={loading || citiesLoading}
            sx={{ flexShrink: 0, whiteSpace: 'nowrap' }}
          >
            {citiesLoading ? 'Loading…' : 'All UK cities'}
          </Button>
          <Button
            variant="text"
            startIcon={<RefreshIcon />}
            onClick={onReset}
            disabled={loading}
            sx={{ flexShrink: 0, whiteSpace: 'nowrap' }}
          >
            Reset
          </Button>
          <Button
            variant="contained"
            startIcon={loading ? <CircularProgress size={18} color="inherit" /> : <SearchIcon />}
            onClick={onSearch}
            disabled={loading || locations.length === 0}
            sx={{ flexShrink: 0, whiteSpace: 'nowrap' }}
          >
            {loading ? 'Searching…' : 'Search'}
          </Button>
        </Stack>
      </CardContent>
    </Card>
  );
}
