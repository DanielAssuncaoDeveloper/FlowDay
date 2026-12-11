import { resolve } from 'node:path'
import { fileURLToPath } from 'node:url'
import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv } from 'vite'

const frontDir = fileURLToPath(new URL('.', import.meta.url))

/**
 * Configura o Vite e encaminha /appointments para a API de agenda no modo dev.
 */
export default defineConfig(({ mode }) => {
  const frontEnv = loadEnv(mode, frontDir, '')
  const rootEnv = loadEnv(mode, resolve(frontDir, '..'), '')
  const port = process.env.AGENDA_API_PORT || frontEnv.AGENDA_API_PORT || rootEnv.AGENDA_API_PORT || '5080'
  const origin = process.env.AGENDA_API_ORIGIN || frontEnv.AGENDA_API_ORIGIN || `http://127.0.0.1:${port}`

  return {
    plugins: [react()],
    server: {
      proxy: {
        '/appointments': {
          target: origin,
          changeOrigin: true,
        },
      },
    },
  }
})
