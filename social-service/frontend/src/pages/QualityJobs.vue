<template>
  <div class="flex flex-col overflow-hidden h-full">
    <Header title="Đánh giá chất lượng">
      <Button size="sm" @click="openCreate">+ Tạo job</Button>
    </Header>

    <main class="flex-1 overflow-y-auto p-6 space-y-6">

      <!-- Settings card -->
      <Card class="p-5">
        <div class="flex items-center justify-between mb-4">
          <h2 class="text-sm font-semibold">Cài đặt AI</h2>
          <Button size="sm" variant="outline" @click="saveSettings" :disabled="savingSettings">
            {{ savingSettings ? 'Đang lưu...' : 'Lưu cài đặt' }}
          </Button>
        </div>
        <div class="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
          <div class="space-y-1.5">
            <label class="text-xs font-medium text-muted-foreground">Provider</label>
            <Select v-model="settings.ai_provider" class="w-full">
              <option value="claude">Claude (Anthropic)</option>
              <option value="gemini">Gemini (Google)</option>
            </Select>
          </div>
          <div class="space-y-1.5">
            <label class="text-xs font-medium text-muted-foreground">Model</label>
            <Input v-model="settings.ai_model" placeholder="claude-sonnet-4-6" />
          </div>
          <div class="space-y-1.5">
            <label class="text-xs font-medium text-muted-foreground">API Key</label>
            <Input v-model="settings.ai_api_key" type="password" placeholder="sk-ant-..." class="font-mono text-xs" />
          </div>
          <div class="space-y-1.5">
            <label class="text-xs font-medium text-muted-foreground">Batch mode</label>
            <Select v-model="settings.ai_batch_mode" class="w-full">
              <option value="true">Bật (gom nhiều cuộc/lần gọi)</option>
              <option value="false">Tắt (từng cuộc riêng)</option>
            </Select>
          </div>
          <div class="space-y-1.5">
            <label class="text-xs font-medium text-muted-foreground">Batch size</label>
            <Input v-model="settings.ai_batch_size" type="number" min="1" max="30" class="w-24" />
          </div>
          <div class="space-y-1.5">
            <label class="text-xs font-medium text-muted-foreground">Max tokens</label>
            <Input v-model="settings.ai_max_tokens" type="number" min="1024" class="w-28" />
          </div>
        </div>
      </Card>

      <!-- Jobs list -->
      <div>
        <h2 class="text-sm font-semibold mb-3">Danh sách jobs</h2>

        <div v-if="loading" class="space-y-2">
          <Skeleton v-for="i in 3" :key="i" class="h-16" />
        </div>

        <div v-else-if="jobs.length === 0" class="rounded-lg border border-dashed p-12 text-center text-sm text-muted-foreground">
          Chưa có job nào. Nhấn "+ Tạo job" để bắt đầu.
        </div>

        <div v-else class="space-y-2">
          <Card
            v-for="job in jobs"
            :key="job.id"
            class="p-4 hover:bg-accent/50 transition-colors"
          >
            <div class="flex items-center gap-3">
              <!-- Type badge -->
              <div :class="['flex h-9 w-9 flex-shrink-0 items-center justify-center rounded-lg text-[10px] font-bold text-white', jobTypeColor(job.jobType)]">
                {{ jobTypeShort(job.jobType) }}
              </div>

              <!-- Info -->
              <div class="flex-1 min-w-0">
                <div class="flex items-center gap-2 flex-wrap">
                  <RouterLink :to="`/quality/jobs/${job.id}`" class="font-medium text-sm hover:underline truncate">
                    {{ job.name }}
                  </RouterLink>
                  <Badge :variant="job.active ? 'success' : 'muted'" class="text-[10px]">
                    {{ job.active ? 'Đang bật' : 'Tắt' }}
                  </Badge>
                  <Badge variant="secondary" class="text-[10px]">{{ jobTypeLabel(job.jobType) }}</Badge>
                </div>
                <p class="text-xs text-muted-foreground mt-0.5">
                  <span v-if="job.scheduleType === 'cron'">🕐 {{ job.scheduleCron }}</span>
                  <span v-else>📌 Thủ công</span>
                  <span v-if="job.lastRunAt" class="ml-3">
                    Lần cuối: {{ formatDateTime(job.lastRunAt) }}
                    <Badge :variant="runStatusVariant(job.lastRunStatus)" class="ml-1 text-[10px]">
                      {{ job.lastRunStatus }}
                    </Badge>
                  </span>
                  <span v-else class="ml-3 text-muted-foreground/60">Chưa chạy</span>
                </p>
              </div>

              <!-- Actions -->
              <div class="flex items-center gap-1 flex-shrink-0">
                <Button size="sm" variant="outline" @click="runJob(job)" :disabled="running === job.id" title="Chạy ngay">
                  {{ running === job.id ? '...' : '▶' }}
                </Button>
                <Button size="sm" variant="ghost" @click="testJob(job)" title="Chạy thử 5 cuộc">
                  🧪
                </Button>
                <Button size="sm" variant="ghost" @click="openEdit(job)" title="Chỉnh sửa">
                  ✏️
                </Button>
                <Button size="sm" variant="ghost" @click="confirmDeleteJob = job" title="Xóa">
                  🗑
                </Button>
              </div>
            </div>
          </Card>
        </div>
      </div>
    </main>

    <!-- Create / Edit dialog -->
    <Dialog
      :open="showForm"
      :title="editJob ? 'Chỉnh sửa job' : 'Tạo job đánh giá'"
      @update:open="(v) => { if (!v) closeForm() }"
    >
      <form @submit.prevent="submitForm" class="space-y-4 max-h-[70vh] overflow-y-auto pr-1">

        <div class="grid grid-cols-2 gap-3">
          <div class="col-span-2 space-y-1.5">
            <label class="text-xs font-medium">Tên job</label>
            <Input v-model="form.name" placeholder="QC tháng 6" required />
          </div>

          <div class="space-y-1.5">
            <label class="text-xs font-medium">Loại đánh giá</label>
            <Select v-model="form.jobType" class="w-full" required :disabled="!!editJob">
              <option value="">Chọn loại</option>
              <option value="qc_analysis">QC Analysis</option>
              <option value="classification">Phân loại</option>
              <option value="bot_performance">Hiệu quả Bot</option>
            </Select>
          </div>

          <div class="space-y-1.5">
            <label class="text-xs font-medium">Lịch chạy</label>
            <Select v-model="form.scheduleType" class="w-full">
              <option value="manual">Thủ công</option>
              <option value="cron">Cron</option>
            </Select>
          </div>

          <div v-if="form.scheduleType === 'cron'" class="col-span-2 space-y-1.5">
            <label class="text-xs font-medium">Cron expression</label>
            <Input v-model="form.scheduleCron" placeholder="0 8 * * *" class="font-mono text-xs" />
            <p class="text-xs text-muted-foreground">Ví dụ: <code>0 8 * * *</code> = 8h sáng mỗi ngày</p>
          </div>
        </div>

        <!-- QC rules -->
        <div v-if="form.jobType === 'qc_analysis'" class="space-y-3">
          <div class="space-y-1.5">
            <label class="text-xs font-medium">Quy định CSKH <span class="text-muted-foreground">(Markdown)</span></label>
            <textarea
              v-model="form.rulesContent"
              rows="8"
              class="w-full rounded-md border bg-background px-3 py-2 text-xs font-mono focus:outline-none focus:ring-2 focus:ring-ring"
              placeholder="1. Nhân viên phải chào hỏi khách trong vòng 30 giây&#10;2. Không được dùng ngôn ngữ thô lỗ..."
            />
          </div>
          <div class="space-y-1.5">
            <label class="text-xs font-medium">Điều kiện bỏ qua <span class="text-muted-foreground">(tùy chọn)</span></label>
            <textarea
              v-model="form.skipConditions"
              rows="3"
              class="w-full rounded-md border bg-background px-3 py-2 text-xs font-mono focus:outline-none focus:ring-2 focus:ring-ring"
              placeholder="Bỏ qua nếu dưới 3 tin nhắn&#10;Bỏ qua nếu khách chỉ gửi hình ảnh"
            />
          </div>
        </div>

        <!-- Classification rules -->
        <div v-if="form.jobType === 'classification'" class="space-y-1.5">
          <label class="text-xs font-medium">Cấu hình phân loại <span class="text-muted-foreground">(JSON)</span></label>
          <textarea
            v-model="form.rulesConfig"
            rows="8"
            class="w-full rounded-md border bg-background px-3 py-2 text-xs font-mono focus:outline-none focus:ring-2 focus:ring-ring"
            placeholder='[{"name":"Hỏi giá","description":"Khách hỏi về giá sản phẩm"},...]'
          />
        </div>

        <!-- Bot performance: no extra config needed -->
        <div v-if="form.jobType === 'bot_performance'" class="rounded-lg bg-muted p-3 text-xs text-muted-foreground">
          Job sẽ tự động đánh giá chất lượng trả lời của Bot dựa trên 5 tiêu chí: hiểu intent, chính xác, tự nhiên, dẫn dắt, handoff đúng lúc.
        </div>

        <div class="flex items-center gap-2">
          <input id="active" type="checkbox" v-model="form.active" class="rounded" />
          <label for="active" class="text-xs font-medium cursor-pointer">Kích hoạt ngay</label>
        </div>

        <div class="flex justify-end gap-2 pt-2 border-t">
          <Button type="button" variant="outline" size="sm" @click="closeForm">Hủy</Button>
          <Button type="submit" size="sm" :disabled="saving">
            {{ saving ? 'Đang lưu...' : (editJob ? 'Lưu thay đổi' : 'Tạo job') }}
          </Button>
        </div>
      </form>
    </Dialog>

    <!-- Delete confirm -->
    <Dialog
      :open="!!confirmDeleteJob"
      title="Xóa job?"
      description="Lịch sử chạy và kết quả đánh giá sẽ không bị xóa."
      @update:open="(v) => { if (!v) confirmDeleteJob = null }"
    >
      <div class="flex justify-end gap-2 mt-4">
        <Button variant="outline" size="sm" @click="confirmDeleteJob = null">Hủy</Button>
        <Button variant="destructive" size="sm" @click="doDelete" :disabled="deleting">
          {{ deleting ? 'Đang xóa...' : 'Xóa' }}
        </Button>
      </div>
    </Dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { RouterLink } from 'vue-router'
