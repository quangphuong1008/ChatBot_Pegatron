<template>
  <header class="flex h-14 items-center justify-between border-b bg-card px-6">
    <h1 class="text-base font-semibold">{{ title }}</h1>
    <div class="flex items-center gap-3">
      <slot />
    </div>
  </header>
</template>

<script setup lang="ts">
defineProps<{ title: string }>()
</script>
