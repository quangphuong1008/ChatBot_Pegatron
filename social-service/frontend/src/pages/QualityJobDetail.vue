<template>
  <div class="flex flex-col overflow-hidden h-full">
    <Header :title="job?.name ?? 'Chi tiết job'">
      <Button size="sm" variant="outline" @click="save" :disabled="saving">
        {{ saving ? 'Đang lưu...' : 'Lưu' }}
      </Button>
      <Button size="sm" @click="runNow" :disabled="running">
        {{ running ? 'Đang chạy...' : '▶ Chạy ngay' }}
      </Button>
    </Header>

    <main class="flex-1 overflow-y-auto p-6 space-y-6">
      <Skeleton v-if="loading" class="h-64 max-w-2xl" />

      <template v-else-if="job">

        <!-- Job config -->
        <Card class="p-5 max-w-2xl space-y-4">
          <div class="flex items-center gap-3 mb-1">
            <div :class="['flex h-9 w-9 flex-shrink-0 items-center justify-center rounded-lg text-[10px] font-bold text-white', jobTypeColor(job.jobType)]">
              {{ jobTypeShort(job.jobType) }}
            </div>
            <div>
              <p class="font-semibold text-sm">{{ job.name }}</p>
              <p class="text-xs text-muted-foreground">{{ jobTypeLabel(job.jobType) }}</p>
            </div>
            <div class="ml-auto flex items-center gap-2">
              <label class="text-xs text-muted-foreground">Kích hoạt</label>
              <button
                type="button"
                role="switch"
                :aria-checked="form.active"
                @click="form.active = !form.active"
                :class="['relative inline-flex h-5 w-9 cursor-pointer rounded-full transition-colors', form.active ? 'bg-primary' : 'bg-input']"
              >
                <span :class="['pointer-events-none inline-block h-4 w-4 translate-y-0.5 rounded-full bg-background shadow transition-transform', form.active ? 'translate-x-4.5' : 'translate-x-0.5']" />
              </button>
            </div>
          </div>

          <Separator />

          <div class="grid grid-cols-2 gap-3">
            <div class="space-y-1.5">
              <label class="text-xs font-medium text-muted-foreground">Lịch chạy</label>
              <Select v-model="form.scheduleType" class="w-full">
                <option value="manual">Thủ công</option>
                <option value="cron">Cron</option>
              </Select>
            </div>
            <div v-if="form.scheduleType === 'cron'" class="space-y-1.5">
              <label class="text-xs font-medium text-muted-foreground">Cron expression</label>
              <Input v-model="form.scheduleCron" placeholder="0 8 * * *" class="font-mono text-xs" />
            </div>
          </div>

          <!-- QC rules -->
          <template v-if="job.jobType === 'qc_analysis'">
            <div class="space-y-1.5">
              <label class="text-xs font-medium text-muted-foreground">Quy định CSKH</label>
              <textarea
                v-model="form.rulesContent"
                rows="10"
                class="w-full rounded-md border bg-background px-3 py-2 text-xs font-mono focus:outline-none focus:ring-2 focus:ring-ring"
              />
            </div>
            <div class="space-y-1.5">
              <label class="text-xs font-medium text-muted-foreground">Điều kiện bỏ qua</label>
              <textarea
                v-model="form.skipConditions"
                rows="3"
                class="w-full rounded-md border bg-background px-3 py-2 text-xs font-mono focus:outline-none focus:ring-2 focus:ring-ring"
              />
            </div>
          </template>

          <!-- Classification rules -->
          <div v-else-if="job.jobType === 'classification'" class="space-y-1.5">
            <label class="text-xs font-medium text-muted-foreground">Cấu hình phân loại (JSON)</label>
            <textarea
              v-model="form.rulesConfig"
              rows="10"
              class="w-full rounded-md border bg-background px-3 py-2 text-xs font-mono focus:outline-none focus:ring-2 focus:ring-ring"
            />
          </div>

          <div v-else-if="job.jobType === 'bot_performance'" class="rounded-lg bg-muted p-3 text-xs text-muted-foreground">
            Bot performance sử dụng tiêu chí đánh giá cố định. Không cần cấu hình thêm.
          </div>
        </Card>

        <!-- Run history -->
        <div class="max-w-2xl">
          <div class="flex items-center justify-between mb-3">
            <h2 class="text-sm font-semibold">Lịch sử chạy</h2>
            <Button size="sm" variant="ghost" @click="loadRuns">↻ Làm mới</Button>
          </div>

          <div v-if="loadingRuns" class="space-y-2">
            <Skeleton v-for="i in 3" :key="i" class="h-14" />
          </div>

          <div v-else-if="runs.length === 0" class="rounded-lg border border-dashed p-8 text-center text-sm text-muted-foreground">
            Chưa có lần chạy nào. Nhấn "▶ Chạy ngay" để bắt đầu.
          </div>

          <div v-else class="space-y-2">
            <RouterLink
              v-for="run in runs"
              :key="run.id"
              :to="`/quality/runs/${run.id}`"
              class="block"
            >
              <Card class="p-3 hover:bg-accent/50 transition-colors">
                <div class="flex items-center gap-3">
                  <div :class="['h-2 w-2 flex-shrink-0 rounded-full', runDot(run.status)]" />
                  <div class="flex-1 min-w-0">
                    <div class="flex items-center gap-2">
                      <Badge :variant="runStatusVariant(run.status)" class="text-[10px]">
                        {{ run.status }}
                      </Badge>
                      <span class="text-xs text-muted-foreground">{{ run.triggeredBy }}</span>
                      <span v-if="run.status === 'running'" class="text-xs text-warning animate-pulse">● đang chạy</span>
                    </div>
                    <p class="text-xs text-muted-foreground mt-0.5">
                      {{ formatDateTime(run.startedAt) }}
                      <span v-if="run.finishedAt"> · {{ duration(run.startedAt, run.finishedAt) }}</span>
                      <span v-if="summary(run).conversations_found > 0" class="ml-2">
                        {{ summary(run).conversations_analyzed }}/{{ summary(run).conversations_found }} cuộc
                        · {{ summary(run).issues_found }} issues
                      </span>
                    </p>
                  </div>
                  <span class="text-xs text-muted-foreground">›</span>
                </div>
                <p v-if="run.errorMessage" class="mt-1 text-xs text-destructive truncate">{{ run.errorMessage }}</p>
              </Card>
            </RouterLink>
          </div>
        </div>
      </template>
    </main>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { useRoute, RouterLink } from 'vue-router'