import Header from '@/components/layout/Header.vue'
import { Button, Card, Badge, Skeleton, Separator, Dialog, Input, Select } from '@/components/ui'
import {
  fetchQualityJobs, createQualityJob, updateQualityJob, deleteQualityJob,
  triggerQualityJob, testQualityJob,
  fetchQualitySettings, updateQualitySettings,
} from '@/api/quality'
import { formatDateTime } from '@/lib/utils'
import { useToast } from '@/stores/toast'
import type { QualityJob, QualitySettings } from '@/types'

const { success, error } = useToast()

const jobs    = ref<QualityJob[]>([])
const loading = ref(true)
const running = ref<string | null>(null)
const saving  = ref(false)
const deleting = ref(false)
const savingSettings = ref(false)

const showForm = ref(false)
const editJob  = ref<QualityJob | null>(null)
const confirmDeleteJob = ref<QualityJob | null>(null)

const settings = reactive<QualitySettings>({
  ai_provider: 'claude', ai_model: 'claude-sonnet-4-6',
  ai_api_key: '', ai_batch_mode: 'true',
  ai_batch_size: '5', ai_max_tokens: '16384',
})

const form = reactive({
  name: '', jobType: '' as QualityJob['jobType'] | '',
  scheduleType: 'manual' as 'manual' | 'cron',
  scheduleCron: '', rulesContent: '', rulesConfig: '',
  skipConditions: '', active: true,
})

