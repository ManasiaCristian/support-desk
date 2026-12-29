import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// During development the page runs on port 5173 and the API on 5080.
// The proxy makes them look like one site, so no CORS setup is needed.
export default defineConfig({
  plugins: [react()],
  server: { proxy: { '/api': process.env.API_URL ?? 'http://localhost:5080' } },
});
