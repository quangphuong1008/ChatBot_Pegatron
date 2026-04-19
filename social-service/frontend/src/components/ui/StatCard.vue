<template>
  <div class="rounded-xl border bg-card p-5">
    <div class="flex items-start justify-between">
      <div>
        <p class="text-xs text-muted-foreground font-medium">{{ label }}</p>
        <div v-if="loading" class="mt-1 h-7 w-20 animate-pulse rounded bg-muted" />
        <p v-else class="mt-1 text-2xl font-bold tracking-tight">{{ value }}</p>
        <p class="mt-0.5 text-xs text-muted-foreground">{{ sub }}</p>
      </div>
      <div class="rounded-lg bg-muted p-2">
        <component :is="icon" class="h-4 w-4 text-muted-foreground" />
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import type { Component } from 'vue'

defineProps<{
  label: string
  value: string | number
  sub?: string
  icon: Component
  loading?: boolean
}>()
</script>