onMounted(async () => {
  const [s, j] = await Promise.all([
    fetchQualitySettings().catch(() => null),
    fetchQualityJobs().finally(() => { loading.value = false }),
  ])
  if (s) Object.assign(settings, s)
  jobs.value = j ?? []
})

function openCreate() {
  editJob.value = null
  Object.assign(form, {
    name: '', jobType: '', scheduleType: 'manual',
    scheduleCron: '', rulesContent: '', rulesConfig: '',
    skipConditions: '', active: true,
  })
  showForm.value = true
}

function openEdit(job: QualityJob) {
  editJob.value = job
  Object.assign(form, {
    name: job.name, jobType: job.jobType,
    scheduleType: job.scheduleType, scheduleCron: job.scheduleCron,
    rulesContent: job.rulesContent, rulesConfig: job.rulesConfig,
    skipConditions: job.skipConditions, active: job.active,
  })
  showForm.value = true
}

function closeForm() {
  showForm.value = false
  editJob.value = null
}

async function submitForm() {
  if (!form.jobType) return
  saving.value = true
  try {
    const payload: Partial<QualityJob> = {
      name: form.name, jobType: form.jobType as QualityJob['jobType'],
      scheduleType: form.scheduleType, scheduleCron: form.scheduleCron,
      rulesContent: form.rulesContent, rulesConfig: form.rulesConfig,
      skipConditions: form.skipConditions, active: form.active,
    }
    if (editJob.value) {
      const updated = await updateQualityJob(editJob.value.id, payload)
      const idx = jobs.value.findIndex(j => j.id === editJob.value!.id)
      if (idx !== -1) jobs.value[idx] = updated
      success('Đã cập nhật', form.name)
    } else {
      const created = await createQualityJob(payload)
      jobs.value.unshift(created)
      success('Đã tạo job', form.name)
    }
    closeForm()
  } catch {
    error('Lỗi', 'Không thể lưu job.')
  } finally {
    saving.value = false
  }
}

