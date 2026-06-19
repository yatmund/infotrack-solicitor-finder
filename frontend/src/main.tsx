import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { ThemeProvider } from '@mui/material/styles';
import CssBaseline from '@mui/material/CssBaseline';
import '@fontsource/lato/400.css';
import '@fontsource/lato/700.css';
import { infoTrackTheme } from './theme';
import App from './App.tsx';
import './index.css';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <ThemeProvider theme={infoTrackTheme}>
      <CssBaseline />
      <App />
    </ThemeProvider>
  </StrictMode>,
);
