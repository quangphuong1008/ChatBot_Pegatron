<template>
  <div class="flex h-screen overflow-hidden bg-background">
    <Sidebar />
    <div class="flex flex-1 flex-col overflow-hidden">
      <RouterView />
    </div>
  </div>
  <Toast />
</template>

<script setup lang="ts">
import { RouterView } from 'vue-router'
import Sidebar from './Sidebar.vue'
import { Toast } from '@/components/ui'
</script>
