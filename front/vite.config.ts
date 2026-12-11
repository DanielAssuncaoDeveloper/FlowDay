import { resolve } from 'node:path'
import { fileURLToPath } from 'node:url'
import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv } from 'vite'

const pastaFront = fileURLToPath(new URL('.', import.meta.url))

export default defineConfig(({ mode }) => {
  const daPasta = loadEnv(mode, pastaFront, '')
  const daRaiz = loadEnv(mode, resolve(pastaFront, '..'), '')
  const porta = process.env.AGENDA_API_PORT || daPasta.AGENDA_API_PORT || daRaiz.AGENDA_API_PORT || '5080'
  const origem = process.env.AGENDA_API_ORIGIN || daPasta.AGENDA_API_ORIGIN || `http://127.0.0.1:${porta}`

  return {
    plugins: [react()],
    server: {
      proxy: {
        '/agendamentos': {
          target: origem,
          changeOrigin: true,
        },
      },
    },
  }
})
