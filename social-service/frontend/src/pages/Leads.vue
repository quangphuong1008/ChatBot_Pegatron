<template>
  <div class="flex flex-col overflow-hidden h-full">
    <Header title="Leads — Cần telesale">
      <Select v-model="filterStatus" class="w-44">
        <option value="">Tất cả</option>
        <option value="pending">Chờ gọi</option>
        <option value="contacted">Đã liên hệ</option>
        <option value="converted">Chốt được</option>
        <option value="lost">Bỏ qua</option>
      </Select>
    </Header>

    <main class="flex-1 overflow-y-auto p-6 flex flex-col gap-4">
      <div v-if="loading" class="space-y-2">
        <Skeleton v-for="i in 6" :key="i" class="h-16 w-full" />
      </div>

      <Table v-else>
        <TableHeader>
          <TableRow>
            <TableHead>Khách hàng</TableHead>
            <TableHead>SĐT</TableHead>
            <TableHead>Fanpage</TableHead>
            <TableHead>Phát hiện lúc</TableHead>
            <TableHead>Trạng thái</TableHead>
            <TableHead>Cập nhật</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          <TableRow v-for="lead in leads" :key="lead.id">
            <TableCell class="font-medium">{{ lead.customerName || '—' }}</TableCell>
            <TableCell>
              <a :href="`tel:${lead.phone}`" class="font-mono text-sm text-primary hover:underline">
                {{ formatPhone(lead.phone) }}
              </a>
            </TableCell>
            <TableCell class="text-muted-foreground text-sm">{{ lead.fanpageName }}</TableCell>
            <TableCell class="text-muted-foreground text-xs">{{ formatDateTime(lead.detectedAt) }}</TableCell>
            <TableCell>
              <Badge :variant="leadBadgeVariant(lead.status)">{{ leadStatusLabel(lead.status) }}</Badge>
            </TableCell>
            <TableCell>
              <Select
                :model-value="lead.status"
                class="h-7 w-36 text-xs"
                @update:model-value="updateStatus(lead, $event)"
              >
                <option value="pending">Chờ gọi</option>
                <option value="contacted">Đã liên hệ</option>
                <option value="converted">Chốt được</option>
                <option value="lost">Bỏ qua</option>
              </Select>
            </TableCell>
          </TableRow>
          <TableRow v-if="leads.length === 0">
            <TableCell colspan="6" class="py-12 text-center text-muted-foreground">
              Không có lead nào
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
import Header from '@/components/layout/Header.vue'
import { Button, Select, Skeleton, Badge, Table, TableHeader, TableBody, TableRow, TableHead, TableCell } from '@/components/ui'
import { fetchLeads, updateLead } from '@/api/leads'
import { useToast } from '@/stores/toast'
import { usePagination } from '@/composables/usePagination'
import { formatPhone, formatDateTime, leadStatusLabel } from '@/lib/utils'
import type { Lead, LeadStatus } from '@/types'

const { success, error } = useToast()

const leads        = ref<Lead[]>([])
const loading      = ref(true)
const filterStatus = ref('')

const pg = usePagination(20)

function leadBadgeVariant(s: LeadStatus) {
  return ({ pending: 'warning', contacted: 'info', converted: 'success', lost: 'muted' } as const)[s] ?? 'muted'
}

async function load() {
  loading.value = true
  const result = await fetchLeads({
    status: filterStatus.value,
    limit: pg.pageSize,
    offset: pg.offset.value,
  }).finally(() => { loading.value = false }) ?? []
  leads.value = result
  pg.setHasMore(result.length)
}

async function updateStatus(lead: Lead, status: string) {
  try {
    await updateLead(lead.id, status)
    lead.status = status as LeadStatus
    success('Đã cập nhật', leadStatusLabel(status as LeadStatus))
  } catch {
    error('Lỗi', 'Không thể cập nhật trạng thái.')
  }
}

watch(filterStatus, () => { pg.reset(); load() })
onMounted(load)
</script>
