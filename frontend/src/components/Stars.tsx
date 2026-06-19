import Box from '@mui/material/Box';
import Rating from '@mui/material/Rating';
import Typography from '@mui/material/Typography';

interface StarsProps {
  value: number | null;
  reviewCount?: number;
}

/** Read-only star rating with the numeric value and optional review count. */
export function Stars({ value, reviewCount }: StarsProps) {
  if (value == null) {
    return (
      <Typography component="span" color="text.secondary">
        —
      </Typography>
    );
  }

  return (
    <Box sx={{ display: 'inline-flex', alignItems: 'center', gap: 0.75 }}>
      <Rating value={value} precision={0.5} readOnly size="small" />
      <Typography component="span" variant="body2" color="text.secondary">
        {value.toFixed(1)}
        {reviewCount != null && reviewCount > 0 ? ` (${reviewCount.toLocaleString()})` : ''}
      </Typography>
    </Box>
  );
}