async function doDelete() {
  if (!confirmDeleteJob.value) return
  deleting.value = true
  try {
    await deleteQualityJob(confirmDeleteJob.value.id)
    jobs.value = jobs.value.filter(j => j.id !== confirmDeleteJob.value!.id)
    confirmDeleteJob.value = null
    success('Đã xóa job')
  } catch {
    error('Lỗi', 'Không thể xóa job.')
  } finally {
    deleting.value = false
  }
}

async function runJob(job: QualityJob) {
  running.value = job.id
  try {
    const res = await triggerQualityJob(job.id)
    success('Đã bắt đầu', `Run ID: ${res.run_id.slice(0, 8)}`)
  } catch {
    error('Lỗi', 'Không thể chạy job.')
  } finally {
    running.value = null
  }
}

async function testJob(job: QualityJob) {
  try {
    const res = await testQualityJob(job.id)
    success('Chạy thử 5 cuộc', `Run ID: ${res.run_id.slice(0, 8)}`)
  } catch {
    error('Lỗi', 'Không thể chạy thử.')
  }
}

async function saveSettings() {
  savingSettings.value = true
  try {
    await updateQualitySettings({ ...settings })
    success('Đã lưu cài đặt AI')
  } catch {
    error('Lỗi', 'Không thể lưu cài đặt.')
  } finally {
    savingSettings.value = false
  }
}

// ── Display helpers ───────────────────────────────────────────────────────────
function jobTypeLabel(t: string) {
  return { qc_analysis: 'QC Analysis', classification: 'Phân loại', bot_performance: 'Bot Score' }[t] ?? t
}
function jobTypeShort(t: string) {
  return { qc_analysis: 'QC', classification: 'CL', bot_performance: 'BOT' }[t] ?? '?'
}
function jobTypeColor(t: string) {
  return {
    qc_analysis: 'bg-red-500',
    classification: 'bg-violet-500',
    bot_performance: 'bg-blue-500',
  }[t] ?? 'bg-gray-400'
}
function runStatusVariant(s: string): 'success' | 'destructive' | 'warning' | 'muted' {
  return ({ success: 'success', error: 'destructive', running: 'warning', cancelled: 'muted' } as const)[s] ?? 'muted'
}
</script>
