<template>
  <span :class="['inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium', colorClass]">
    {{ label }}
  </span>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import type { LeadStatus } from '@/types'
import { leadStatusLabel } from '@/lib/utils'

const props = defineProps<{ status: LeadStatus }>()

const label = computed(() => leadStatusLabel(props.status))

const colorClass = computed(() => {
  const map: Record<LeadStatus, string> = {
    pending:   'bg-yellow-100 text-yellow-800',
    contacted: 'bg-blue-100 text-blue-800',
    converted: 'bg-green-100 text-green-800',
    lost:      'bg-gray-100 text-gray-600',
  }
  return map[props.status] ?? 'bg-muted text-muted-foreground'
})
</script>
