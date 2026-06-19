import { createTheme } from '@mui/material/styles';

// Palette and typography taken from infotrack.co.uk: teal primary (#0596B7),
// orange/amber accents, and the Lato typeface on light surfaces.
export const infoTrackTheme = createTheme({
  palette: {
    mode: 'light',
    primary: { main: '#0596B7', dark: '#04768F', light: '#3FB3CE', contrastText: '#ffffff' },
    secondary: { main: '#F2632E', contrastText: '#ffffff' },
    warning: { main: '#F2A83B' },
    background: { default: '#F3F6F8', paper: '#FFFFFF' },
    text: { primary: '#12333D', secondary: '#5B6B72' },
    divider: 'rgba(5, 150, 183, 0.14)',
  },
  shape: { borderRadius: 10 },
  typography: {
    fontFamily: '"Lato", system-ui, -apple-system, "Segoe UI", Roboto, sans-serif',
    h1: { fontWeight: 700 },
    h2: { fontWeight: 700 },
    h3: { fontWeight: 700 },
    h6: { fontWeight: 700 },
    subtitle2: { fontWeight: 700 },
    button: { textTransform: 'none', fontWeight: 700 },
  },
  components: {
    MuiButton: { defaultProps: { disableElevation: true } },
    MuiPaper: { styleOverrides: { root: { backgroundImage: 'none' } } },
    MuiCard: {
      defaultProps: { variant: 'outlined' },
      styleOverrides: { root: { borderRadius: 14 } },
    },
    MuiTableCell: { styleOverrides: { head: { fontWeight: 700, color: '#5B6B72' } } },
  },
});
