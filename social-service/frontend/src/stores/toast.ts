import { defineStore } from 'pinia'
import { ref } from 'vue'

export type ToastVariant = 'default' | 'success' | 'destructive' | 'warning'

export interface ToastItem {
  id: string
  title: string
  description?: string
  variant?: ToastVariant
  duration: number
}

export const useToastStore = defineStore('toast', () => {
  const toasts = ref<ToastItem[]>([])

  function add(opts: Omit<ToastItem, 'id'>) {
    const id = Math.random().toString(36).slice(2, 9)
    toasts.value.push({ id, ...opts })
    setTimeout(() => remove(id), opts.duration)
  }

  function remove(id: string) {
    toasts.value = toasts.value.filter(t => t.id !== id)
  }

  return { toasts, add, remove }
})

// ── Convenience composable ────────────────────────────────────────────────────
export function useToast() {
  const store = useToastStore()

  return {
    toast(title: string, description?: string) {
      store.add({ title, description, variant: 'default', duration: 4000 })
    },
    success(title: string, description?: string) {
      store.add({ title, description, variant: 'success', duration: 4000 })
    },
    error(title: string, description?: string) {
      store.add({ title, description, variant: 'destructive', duration: 5000 })
    },
    warning(title: string, description?: string) {
      store.add({ title, description, variant: 'warning', duration: 4500 })
    },
  }
}
