<template>
  <div class="flex min-h-screen items-center justify-center bg-background">
    <div class="text-center">
      <div v-if="loading" class="text-muted-foreground text-sm">Đang xác thực...</div>
      <div v-else-if="error" class="text-destructive text-sm">{{ error }}</div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { setAuth } from '@/lib/auth'

const router = useRouter()
const loading = ref(true)
const error = ref('')

onMounted(async () => {
  const params = new URLSearchParams(window.location.search)
  const ticket = params.get('ticket')

  if (!ticket) {
    error.value = 'Không có ticket xác thực. Hãy đăng nhập qua Hub.'
    loading.value = false
    return
  }

  try {
    const res = await fetch('/api/auth/sso', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ ticket }),
    })

    if (!res.ok) {
      const raw = await res.text()
      let backendError = ''
      try {
        backendError = JSON.parse(raw)?.error ?? ''
      } catch {
        backendError = raw.trim()
      }
      throw new Error(backendError || `SSO thất bại (HTTP ${res.status})`)
    }

    const data = await res.json()
    setAuth(data.token, data.user)
    router.replace('/')
  } catch (e: any) {
    error.value = e?.message ?? 'Lỗi xác thực'
    loading.value = false
  }
})
</script>
