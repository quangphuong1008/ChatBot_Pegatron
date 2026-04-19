<template>
  <!-- Teleport to body so it floats above everything -->
  <Teleport to="body">
    <div class="fixed bottom-4 right-4 z-[100] flex flex-col gap-2 w-80">
      <TransitionGroup name="toast">
        <div
          v-for="t in toasts"
          :key="t.id"
          :class="[
            'flex items-start gap-3 rounded-xl border px-4 py-3 shadow-lg text-sm',
            variantClass(t.variant),
          ]"
        >
          <!-- Icon -->
          <component :is="variantIcon(t.variant)" class="h-4 w-4 mt-0.5 flex-shrink-0" />

          <!-- Content -->
          <div class="flex-1 min-w-0">
            <p class="font-semibold leading-none">{{ t.title }}</p>
            <p v-if="t.description" class="mt-1 text-xs opacity-80">{{ t.description }}</p>
          </div>

          <!-- Dismiss -->
          <button
            class="flex-shrink-0 opacity-60 hover:opacity-100 transition-opacity"
            @click="store.remove(t.id)"
          >
            <X class="h-3.5 w-3.5" />
          </button>
        </div>
      </TransitionGroup>
    </div>
  </Teleport>
</template>

<script setup lang="ts">
import { CheckCircle2, XCircle, AlertTriangle, Info, X } from 'lucide-vue-next'
import { useToastStore, type ToastVariant } from '@/stores/toast'

const store  = useToastStore()
const toasts = store.toasts

function variantClass(v?: ToastVariant) {
  return {
    success:     'bg-green-50 border-green-200 text-green-900',
    destructive: 'bg-red-50 border-red-200 text-red-900',
    warning:     'bg-yellow-50 border-yellow-200 text-yellow-900',
    default:     'bg-card border text-foreground',
  }[v ?? 'default']
}

function variantIcon(v?: ToastVariant) {
  return {
    success:     CheckCircle2,
    destructive: XCircle,
    warning:     AlertTriangle,
    default:     Info,
  }[v ?? 'default']
}
</script>

<style scoped>
.toast-enter-active { transition: all 0.25s ease; }
.toast-leave-active { transition: all 0.2s ease; }
.toast-enter-from   { opacity: 0; transform: translateY(12px) scale(0.96); }
.toast-leave-to     { opacity: 0; transform: translateX(20px); }
.toast-move         { transition: transform 0.2s ease; }
</style>
