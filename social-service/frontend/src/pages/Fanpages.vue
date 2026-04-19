<template>
  <div class="flex flex-col overflow-hidden h-full">
    <Header title="Fanpages">
      <Button size="sm" @click="showCreate = true">+ Thêm fanpage</Button>
    </Header>

    <main class="flex-1 overflow-y-auto p-6">
      <!-- Loading -->
      <div v-if="loading" class="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <Skeleton v-for="i in 4" :key="i" class="h-36" />
      </div>

      <!-- Grid -->
      <div v-else class="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <RouterLink
          v-for="fp in fanpages"
          :key="fp.id"
          :to="`/fanpages/${fp.id}`"
          class="block"
        >
          <Card class="p-5 hover:bg-accent transition-colors cursor-pointer">
            <div class="flex items-center gap-3 mb-4">
              <div :class="[
                'flex h-10 w-10 flex-shrink-0 items-center justify-center rounded-xl text-white text-xs font-bold',
                fp.channel === 'messenger' ? 'bg-blue-500' : 'bg-sky-400'
              ]">
                {{ fp.channel === 'messenger' ? 'FB' : 'ZL' }}
              </div>
              <div class="min-w-0">
                <p class="font-semibold text-sm truncate">{{ fp.name }}</p>
                <p class="text-xs text-muted-foreground capitalize">{{ fp.channel }}</p>
              </div>
            </div>
            <Separator class="mb-3" />
            <div class="flex items-center justify-between text-xs">
              <Badge :variant="fp.botEnabled ? 'success' : 'muted'">
                {{ fp.botEnabled ? 'Bot bật' : 'Bot tắt' }}
              </Badge>
              <span class="text-muted-foreground">Handoff {{ fp.handoffMinutes }}p</span>
            </div>
          </Card>
        </RouterLink>

        <div v-if="fanpages.length === 0" class="col-span-full py-16 text-center text-sm text-muted-foreground">
          Chưa có fanpage nào. Nhấn "+ Thêm fanpage" để bắt đầu.
        </div>
      </div>
    </main>

    <!-- Create dialog -->
    <Dialog :open="showCreate" title="Thêm Fanpage" @update:open="showCreate = $event">
      <form @submit.prevent="createFanpage" class="space-y-4">
        <div class="space-y-1.5">
          <label class="text-xs font-medium">Tên fanpage</label>
          <Input v-model="form.name" placeholder="Fanpage bán hàng ABC" required />
        </div>
        <div class="space-y-1.5">
          <label class="text-xs font-medium">Kênh</label>
          <Select v-model="form.channel" class="w-full" required>
            <option value="">Chọn kênh</option>
            <option value="messenger">Facebook Messenger</option>
            <option value="zalo">Zalo OA</option>
          </Select>
        </div>
        <div class="space-y-1.5">
          <label class="text-xs font-medium">Page ID</label>
          <Input v-model="form.pageId" placeholder="123456789" required />
        </div>
        <div class="flex justify-end gap-2 pt-2">
          <Button type="button" variant="outline" size="sm" @click="showCreate = false">Hủy</Button>
          <Button type="submit" size="sm" :disabled="saving">
            {{ saving ? 'Đang lưu...' : 'Tạo' }}
          </Button>
        </div>
      </form>
    </Dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { RouterLink } from 'vue-router'
import Header from '@/components/layout/Header.vue'
import { Button, Card, Badge, Skeleton, Separator, Dialog, Input, Select } from '@/components/ui'
import { fetchFanpages, createFanpage as apiCreate } from '@/api/fanpages'
import { useToast } from '@/stores/toast'
import type { Fanpage } from '@/types'

const { success, error } = useToast()

const fanpages  = ref<Fanpage[]>([])
const loading   = ref(true)
const showCreate = ref(false)
const saving     = ref(false)

const form = reactive({ name: '', channel: '', pageId: '' })

onMounted(async () => {
  fanpages.value = await fetchFanpages().finally(() => { loading.value = false }) ?? []
})

async function createFanpage() {
  saving.value = true
  try {
    const created = await apiCreate({
      name: form.name,
      channel: form.channel as Fanpage['channel'],
      pageId: form.pageId,
      botEnabled: true,
      handoffMinutes: 30,
    })
    fanpages.value.unshift(created)
    showCreate.value = false
    Object.assign(form, { name: '', channel: '', pageId: '' })
    success('Đã tạo fanpage', created.name)
  } catch {
    error('Lỗi', 'Không thể tạo fanpage. Vui lòng thử lại.')
  } finally {
    saving.value = false
  }
}
</script>
