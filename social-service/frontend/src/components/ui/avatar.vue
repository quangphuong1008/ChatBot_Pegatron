<script setup lang="ts">
import { cn } from '@/lib/utils'

const props = defineProps<{
  class?: string
  src?: string
  alt?: string
  fallback?: string
  size?: 'sm' | 'md' | 'lg'
}>()

const sizeClass = {
  sm: 'h-7 w-7 text-xs',
  md: 'h-9 w-9 text-sm',
  lg: 'h-12 w-12 text-base',
}
</script>

<template>
  <div :class="cn('relative flex shrink-0 overflow-hidden rounded-full bg-muted', sizeClass[size ?? 'md'], props.class)">
    <img
      v-if="src"
      :src="src"
      :alt="alt"
      class="aspect-square h-full w-full object-cover"
      @error="($event.target as HTMLImageElement).style.display = 'none'"
    />
    <span class="flex h-full w-full items-center justify-center font-semibold text-muted-foreground">
      {{ fallback ?? alt?.[0]?.toUpperCase() ?? '?' }}
    </span>
  </div>
</template>
