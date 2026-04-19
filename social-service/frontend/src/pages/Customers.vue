<template>
  <div class="flex flex-col overflow-hidden h-full">
    <Header title="Khách hàng">
      <Input v-model="search" placeholder="Tìm tên, SĐT..." class="w-44" />
      <Select v-model="filterStage" class="w-44">
        <option value="">Tất cả giai đoạn</option>
        <option value="cold">Lạnh</option>
        <option value="warm">Ấm</option>
        <option value="hot">Nóng</option>
        <option value="customer">Khách hàng</option>
      </Select>
    </Header>

    <main class="flex-1 overflow-y-auto p-6 flex flex-col gap-4">
      <!-- Loading skeleton -->
      <div v-if="loading" class="space-y-2">
        <Skeleton v-for="i in 8" :key="i" class="h-12 w-full" />
      </div>

      <!-- Table -->
      <Table v-else>
        <TableHeader>
          <TableRow>
            <TableHead>Tên</TableHead>
            <TableHead>SĐT</TableHead>
            <TableHead>Kênh</TableHead>
            <TableHead>Giai đoạn</TableHead>
            <TableHead>Lead score</TableHead>
            <TableHead>Hoạt động cuối</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          <TableRow
            v-for="c in customers"
            :key="c.id"
            class="cursor-pointer"
            @click="router.push(`/customers/${c.id}`)"
          >
            <TableCell class="font-medium">
              <div class="flex items-center gap-2">
                <Avatar :fallback="c.name?.[0]" :src="c.avatarUrl" size="sm" />
                {{ c.name || '—' }}
              </div>
            </TableCell>
            <TableCell class="text-muted-foreground">{{ c.phone ? formatPhone(c.phone) : '—' }}</TableCell>
            <TableCell>
              <Badge variant="outline" class="gap-1 capitalize">{{ c.psid ? 'Messenger' : 'Zalo' }}</Badge>
            </TableCell>
            <TableCell>
              <Badge :variant="stageBadgeVariant(c.funnelStage)">{{ funnelLabel(c.funnelStage) }}</Badge>
            </TableCell>
            <TableCell>{{ c.leadScore }}</TableCell>
            <TableCell class="text-muted-foreground text-xs">{{ formatDate(c.lastSeenAt) }}</TableCell>
          </TableRow>
          <TableRow v-if="customers.length === 0">
            <TableCell colspan="6" class="py-12 text-center text-muted-foreground">
              Không tìm thấy khách hàng nào
            </TableCell>
          </TableRow>
        </TableBody>
      </Table>

      <!-- Pagination -->
      <div v-if="!loading" class="flex items-center justify-between text-sm text-muted-foreground">
        <span>Trang {{ pg.page.value }}</span>
        <div class="flex gap-2">
          <Button variant="outline" size="sm" :disabled="!pg.hasPrev.value" @click="pg.prev(); load()">← Trước</Button>
          <Button variant="outline" size="sm" :disabled="!pg.hasMore.value" @click="pg.next(); load()">Tiếp →</Button>
        </div>
      </div>
    </main>
  </div>
</template>

<script setup lang="ts">
import { ref, watch, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import Header from '@/components/layout/Header.vue'
import { Button, Input, Select, Skeleton, Badge, Avatar, Table, TableHeader, TableBody, TableRow, TableHead, TableCell } from '@/components/ui'
import { fetchCustomers } from '@/api/customers'
import { usePagination } from '@/composables/usePagination'
import { formatPhone, formatDate, funnelLabel } from '@/lib/utils'
import type { Customer, FunnelStage } from '@/types'

const router      = useRouter()
const customers   = ref<Customer[]>([])
const loading     = ref(true)
const search      = ref('')
const filterStage = ref('')

const pg = usePagination(20)

function stageBadgeVariant(s: FunnelStage) {
  return ({ cold: 'info', warm: 'warning', hot: 'destructive', customer: 'success' } as const)[s] ?? 'muted'
}

async function load() {
  loading.value = true
  const result = await fetchCustomers({
    stage: filterStage.value,
    search: search.value,
    limit: pg.pageSize,
    offset: pg.offset.value,
  }).finally(() => { loading.value = false }) ?? []
  customers.value = result
  pg.setHasMore(result.length)
}

let debounceTimer: ReturnType<typeof setTimeout>
watch([search, filterStage], () => {
  clearTimeout(debounceTimer)
  pg.reset()
  debounceTimer = setTimeout(load, 300)
})

onMounted(load)
</script>
