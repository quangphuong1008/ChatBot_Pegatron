<template>
  <div class="flex flex-col overflow-hidden h-full">
    <Header title="Dashboard" />

    <main class="flex-1 overflow-y-auto p-6 space-y-6">
      <!-- Stat cards -->
      <div class="grid grid-cols-2 gap-4 lg:grid-cols-3">
        <Card v-for="card in statCards" :key="card.label" class="p-5">
          <div class="flex items-start justify-between">
            <div class="space-y-1">
              <p class="text-xs font-medium text-muted-foreground">{{ card.label }}</p>
              <Skeleton v-if="statsLoading" class="h-7 w-20" />
              <p v-else class="text-2xl font-bold tracking-tight">{{ card.value }}</p>
              <p class="text-xs text-muted-foreground">{{ card.sub }}</p>
            </div>
            <div class="rounded-lg bg-muted p-2">
              <component :is="card.icon" class="h-4 w-4 text-muted-foreground" />
            </div>
          </div>
        </Card>
      </div>

      <!-- Bottom row -->
      <div class="grid grid-cols-1 gap-4 lg:grid-cols-2">
        <!-- Conversion chart -->
        <Card class="p-5">
          <h2 class="mb-4 text-sm font-semibold">Chuyển đổi 30 ngày gần nhất</h2>
          <Skeleton v-if="chartLoading" class="h-48" />
          <p v-else-if="chartData.length === 0" class="flex h-48 items-center justify-center text-sm text-muted-foreground">
            Chưa có dữ liệu
          </p>
          <ConversionChart v-else :data="chartData" />
        </Card>

        <!-- Recent leads -->
        <Card class="p-5">
          <h2 class="mb-4 text-sm font-semibold">Leads mới nhất</h2>
          <div v-if="leadsLoading" class="space-y-2">
            <Skeleton v-for="i in 4" :key="i" class="h-12" />
          </div>
          <ul v-else class="space-y-2">
            <li
              v-for="lead in recentLeads"
              :key="lead.id"
              class="flex items-center justify-between rounded-md border px-3 py-2 text-sm"
            >
              <div>
                <p class="font-medium">{{ lead.customerName || '—' }}</p>
                <p class="text-xs text-muted-foreground">
                  {{ formatPhone(lead.phone) }} · {{ lead.fanpageName }}
                </p>
              </div>
              <Badge :variant="leadBadgeVariant(lead.status)">{{ leadStatusLabel(lead.status) }}</Badge>
            </li>
            <li v-if="recentLeads.length === 0" class="py-4 text-center text-sm text-muted-foreground">
              Chưa có lead nào
            </li>
          </ul>
        </Card>
      </div>
    </main>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted, onUnmounted } from 'vue'
import { MessageSquare, Users, PhoneCall, Clock, TrendingUp, UserCheck } from 'lucide-vue-next'
import Header from '@/components/layout/Header.vue'
import { Card, Badge, Skeleton, ConversionChart } from '@/components/ui'
import { fetchStatsSummary, fetchConversionStats } from '@/api/stats'
import { fetchLeads } from '@/api/leads'
import { formatPhone, leadStatusLabel } from '@/lib/utils'
import type { StatsSummary, ConversionPoint, Lead, LeadStatus } from '@/types'

const stats        = ref<StatsSummary | null>(null)
const chartData    = ref<ConversionPoint[]>([])
const recentLeads  = ref<Lead[]>([])
const statsLoading = ref(true)
const chartLoading = ref(true)
const leadsLoading = ref(true)

const statCards = computed(() => {
  const s = stats.value
  return [
    { label: 'Leads hôm nay',           value: s?.totalLeadsToday ?? 0,        sub: 'SĐT mới phát hiện', icon: PhoneCall },
    { label: 'Hội thoại đang hoạt động', value: s?.activeConversations ?? 0,   sub: 'Bot đang xử lý',    icon: MessageSquare },
    { label: 'Tổng khách hàng',          value: s?.totalCustomers ?? 0,         sub: 'Trong CRM',          icon: Users },
    { label: 'Phản hồi 24h',             value: `${s?.responseRate24h ?? 0}%`,  sub: 'Tỷ lệ có phản hồi', icon: TrendingUp },
    { label: 'Thời gian phản hồi',       value: `${s?.avgResponseTimeSec ?? 0}s`, sub: 'Trung bình',      icon: Clock },
    { label: 'Admin tiếp quản',          value: s?.adminHandoffCountToday ?? 0, sub: 'Hôm nay',           icon: UserCheck },
  ]
})

function leadBadgeVariant(status: LeadStatus) {
  return ({ pending: 'warning', contacted: 'info', converted: 'success', lost: 'muted' } as const)[status]
}

async function loadAll() {
  statsLoading.value = true
  chartLoading.value = true
  leadsLoading.value = true
  ;[stats.value] = await Promise.all([
    fetchStatsSummary().finally(() => { statsLoading.value = false }),
  ])
  chartData.value = await fetchConversionStats().finally(() => { chartLoading.value = false })
  recentLeads.value = (await fetchLeads({ status: 'pending' }).finally(() => { leadsLoading.value = false }))?.slice(0, 5) ?? []
}

let refreshTimer: ReturnType<typeof setInterval>

onMounted(() => {
  loadAll()
  refreshTimer = setInterval(loadAll, 30_000)
})

onUnmounted(() => {
  clearInterval(refreshTimer)
})
</script>
