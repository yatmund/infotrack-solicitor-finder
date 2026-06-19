import { useMemo, useState } from 'react';
import Box from '@mui/material/Box';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import FormControl from '@mui/material/FormControl';
import InputLabel from '@mui/material/InputLabel';
import LinearProgress from '@mui/material/LinearProgress';
import Link from '@mui/material/Link';
import MenuItem from '@mui/material/MenuItem';
import Select from '@mui/material/Select';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';
import FiberNewIcon from '@mui/icons-material/FiberNew';
import type { QualityMarkStat, RankedSolicitor, Solicitor, SolicitorSearchResult } from '../types';
import { Stars } from './Stars';

const ALL_LOCATIONS = '__all__';
const LEAGUE_SIZE = 10;

/** Every location a firm covers — falls back to its single `location` for un-merged listings. */
function firmLocations(firm: Solicitor): string[] {
  return firm.locations.length > 0 ? firm.locations : [firm.location];
}

function average(values: number[]): number | null {
  return values.length === 0 ? null : values.reduce((sum, v) => sum + v, 0) / values.length;
}

function toRanked(firms: Solicitor[]): RankedSolicitor[] {
  return firms.map((firm, index) => ({
    rank: index + 1,
    name: firm.name,
    location: firmLocations(firm).join(', '),
    rating: firm.rating?.stars ?? null,
    reviewCount: firm.rating?.reviewCount ?? 0,
  }));
}

function topRated(firms: Solicitor[]): RankedSolicitor[] {
  const rated = firms.filter((f) => f.rating !== null);
  rated.sort(
    (a, b) => b.rating!.stars - a.rating!.stars || b.rating!.reviewCount - a.rating!.reviewCount,
  );
  return toRanked(rated.slice(0, LEAGUE_SIZE));
}

function mostReviewed(firms: Solicitor[]): RankedSolicitor[] {
  const reviewed = firms.filter((f) => f.rating !== null && f.rating.reviewCount > 0);
  reviewed.sort(
    (a, b) => b.rating!.reviewCount - a.rating!.reviewCount || b.rating!.stars - a.rating!.stars,
  );
  return toRanked(reviewed.slice(0, LEAGUE_SIZE));
}

function qualityMarkStats(firms: Solicitor[]): QualityMarkStat[] {
  if (firms.length === 0) return [];
  const counts = new Map<string, number>();
  for (const firm of firms) {
    for (const mark of firm.qualityMarks) {
      counts.set(mark, (counts.get(mark) ?? 0) + 1);
    }
  }
  return [...counts.entries()]
    .map(([mark, count]) => ({
      mark,
      count,
      percentage: Math.round((1000 * count) / firms.length) / 10,
    }))
    .sort((a, b) => b.count - a.count || a.mark.localeCompare(b.mark));
}

function StatCard({ label, value, accent }: { label: string; value: string; accent?: 'primary' | 'secondary' }) {
  return (
    <Card sx={{ height: '100%' }}>
      <CardContent>
        <Typography variant="h4" color={accent ? `${accent}.main` : 'text.primary'} sx={{ fontWeight: 700 }}>
          {value}
        </Typography>
        <Typography variant="overline" color="text.secondary">
          {label}
        </Typography>
      </CardContent>
    </Card>
  );
}