import Header from '@/components/layout/Header.vue'
import { Button, Card, Badge, Skeleton, Separator, Input, Select } from '@/components/ui'
import {
  fetchQualityJob, updateQualityJob,
  fetchQualityJobRuns, triggerQualityJob,
} from '@/api/quality'
import { formatDateTime } from '@/lib/utils'
import { useToast } from '@/stores/toast'
import type { QualityJob, QualityJobRun, QualityRunSummary } from '@/types'

const { success, error } = useToast()
const route = useRoute()
const id    = route.params.id as string

const job        = ref<QualityJob | null>(null)
const runs       = ref<QualityJobRun[]>([])
const loading    = ref(true)
const loadingRuns = ref(true)
const saving     = ref(false)
const running    = ref(false)

const form = reactive({
  active: true, scheduleType: 'manual' as 'manual' | 'cron',
  scheduleCron: '', rulesContent: '', rulesConfig: '', skipConditions: '',
})

onMounted(async () => {
  const [j] = await Promise.all([
    fetchQualityJob(id).finally(() => { loading.value = false }),
    loadRuns(),
  ])
  job.value = j
  if (j) {
    Object.assign(form, {
      active: j.active, scheduleType: j.scheduleType, scheduleCron: j.scheduleCron,
      rulesContent: j.rulesContent, rulesConfig: j.rulesConfig, skipConditions: j.skipConditions,
    })
  }
})

async function loadRuns() {
  loadingRuns.value = true
  runs.value = await fetchQualityJobRuns(id).finally(() => { loadingRuns.value = false }) ?? []
}

async function save() {
  if (!job.value) return
  saving.value = true
  try {
    const updated = await updateQualityJob(id, { ...form })
    job.value = updated
    success('Đã lưu thay đổi')
  } catch {
    error('Lỗi', 'Không thể lưu job.')
  } finally {
    saving.value = false
  }
}

async function runNow() {
  running.value = true
  try {
    const res = await triggerQualityJob(id)
    success('Đã bắt đầu chạy', `Run ID: ${res.run_id.slice(0, 8)}`)
    setTimeout(loadRuns, 800)
  } catch {
    error('Lỗi', 'Không thể chạy job.')
  } finally {
    running.value = false
  }
}

function summary(run: QualityJobRun): QualityRunSummary {
  try { return JSON.parse(run.summary) } catch { return {} as QualityRunSummary }
}

function duration(start: string, end: string) {
  const s = Math.round((new Date(end).getTime() - new Date(start).getTime()) / 1000)
  return s < 60 ? `${s}s` : `${Math.round(s / 60)}m ${s % 60}s`
}

function jobTypeLabel(t: string) {
  return { qc_analysis: 'QC Analysis', classification: 'Phân loại', bot_performance: 'Bot Score' }[t] ?? t
}
function jobTypeShort(t: string) {
  return { qc_analysis: 'QC', classification: 'CL', bot_performance: 'BOT' }[t] ?? '?'
}
function jobTypeColor(t: string) {
  return { qc_analysis: 'bg-red-500', classification: 'bg-violet-500', bot_performance: 'bg-blue-500' }[t] ?? 'bg-gray-400'
}
function runStatusVariant(s: string): 'success' | 'destructive' | 'warning' | 'muted' {
  return ({ success: 'success', error: 'destructive', running: 'warning', cancelled: 'muted' } as const)[s] ?? 'muted'
}
function runDot(s: string) {
  return { success: 'bg-green-500', error: 'bg-red-500', running: 'bg-yellow-400 animate-pulse', cancelled: 'bg-gray-400' }[s] ?? 'bg-gray-400'
}
</script>
