<script setup lang="ts">
import { cn } from '@/lib/utils'

const props = defineProps<{
  class?: string
  orientation?: 'horizontal' | 'vertical'
  decorative?: boolean
}>()
</script>

<template>
  <div
    :class="cn(
      'shrink-0 bg-border',
      props.orientation === 'vertical' ? 'w-px' : 'h-px w-full',
      props.class
    )"
    :role="props.decorative ? 'none' : 'separator'"
    :aria-orientation="props.orientation ?? 'horizontal'"
  />
</template>
