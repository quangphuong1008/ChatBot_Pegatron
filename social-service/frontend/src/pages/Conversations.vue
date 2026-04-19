<template>
  <div class="flex flex-col overflow-hidden h-full">
    <Header title="Hội thoại">
      <Select v-model="filterStatus" class="w-44">
        <option value="">Tất cả</option>
        <option value="active">Bot đang xử lý</option>
        <option value="admin">Admin tiếp quản</option>
        <option value="closed">Đã đóng</option>
      </Select>
    </Header>

    <main class="flex-1 overflow-y-auto p-6">
      <div v-if="loading" class="space-y-2">
        <Skeleton v-for="i in 6" :key="i" class="h-16 w-full" />
      </div>

      <div v-else class="space-y-2">
        <RouterLink
          v-for="conv in filtered"
          :key="conv.id"
          :to="`/conversations/${conv.id}`"
          class="flex items-center gap-4 rounded-lg border bg-card px-4 py-3 hover:bg-accent transition-colors"
        >
          <!-- Status dot -->
          <span :class="['h-2.5 w-2.5 flex-shrink-0 rounded-full', statusDot(conv.status)]" />

          <div class="min-w-0 flex-1">
            <p class="text-sm font-medium truncate">{{ conv.customerName || conv.customerId.slice(0, 8) }}</p>
            <p class="text-xs text-muted-foreground">
              {{ conv.channel === 'messenger' ? 'Facebook Messenger' : 'Zalo OA' }} ·
              {{ formatDateTime(conv.updatedAt) }}
            </p>
          </div>

          <Badge :variant="statusVariant(conv.status)">{{ statusLabel(conv.status) }}</Badge>
        </RouterLink>

        <div v-if="filtered.length === 0" class="py-16 text-center text-sm text-muted-foreground">
          Không có hội thoại nào
        </div>
      </div>
    </main>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted, watch } from 'vue'
import { RouterLink } from 'vue-router'
import Header from '@/components/layout/Header.vue'
import { Select, Skeleton, Badge } from '@/components/ui'
import { fetchConversations } from '@/api/conversations'
import { formatDateTime } from '@/lib/utils'
import type { Conversation, ConvStatus } from '@/types'

const convs        = ref<Conversation[]>([])
const loading      = ref(true)
const filterStatus = ref('')

const filtered = computed(() =>
  filterStatus.value ? convs.value.filter(c => c.status === filterStatus.value) : convs.value,
)

function statusDot(s: ConvStatus) {
  return { active: 'bg-green-500', admin: 'bg-yellow-500', closed: 'bg-gray-400' }[s] ?? 'bg-gray-400'
}
function statusVariant(s: ConvStatus) {
  return ({ active: 'success', admin: 'warning', closed: 'muted' } as const)[s]
}
function statusLabel(s: ConvStatus) {
  return { active: 'Bot', admin: 'Admin', closed: 'Đóng' }[s] ?? s
}

async function load() {
  loading.value = true
  convs.value = await fetchConversations().finally(() => { loading.value = false }) ?? []
}

watch(filterStatus, () => { convs.value = [] ; load() })
onMounted(load)
</script>
