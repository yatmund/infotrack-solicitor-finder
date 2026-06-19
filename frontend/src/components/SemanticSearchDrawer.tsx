import { useState } from 'react';
import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import Chip from '@mui/material/Chip';
import CircularProgress from '@mui/material/CircularProgress';
import Divider from '@mui/material/Divider';
import Drawer from '@mui/material/Drawer';
import IconButton from '@mui/material/IconButton';
import Link from '@mui/material/Link';
import MenuItem from '@mui/material/MenuItem';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import AutoAwesomeIcon from '@mui/icons-material/AutoAwesome';
import CloseIcon from '@mui/icons-material/Close';
import { semanticSearch } from '../api/client';
import type { SemanticMatch, SemanticSearchResponse } from '../types';
import { Stars } from './Stars';

interface SemanticSearchDrawerProps {
  open: boolean;
  onClose: () => void;
}

interface RatingPreset {
  label: string;
  minRating?: number;
  maxRating?: number;
}

// Star rating is a structured field, so it's a real SQL filter — not something the embedding can do.
const RATING_PRESETS: Record<string, RatingPreset> = {
  any: { label: 'Any rating' },
  min45: { label: '4.5★ and above', minRating: 4.5 },
  min4: { label: '4★ and above', minRating: 4 },
  max3: { label: '3★ and below', maxRating: 3 },
  max2: { label: '2★ and below', maxRating: 2 },
};

/** Right-hand panel for natural-language ("smart") search over the stored solicitors. */
export function SemanticSearchDrawer({ open, onClose }: SemanticSearchDrawerProps) {
  const [query, setQuery] = useState('');
  const [location, setLocation] = useState('');
  const [rating, setRating] = useState('any');
  const [response, setResponse] = useState<SemanticSearchResponse | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const run = async () => {
    if (!query.trim()) {
      return;
    }

    setLoading(true);
    setError(null);
    try {
      const preset = RATING_PRESETS[rating];
      setResponse(
        await semanticSearch({
          query: query.trim(),
          location: location.trim() || undefined,
          minRating: preset.minRating,
          maxRating: preset.maxRating,
        }),
      );
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Search failed');
    } finally {
      setLoading(false);
    }
  };

  return (
    <Drawer
      anchor="right"
      open={open}
      onClose={onClose}
      slotProps={{ paper: { sx: { width: { xs: '100%', sm: 440 } } } }}
    >
      <Box sx={{ p: 2, display: 'flex', alignItems: 'center', gap: 1 }}>
        <AutoAwesomeIcon color="primary" />
        <Typography variant="h6" sx={{ flexGrow: 1 }}>
          Smart search
        </Typography>
        <IconButton onClick={onClose} aria-label="Close smart search">
          <CloseIcon />
        </IconButton>
      </Box>
      <Divider />

      <Box
        component="form"
        onSubmit={(e) => {
          e.preventDefault();
          void run();
        }}
        sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}
      >
        <TextField
          autoFocus
          label="What are you looking for?"
          placeholder="e.g. firm experienced with new-build leasehold"
          value={query}
          onChange={(e) => setQuery(e.target.value)}
          multiline
          minRows={2}
          fullWidth
        />
        <TextField
          label="Location (optional)"
          placeholder="e.g. Manchester"
          value={location}
          onChange={(e) => setLocation(e.target.value)}
          fullWidth
        />
        <TextField
          select
          label="Rating"
          value={rating}
          onChange={(e) => setRating(e.target.value)}
          fullWidth
          helperText="Rating is a real filter — describe the firm in the box above, set hard limits here."
        >
          {Object.entries(RATING_PRESETS).map(([value, preset]) => (
            <MenuItem key={value} value={value}>
              {preset.label}
            </MenuItem>
          ))}
        </TextField>
        <Button
          type="submit"
          variant="contained"
          startIcon={loading ? <CircularProgress size={18} color="inherit" /> : <AutoAwesomeIcon />}
          disabled={loading || !query.trim()}
        >
          {loading ? 'Searching…' : 'Search'}
        </Button>
      </Box>
      <Divider />

      <Box sx={{ p: 2, overflowY: 'auto' }}>
        {error && (
          <Alert severity="error" sx={{ mb: 2 }}>
            {error}
          </Alert>
        )}

        {response && !error && (
          <Results response={response} />
        )}

        {!response && !error && !loading && (
          <Typography color="text.secondary" variant="body2">
            Describe the firm you need in plain English. Results are ranked by meaning, not just
            keywords.
          </Typography>
        )}
      </Box>
    </Drawer>
  );
}

function Results({ response }: { response: SemanticSearchResponse }) {
  if (response.matches.length === 0) {
    return (
      <Typography color="text.secondary" variant="body2">
        No matching firms found.
      </Typography>
    );
  }

  return (
    <Stack spacing={1.5}>
      {!response.usedVectorSearch && (
        <Alert severity="info">
          Showing keyword matches — the semantic model isn't ready yet.
        </Alert>
      )}
      {response.matches.map((match, index) => (
        <MatchCard key={`${match.solicitor.location}-${match.solicitor.name}-${index}`} match={match} showScore={response.usedVectorSearch} />
      ))}
    </Stack>
  );
}

function MatchCard({ match, showScore }: { match: SemanticMatch; showScore: boolean }) {
  const { solicitor, score } = match;

  return (
    <Card variant="outlined">
      <CardContent>
        <Box sx={{ display: 'flex', alignItems: 'flex-start', gap: 1 }}>
          <Typography variant="subtitle1" sx={{ fontWeight: 700, flexGrow: 1 }}>
            {solicitor.name}
          </Typography>
          {showScore && (
            <Chip size="small" color="primary" label={`${Math.round(score * 100)}% match`} />
          )}
        </Box>
        <Typography variant="body2" color="text.secondary" gutterBottom>
          {solicitor.location}
        </Typography>
        <Stars value={solicitor.rating?.stars ?? null} reviewCount={solicitor.rating?.reviewCount} />
        {solicitor.description && (
          <Typography variant="body2" sx={{ mt: 1 }}>
            {solicitor.description.length > 220
              ? `${solicitor.description.slice(0, 220)}…`
              : solicitor.description}
          </Typography>
        )}
        {solicitor.qualityMarks.length > 0 && (
          <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap', mt: 1 }}>
            {solicitor.qualityMarks.map((mark) => (
              <Chip key={mark} label={mark} size="small" variant="outlined" />
            ))}
          </Stack>
        )}
        {solicitor.website && (
          <Box sx={{ mt: 1 }}>
            <Link href={solicitor.website} target="_blank" rel="noreferrer" variant="body2">
              Visit website
            </Link>
          </Box>
        )}
      </CardContent>
    </Card>
  );
}
