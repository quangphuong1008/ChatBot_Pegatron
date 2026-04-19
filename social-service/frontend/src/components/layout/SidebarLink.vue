<template>
  <RouterLink
    :to="to"
    :class="[
      'flex items-center gap-3 rounded-md px-3 py-2 text-sm font-medium transition-colors',
      isActive
        ? 'bg-accent text-accent-foreground'
        : 'text-muted-foreground hover:bg-accent/60 hover:text-accent-foreground',
    ]"
  >
    <component :is="icon" class="h-4 w-4 flex-shrink-0" />
    <span class="flex-1 truncate">{{ label }}</span>
    <span
      v-if="badge != null"
      class="ml-auto flex h-5 min-w-5 items-center justify-center rounded-full bg-primary px-1 text-[10px] font-semibold text-primary-foreground"
    >
      {{ badge }}
    </span>
  </RouterLink>
</template>

<script setup lang="ts">
import { computed, type Component } from 'vue'
import { RouterLink, useRoute } from 'vue-router'

const props = defineProps<{
  to: string
  label: string
  icon: Component
  badge?: number | string
}>()

const route    = useRoute()
const isActive = computed(() =>
  props.to === '/'
    ? route.path === '/'
    : route.path.startsWith(props.to),
)
</script>
