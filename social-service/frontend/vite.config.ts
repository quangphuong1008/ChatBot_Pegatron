import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
import tailwindcss from '@tailwindcss/vite'
import path from 'path'

export default defineConfig({
  plugins: [vue(), tailwindcss()],
  resolve: {
    alias: {
      '@': path.resolve(__dirname, './src'),
    },
  },
  server: {
    port: 5400,
    proxy: {
      '/api': {
        target: process.env.VITE_DEV_API_PROXY ?? 'http://160.30.137.35:1008',
        changeOrigin: true,
      },
      '/webhook': {
        target: process.env.VITE_DEV_API_PROXY ?? 'http://160.30.137.35:1008',
        changeOrigin: true,
      },
    },
  },
})