function LeagueTable({ title, rows }: { title: string; rows: RankedSolicitor[] }) {
  return (
    <Card sx={{ height: '100%' }}>
      <CardHeader title={<Typography variant="h6">{title}</Typography>} />
      <CardContent sx={{ pt: 0 }}>
        {rows.length === 0 ? (
          <Typography color="text.secondary">No rated firms.</Typography>
        ) : (
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>#</TableCell>
                <TableCell>Firm</TableCell>
                <TableCell>Location</TableCell>
                <TableCell>Rating</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {rows.map((row) => (
                <TableRow key={`${row.rank}-${row.name}`} hover>
                  <TableCell sx={{ color: 'text.secondary' }}>{row.rank}</TableCell>
                  <TableCell>{row.name}</TableCell>
                  <TableCell sx={{ color: 'text.secondary' }}>{row.location}</TableCell>
                  <TableCell>
                    <Stars value={row.rating} reviewCount={row.reviewCount} />
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        )}
      </CardContent>
    </Card>
  );
}

export function ReportView({ result }: { result: SolicitorSearchResult }) {
  const { report, solicitors } = result;
  const generated = new Date(report.generatedAt).toLocaleString();

  const [city, setCity] = useState<string>(ALL_LOCATIONS);

  const cities = useMemo(() => {
    const set = new Set<string>();
    for (const firm of solicitors) {
      for (const location of firmLocations(firm)) {
        set.add(location);
      }
    }
    return [...set].sort((a, b) => a.localeCompare(b));
  }, [solicitors]);

  // Stats tables recompute against the selected city — "all" shows the national figures.
  const filtered = useMemo(
    () =>
      city === ALL_LOCATIONS
        ? solicitors
        : solicitors.filter((firm) => firmLocations(firm).includes(city)),
    [solicitors, city],
  );

  const stats = useMemo(
    () => ({
      total: filtered.length,
      averageRating: average(filtered.filter((f) => f.rating !== null).map((f) => f.rating!.stars)),
      topRated: topRated(filtered),
      mostReviewed: mostReviewed(filtered),
      qualityMarks: qualityMarkStats(filtered),
    }),
    [filtered],
  );

  const newSinceLastRun =
    city === ALL_LOCATIONS
      ? report.newSinceLastRun
      : report.newSinceLastRun.filter((s) => firmLocations(s).includes(city));
  const byLocation =
    city === ALL_LOCATIONS ? report.byLocation : report.byLocation.filter((l) => l.location === city);

  return (
    <Stack spacing={3}>
      <Stack
        direction={{ xs: 'column', sm: 'row' }}
        spacing={2}
        sx={{ alignItems: { sm: 'center' }, justifyContent: 'space-between' }}
      >
        <Typography variant="body2" color="text.secondary">
          Generated {generated}
        </Typography>
        <FormControl size="small" sx={{ minWidth: 220 }}>
          <InputLabel id="city-filter-label">Location</InputLabel>
          <Select
            labelId="city-filter-label"
            label="Location"
            value={city}
            onChange={(e) => setCity(e.target.value)}
          >
            <MenuItem value={ALL_LOCATIONS}>All locations</MenuItem>
            {cities.map((c) => (
              <MenuItem key={c} value={c}>
                {c}
              </MenuItem>
            ))}
          </Select>
        </FormControl>
      </Stack>

      <Box
        sx={{
          display: 'grid',
          gap: 2,
          gridTemplateColumns: { xs: '1fr 1fr', sm: 'repeat(4, 1fr)' },
        }}
      >
        <StatCard label="Solicitors found" value={stats.total.toLocaleString()} accent="primary" />
        <StatCard
          label="Locations"
          value={city === ALL_LOCATIONS ? String(cities.length) : '1'}
        />
        <StatCard label="Average rating" value={stats.averageRating?.toFixed(2) ?? '—'} />
        <StatCard label="New since last run" value={String(newSinceLastRun.length)} accent="secondary" />
      </Box>

      {newSinceLastRun.length > 0 && (
        <Card sx={{ borderColor: 'secondary.main', borderWidth: 2 }}>
          <CardHeader
            avatar={<FiberNewIcon color="secondary" />}
            title={<Typography variant="h6">New solicitors since last run</Typography>}
          />
          <CardContent sx={{ pt: 0 }}>
            <TableContainer>
              <Table size="small">
                <TableHead>
                  <TableRow>
                    <TableCell>Firm</TableCell>
                    <TableCell>Location</TableCell>
                    <TableCell>Rating</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {newSinceLastRun.map((s) => (
                    <TableRow key={`${s.location}-${s.name}`} hover>
                      <TableCell>{s.name}</TableCell>
                      <TableCell sx={{ color: 'text.secondary' }}>{s.location}</TableCell>
                      <TableCell>
                        <Stars value={s.rating?.stars ?? null} reviewCount={s.rating?.reviewCount} />
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          </CardContent>
        </Card>
      )}

      <Card>
        <CardHeader title={<Typography variant="h6">By location</Typography>} />
        <CardContent sx={{ pt: 0 }}>
          <TableContainer>
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell>Location</TableCell>
                  <TableCell align="right">Firms</TableCell>
                  <TableCell align="right">Avg rating</TableCell>
                  <TableCell align="right">Total reviews</TableCell>
                  <TableCell>Top rated</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {byLocation.map((loc) => (
                  <TableRow key={loc.location} hover>
                    <TableCell>{loc.location}</TableCell>
                    <TableCell align="right">{loc.count}</TableCell>
                    <TableCell align="right">{loc.averageRating?.toFixed(2) ?? '—'}</TableCell>
                    <TableCell align="right">{loc.totalReviews.toLocaleString()}</TableCell>
                    <TableCell sx={{ color: 'text.secondary' }}>{loc.topRated?.name ?? '—'}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        </CardContent>
      </Card>

      <Box sx={{ display: 'grid', gap: 3, gridTemplateColumns: { xs: '1fr', md: '1fr 1fr' } }}>
        <LeagueTable
          title={city === ALL_LOCATIONS ? '🏆 Top rated nationally' : `🏆 Top rated in ${city}`}
          rows={stats.topRated}
        />
        <LeagueTable title="💬 Most reviewed" rows={stats.mostReviewed} />
      </Box>

      {stats.qualityMarks.length > 0 && (
        <Card>
          <CardHeader title={<Typography variant="h6">Accreditation coverage</Typography>} />
          <CardContent sx={{ pt: 0 }}>
            {stats.qualityMarks.map((mark) => (
              <Box key={mark.mark} sx={{ display: 'flex', alignItems: 'center', gap: 2, mb: 1.5 }}>
                <Box sx={{ flex: 1 }}>
                  <Typography variant="body2" sx={{ mb: 0.5 }}>
                    {mark.mark} — {mark.count}
                  </Typography>
                  <LinearProgress
                    variant="determinate"
                    value={mark.percentage}
                    color="success"
                    sx={{ height: 8, borderRadius: 1 }}
                  />
                </Box>
                <Typography variant="body2" color="text.secondary" sx={{ width: 48, textAlign: 'right' }}>
                  {mark.percentage}%
                </Typography>
              </Box>
            ))}
          </CardContent>
        </Card>
      )}

      <Card>
        <CardHeader
          title={
            <Typography variant="h6">
              All results ({filtered.length})
            </Typography>
          }
        />
        <CardContent sx={{ pt: 0 }}>
          <TableContainer>
            <Table size="small">
              <TableHead>
                <TableRow>
                  <TableCell>Firm</TableCell>
                  <TableCell>Location</TableCell>
                  <TableCell>Rating</TableCell>
                  <TableCell>Phone</TableCell>
                  <TableCell>Contact</TableCell>
                  <TableCell>Accreditations</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {filtered.map((s, i) => (
                  <TableRow key={`${s.location}-${s.name}-${i}`} hover>
                    <TableCell>
                      <Typography variant="body2" sx={{ fontWeight: 700 }}>
                        {s.name}
                      </Typography>
                      {s.address && (
                        <Typography variant="caption" color="text.secondary">
                          {s.address}
                        </Typography>
                      )}
                    </TableCell>
                    <TableCell sx={{ color: 'text.secondary' }}>{s.location}</TableCell>
                    <TableCell>
                      <Stars value={s.rating?.stars ?? null} reviewCount={s.rating?.reviewCount} />
                    </TableCell>
                    <TableCell>{s.phoneNumber ?? '—'}</TableCell>
                    <TableCell>
                      {s.website ? (
                        <Link href={s.website} target="_blank" rel="noreferrer">
                          Website
                        </Link>
                      ) : (
                        '—'
                      )}
                    </TableCell>
                    <TableCell>
                      {s.qualityMarks.length === 0 ? (
                        '—'
                      ) : (
                        <Stack direction="row" spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap' }}>
                          {s.qualityMarks.map((m) => (
                            <Chip key={m} label={m} size="small" variant="outlined" />
                          ))}
                        </Stack>
                      )}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        </CardContent>
      </Card>
    </Stack>
  );
}
