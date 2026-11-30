import { fileURLToPath, URL } from 'node:url'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    // "@/..." aponta para src/ (o shadcn/ui usa esse atalho nos imports).
    alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
  },
  server: {
    port: 5173,
    strictPort: true,
    // Em desenvolvimento, o Vite repassa /api para a API .NET. Para o navegador há uma origem só
    // (localhost:5173), então o cookie de login funciona sem CORS, igual à produção.
    proxy: {
      '/api': 'http://localhost:5200',
    },
  },
})
