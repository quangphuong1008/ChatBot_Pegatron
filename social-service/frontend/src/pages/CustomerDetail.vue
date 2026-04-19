<template>
  <div class="flex flex-col overflow-hidden h-full">
    <Header :title="customer?.name || 'Khách hàng'">
      <Button size="sm" @click="save" :disabled="saving || loading">
        {{ saving ? 'Đang lưu...' : 'Lưu' }}
      </Button>
    </Header>

    <main class="flex-1 overflow-y-auto p-6">
      <Skeleton v-if="loading" class="h-64 max-w-xl" />

      <div v-else-if="customer" class="max-w-xl space-y-4">

        <!-- Profile card -->
        <Card class="p-5">
          <div class="flex items-center gap-4 mb-5">
            <Avatar :fallback="customer.name?.[0]" :src="customer.avatarUrl" size="lg" />
            <div>
              <p class="font-semibold text-base">{{ customer.name || '—' }}</p>
              <p class="text-sm text-muted-foreground">
                {{ customer.psid ? 'Facebook Messenger' : 'Zalo' }}
              </p>
            </div>
          </div>

          <div class="grid grid-cols-2 gap-4 text-sm">
            <div>
              <p class="text-xs text-muted-foreground mb-1">Giai đoạn</p>
              <Badge :variant="stageBadgeVariant(customer.funnelStage)" class="text-xs">
                {{ funnelLabel(customer.funnelStage) }}
              </Badge>
            </div>
            <div>
              <p class="text-xs text-muted-foreground mb-1">Lead score</p>
              <p class="font-semibold">{{ customer.leadScore }}</p>
            </div>
            <div>
              <p class="text-xs text-muted-foreground mb-1">SĐT</p>
              <p class="font-mono">{{ customer.phone ? formatPhone(customer.phone) : '—' }}</p>
            </div>
            <div>
              <p class="text-xs text-muted-foreground mb-1">Hoạt động cuối</p>
              <p>{{ formatDateTime(customer.lastSeenAt) }}</p>
            </div>
          </div>
        </Card>

        <!-- Edit card -->
        <Card class="p-5 space-y-4">
          <h2 class="text-sm font-semibold">Chỉnh sửa thông tin</h2>

          <div class="space-y-1.5">
            <label class="text-xs font-medium text-muted-foreground">Tên</label>
            <Input v-model="form.name" placeholder="Nguyễn Văn A" />
          </div>

          <div class="space-y-1.5">
            <label class="text-xs font-medium text-muted-foreground">Số điện thoại</label>
            <Input v-model="form.phone" type="tel" placeholder="0901234567" />
          </div>

          <div class="grid grid-cols-2 gap-4">
            <div class="space-y-1.5">
              <label class="text-xs font-medium text-muted-foreground">Giai đoạn Funnel</label>
              <Select v-model="form.funnelStage" class="w-full">
                <option value="cold">Lạnh</option>
                <option value="warm">Ấm</option>
                <option value="hot">Nóng</option>
                <option value="customer">Khách hàng</option>
              </Select>
            </div>
            <div class="space-y-1.5">
              <label class="text-xs font-medium text-muted-foreground">Lead score (0–100)</label>
              <Input v-model.number="form.leadScore" type="number" min="0" max="100" />
            </div>
          </div>

          <div class="space-y-1.5">
            <label class="text-xs font-medium text-muted-foreground">Ghi chú nội bộ</label>
            <textarea
              v-model="form.notes"
              rows="3"
              class="flex w-full rounded-md border border-input bg-transparent px-3 py-2 text-sm shadow-sm placeholder:text-muted-foreground focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-ring resize-none"
              placeholder="Ghi chú về khách hàng này..."
            />
          </div>
        </Card>

      </div>
    </main>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import Header from '@/components/layout/Header.vue'
import { Button, Card, Input, Select, Badge, Avatar, Skeleton } from '@/components/ui'
import { fetchCustomer, updateCustomer } from '@/api/customers'
import { formatPhone, formatDateTime, funnelLabel } from '@/lib/utils'
import type { Customer, FunnelStage } from '@/types'

const route    = useRoute()
const customer = ref<Customer | null>(null)
const loading  = ref(true)
const saving   = ref(false)

const form = reactive({ name: '', phone: '', funnelStage: 'cold' as FunnelStage, leadScore: 0, notes: '' })

function stageBadgeVariant(s: FunnelStage) {
  return ({ cold: 'info', warm: 'warning', hot: 'destructive', customer: 'success' } as const)[s]
}

onMounted(async () => {
  customer.value = await fetchCustomer(route.params.id as string).finally(() => { loading.value = false })
  if (customer.value) {
    Object.assign(form, {
      name: customer.value.name,
      phone: customer.value.phone,
      funnelStage: customer.value.funnelStage,
      leadScore: customer.value.leadScore,
      notes: customer.value.notes,
    })
  }
})

async function save() {
  saving.value = true
  await updateCustomer(route.params.id as string, { ...form }).finally(() => { saving.value = false })
  if (customer.value) Object.assign(customer.value, form)
}
</script>
