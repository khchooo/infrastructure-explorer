import { defineConfig } from 'vitest/config';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  server: {
    host: '127.0.0.1',
    port: 5173,
    allowedHosts: true,
    proxy: {
      '/api': {
        target: process.env.VITE_API_BASE_URL || 'http://127.0.0.1:5080',
        changeOrigin: true,
        configure: (proxy) => {
          proxy.on('error', (err, req) => {
            console.error(`[vite-proxy] error on ${req.url}: ${err.message}`);
          });
          proxy.on('proxyRes', (proxyRes, req) => {
            if ((proxyRes.statusCode ?? 200) >= 400) {
              console.warn(`[vite-proxy] ${req.method} ${req.url} -> ${proxyRes.statusCode}`);
            }
          });
        },
      },
      '/health': {
        target: process.env.VITE_API_BASE_URL || 'http://127.0.0.1:5080',
        changeOrigin: true,
      },
    },
  },
  test: {
    environment: 'jsdom',
    setupFiles: ['./src/testSetup.ts'],
    globals: true,
  },
});
