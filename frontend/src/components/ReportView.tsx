import Box from '@mui/material/Box';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import LinearProgress from '@mui/material/LinearProgress';
import Link from '@mui/material/Link';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';
import FiberNewIcon from '@mui/icons-material/FiberNew';
import type { RankedSolicitor, SolicitorSearchResult } from '../types';
import { Stars } from './Stars';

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

export function ReportView({ result, query = '' }: { result: SolicitorSearchResult; query?: string }) {
  const { report, solicitors } = result;
  const generated = new Date(report.generatedAt).toLocaleString();

  // The header search box filters the full results table live.
  const q = query.trim().toLowerCase();
  const shown = q
    ? solicitors.filter((s) =>
        [s.name, s.location, s.address ?? '', s.description ?? '', ...s.qualityMarks]
          .some((field) => field.toLowerCase().includes(q)),
      )
    : solicitors;

  return (
    <Stack spacing={3}>
      <Box
        sx={{
          display: 'grid',
          gap: 2,
          gridTemplateColumns: { xs: '1fr 1fr', sm: 'repeat(4, 1fr)' },
        }}
      >
        <StatCard label="Solicitors found" value={report.totalSolicitors.toLocaleString()} accent="primary" />
        <StatCard label="Locations searched" value={String(report.locationsSearched)} />
        <StatCard label="Average rating" value={report.averageRating?.toFixed(2) ?? '—'} />
        <StatCard label="New since last run" value={String(report.newSinceLastRun.length)} accent="secondary" />
      </Box>
      <Typography variant="body2" color="text.secondary">
        Generated {generated}
      </Typography>

      {report.newSinceLastRun.length > 0 && (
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
                  {report.newSinceLastRun.map((s) => (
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
                {report.byLocation.map((loc) => (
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
        <LeagueTable title="🏆 Top rated nationally" rows={report.topRated} />
        <LeagueTable title="💬 Most reviewed" rows={report.mostReviewed} />
      </Box>

      {report.qualityMarks.length > 0 && (
        <Card>
          <CardHeader title={<Typography variant="h6">Accreditation coverage</Typography>} />
          <CardContent sx={{ pt: 0 }}>
            {report.qualityMarks.map((mark) => (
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
              All results ({shown.length}
              {q ? ` of ${solicitors.length}` : ''})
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
                {shown.map((s, i) => (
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
