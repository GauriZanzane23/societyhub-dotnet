import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
// The proxy is the API gateway: one address, four services.
export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      '^/api/(login|logout|residents|password)': { target: 'http://localhost:5001' },
      '^/api/(dues)': { target: 'http://localhost:5002' },
      '^/api/(notices|events|complaints|bookings)': { target: 'http://localhost:5003' },
      '^/api/(visitors|parking|staff)': { target: 'http://localhost:5004' },
    },
  },
})
