import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// VITE_API_URL is injected by Aspire and used directly by the browser client.
// During standalone `npm run dev` it is unset, so we proxy /api to the backend instead.
const apiUrl = process.env.VITE_API_URL;
const proxyTarget = process.env.services__api__http__0 ?? process.env.VITE_API_PROXY ?? 'http://localhost:5080';

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    port: process.env.PORT ? Number(process.env.PORT) : 5173,
    proxy: apiUrl ? undefined : { '/api': { target: proxyTarget, changeOrigin: true } },
  },
});
