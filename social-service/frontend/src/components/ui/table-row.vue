<script setup lang="ts">
import { cn } from '@/lib/utils'
const props = defineProps<{ class?: string; onClick?: () => void }>()
</script>

<template>
  <tr
    :class="cn(
      'border-b transition-colors hover:bg-muted/50',
      props.onClick ? 'cursor-pointer' : '',
      props.class
    )"
    v-bind="$attrs"
  >
    <slot />
  </tr>
</template>
