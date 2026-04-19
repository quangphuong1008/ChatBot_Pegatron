<template>
  <div class="flex flex-col overflow-hidden h-full">
    <Header :title="form.name || 'Fanpage'">
      <Button size="sm" variant="outline" @click="confirmDelete = true">Xóa</Button>
      <Button size="sm" @click="save" :disabled="saving">
        {{ saving ? 'Đang lưu...' : 'Lưu thay đổi' }}
      </Button>
    </Header>

    <main class="flex-1 overflow-y-auto p-6">
      <Skeleton v-if="loading" class="h-80 max-w-lg" />

      <form v-else @submit.prevent="save" class="max-w-lg space-y-5">

        <!-- Basic info -->
        <Card class="p-5 space-y-4">
          <h2 class="text-sm font-semibold">Thông tin cơ bản</h2>

          <div class="space-y-1.5">
            <label class="text-xs font-medium text-muted-foreground">Tên fanpage</label>
            <Input v-model="form.name" placeholder="Tên hiển thị" />
          </div>

          <div class="space-y-1.5">
            <label class="text-xs font-medium text-muted-foreground">Access Token</label>
            <Input v-model="form.accessToken" type="password" class="font-mono text-xs" placeholder="EAA..." />
            <p class="text-xs text-muted-foreground">Token được mã hóa, không hiển thị sau khi lưu.</p>
          </div>
        </Card>

        <!-- Bot config -->
        <Card class="p-5 space-y-4">
          <h2 class="text-sm font-semibold">Cấu hình Bot</h2>

          <!-- Toggle bot -->
          <div class="flex items-center justify-between">
            <div>
              <p class="text-sm font-medium">Bật bot</p>
              <p class="text-xs text-muted-foreground">Bot tự động trả lời tin nhắn từ khách</p>
            </div>
            <button
              type="button"
              role="switch"
              :aria-checked="form.botEnabled"
              @click="form.botEnabled = !form.botEnabled"
              :class="[
                'relative inline-flex h-6 w-11 cursor-pointer rounded-full transition-colors focus-visible:outline-none focus-visible:ring-2',
                form.botEnabled ? 'bg-primary' : 'bg-input',
              ]"
            >
              <span :class="[
                'pointer-events-none inline-block h-5 w-5 translate-y-0.5 rounded-full bg-background shadow-lg transition-transform',
                form.botEnabled ? 'translate-x-5.5' : 'translate-x-0.5',
              ]" />
            </button>
          </div>

          <Separator />

          <div class="space-y-1.5">
            <label class="text-xs font-medium text-muted-foreground">
              Thời gian nhường Admin (phút)
            </label>
            <Input v-model.number="form.handoffMinutes" type="number" min="1" max="1440" class="w-28" />
            <p class="text-xs text-muted-foreground">
              Bot sẽ im lặng trong {{ form.handoffMinutes }} phút sau khi admin tiếp quản.
            </p>
          </div>

          <div class="space-y-1.5">
            <label class="text-xs font-medium text-muted-foreground">
              SĐT nhóm Zalo telesale
            </label>
            <Input v-model="form.zaloNotifyPhone" placeholder="0901234567" />
            <p class="text-xs text-muted-foreground">
              Bot sẽ gửi thông báo lead mới đến số này qua Zalo.
            </p>
          </div>
        </Card>

      </form>
    </main>

    <!-- Delete confirm dialog -->
    <Dialog
      :open="confirmDelete"
      title="Xóa Fanpage?"
      description="Hành động này không thể hoàn tác. Tất cả dữ liệu liên quan sẽ bị xóa."
      @update:open="confirmDelete = $event"
    >
      <div class="flex justify-end gap-2 mt-4">
        <Button variant="outline" size="sm" @click="confirmDelete = false">Hủy</Button>
        <Button variant="destructive" size="sm" @click="doDelete" :disabled="deleting">
          {{ deleting ? 'Đang xóa...' : 'Xóa' }}
        </Button>
      </div>
    </Dialog>
  </div>
</template>

<script setup lang="ts">
import { reactive, ref, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import Header from '@/components/layout/Header.vue'
import { Button, Card, Input, Select, Skeleton, Separator, Dialog } from '@/components/ui'
import { fetchFanpage, updateFanpage, deleteFanpage } from '@/api/fanpages'
import { useToast } from '@/stores/toast'

const { success, error } = useToast()

const route   = useRoute()
const router  = useRouter()
const loading = ref(true)
const saving  = ref(false)
const deleting = ref(false)
const confirmDelete = ref(false)

const form = reactive({
  name: '', accessToken: '', botEnabled: true, handoffMinutes: 30, zaloNotifyPhone: '',
})

onMounted(async () => {
  const fp = await fetchFanpage(route.params.id as string).finally(() => { loading.value = false })
  if (fp) {
    Object.assign(form, {
      name: fp.name,
      accessToken: fp.accessToken ?? '',
      botEnabled: fp.botEnabled,
      handoffMinutes: fp.handoffMinutes,
      zaloNotifyPhone: fp.zaloNotifyPhone,
    })
  }
})

async function save() {
  saving.value = true
  try {
    await updateFanpage(route.params.id as string, { ...form })
    success('Đã lưu', 'Cấu hình fanpage đã được cập nhật.')
  } catch {
    error('Lỗi', 'Không thể lưu. Vui lòng thử lại.')
  } finally {
    saving.value = false
  }
}

async function doDelete() {
  deleting.value = true
  try {
    await deleteFanpage(route.params.id as string)
    router.replace('/fanpages')
  } catch {
    error('Lỗi', 'Không thể xóa fanpage.')
  } finally {
    deleting.value = false
    confirmDelete.value = false
  }
}
</script>
