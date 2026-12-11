import { readFileSync } from 'node:fs'
import { Agent } from 'node:https'
import { defineConfig, loadEnv } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'

export default defineConfig(({ command, mode }) => {
  const env = loadEnv(mode, '.', '')
  if (command === 'serve' && (!env.HV_HTTPS_CERT || !env.HV_HTTPS_KEY)) throw new Error('Configura HV_HTTPS_CERT y HV_HTTPS_KEY para HTTPS local.')
  const backend = new URL(env.HV_BACKEND_URL || 'https://localhost:7243')
  if (backend.protocol !== 'https:' || !['localhost', '127.0.0.1', '[::1]'].includes(backend.hostname)) throw new Error('HV_BACKEND_URL debe ser HTTPS local.')
  const agent = env.HV_BACKEND_CA ? new Agent({ ca: readFileSync(env.HV_BACKEND_CA) }) : undefined
  const proxy = { target: backend.origin, secure: true, changeOrigin: false, agent }
  return {
    plugins: [react(), tailwindcss()],
    server: { host: '127.0.0.1', https: env.HV_HTTPS_CERT && env.HV_HTTPS_KEY ? { cert: readFileSync(env.HV_HTTPS_CERT), key: readFileSync(env.HV_HTTPS_KEY) } : undefined, proxy: { '/api': proxy, '/media': proxy } },
  }
})
