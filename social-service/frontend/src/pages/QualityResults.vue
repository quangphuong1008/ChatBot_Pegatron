<template>
  <div class="flex flex-col overflow-hidden h-full">
    <Header :title="run ? `Kết quả · ${run.id.slice(0, 8)}` : 'Kết quả đánh giá'">
      <Button size="sm" variant="ghost" @click="$router.back()">← Quay lại</Button>
      <Badge v-if="run" :variant="statusVariant(run.status)">{{ run.status }}</Badge>
    </Header>

    <main class="flex-1 overflow-y-auto p-6 space-y-5">
      <Skeleton v-if="loading" class="h-48" />

      <template v-else-if="run">

        <!-- Summary bar -->
        <div class="grid grid-cols-2 gap-3 sm:grid-cols-5">
          <Card class="p-4 text-center">
            <p class="text-2xl font-bold">{{ s.conversations_found }}</p>
            <p class="text-xs text-muted-foreground mt-1">Tìm thấy</p>
          </Card>
          <Card class="p-4 text-center">
            <p class="text-2xl font-bold">{{ s.conversations_analyzed }}</p>
            <p class="text-xs text-muted-foreground mt-1">Đã phân tích</p>
          </Card>
          <Card class="p-4 text-center">
            <p class="text-2xl font-bold text-green-600">{{ s.conversations_passed }}</p>
            <p class="text-xs text-muted-foreground mt-1">Đạt</p>
          </Card>
          <Card class="p-4 text-center">
            <p class="text-2xl font-bold text-red-500">{{ s.issues_found }}</p>
            <p class="text-xs text-muted-foreground mt-1">Issues</p>
          </Card>
          <Card class="p-4 text-center">
            <p class="text-2xl font-bold text-orange-500">{{ s.conversations_errors }}</p>
            <p class="text-xs text-muted-foreground mt-1">Lỗi AI</p>
          </Card>
        </div>

        <!-- Run meta -->
        <Card class="p-4 text-xs text-muted-foreground flex flex-wrap gap-4">
          <span>Bắt đầu: <strong>{{ formatDateTime(run.startedAt) }}</strong></span>
          <span v-if="run.finishedAt">Kết thúc: <strong>{{ formatDateTime(run.finishedAt) }}</strong></span>
          <span>Trigger: <strong>{{ run.triggeredBy }}</strong></span>
          <span v-if="run.errorMessage" class="text-destructive">{{ run.errorMessage }}</span>
        </Card>

        <!-- Filter tabs -->
        <div class="flex gap-1 border-b pb-0">
          <button
            v-for="tab in tabs"
            :key="tab.type"
            @click="activeTab = tab.type"
            :class="[
              'px-3 py-2 text-xs font-medium border-b-2 -mb-px transition-colors',
              activeTab === tab.type
                ? 'border-primary text-foreground'
                : 'border-transparent text-muted-foreground hover:text-foreground'
            ]"
          >
            {{ tab.label }}
            <span class="ml-1 rounded-full bg-muted px-1.5 text-[10px]">{{ tabCount(tab.type) }}</span>
          </button>
        </div>

        <!-- Results: conversation_evaluation -->
        <div v-if="activeTab === 'conversation_evaluation'" class="space-y-2">
          <div v-if="filteredResults.length === 0" class="py-8 text-center text-sm text-muted-foreground">
            Không có kết quả
          </div>
          <RouterLink
            v-for="r in filteredResults"
            :key="r.id"
            :to="`/conversations/${r.conversationId}`"
            class="block"
          >
            <Card class="p-4 hover:bg-accent/50 transition-colors">
              <div class="flex items-start gap-3">
                <VerdictBadge :verdict="r.verdict" />
                <div class="flex-1 min-w-0">
                  <div class="flex items-center gap-2">
                    <span class="text-xs font-mono text-muted-foreground">{{ r.conversationId.slice(0, 8) }}</span>
                    <span v-if="r.score > 0" class="text-xs font-semibold">{{ r.score }}/100</span>
                  </div>
                  <p v-if="r.evidence" class="mt-1 text-sm line-clamp-2">{{ r.evidence }}</p>
                </div>
                <span class="text-xs text-muted-foreground flex-shrink-0">›</span>
              </div>
            </Card>
          </RouterLink>
        </div>

        <!-- Results: qc_violation -->
        <div v-else-if="activeTab === 'qc_violation'" class="space-y-2">
          <div v-if="filteredResults.length === 0" class="py-8 text-center text-sm text-muted-foreground">
            Không có vi phạm
          </div>
          <Card v-for="r in filteredResults" :key="r.id" class="p-4">
            <div class="flex items-start gap-3">
              <VerdictBadge :verdict="r.verdict" />
              <div class="flex-1 min-w-0 space-y-1.5">
                <div class="flex flex-wrap items-center gap-2">
                  <span class="font-medium text-sm">{{ r.ruleName || 'Vi phạm' }}</span>
                  <RouterLink :to="`/conversations/${r.conversationId}`" class="text-xs font-mono text-muted-foreground hover:underline">
                    {{ r.conversationId.slice(0, 8) }}
                  </RouterLink>
                </div>
                <p v-if="r.evidence" class="text-xs bg-muted rounded px-2 py-1 font-mono line-clamp-2">
                  "{{ r.evidence }}"
                </p>
                <p v-if="r.explanation" class="text-xs text-muted-foreground">{{ r.explanation }}</p>
                <p v-if="r.suggestion" class="text-xs text-blue-600 dark:text-blue-400">💡 {{ r.suggestion }}</p>
              </div>
            </div>
          </Card>
        </div>

        <!-- Results: classification_tag -->
        <div v-else-if="activeTab === 'classification_tag'" class="space-y-2">
          <div v-if="filteredResults.length === 0" class="py-8 text-center text-sm text-muted-foreground">
            Không có nhãn phân loại
          </div>
          <Card v-for="r in filteredResults" :key="r.id" class="p-4">
            <div class="flex items-start gap-3">
              <Badge variant="secondary" class="text-xs flex-shrink-0">{{ r.ruleName }}</Badge>
              <div class="flex-1 min-w-0 space-y-1">
                <div class="flex items-center gap-2">
                  <RouterLink :to="`/conversations/${r.conversationId}`" class="text-xs font-mono text-muted-foreground hover:underline">
                    conv {{ r.conversationId.slice(0, 8) }}
                  </RouterLink>
                  <span v-if="tagConfidence(r) > 0" class="text-xs text-muted-foreground">
                    {{ (tagConfidence(r) * 100).toFixed(0) }}% confidence
                  </span>
                </div>
                <p v-if="r.evidence" class="text-xs text-muted-foreground line-clamp-1">{{ r.evidence }}</p>
              </div>
            </div>
          </Card>
        </div>

        <!-- Results: bot_score -->
        <div v-else-if="activeTab === 'bot_score'" class="space-y-2">
          <div v-if="filteredResults.length === 0" class="py-8 text-center text-sm text-muted-foreground">
            Không có kết quả bot
          </div>
          <Card v-for="r in filteredResults" :key="r.id" class="p-4">
            <div class="flex items-start gap-3">
              <div :class="['flex h-10 w-10 flex-shrink-0 items-center justify-center rounded-lg text-xs font-bold', r.score >= 70 ? 'bg-green-100 text-green-700' : 'bg-red-100 text-red-700']">
                {{ r.score }}
              </div>
              <div class="flex-1 min-w-0 space-y-1.5">
                <div class="flex items-center gap-2">
                  <VerdictBadge :verdict="r.verdict" />
                  <RouterLink :to="`/conversations/${r.conversationId}`" class="text-xs font-mono text-muted-foreground hover:underline">
                    {{ r.conversationId.slice(0, 8) }}
                  </RouterLink>
                </div>
                <p v-if="r.evidence" class="text-xs text-muted-foreground line-clamp-2">{{ r.evidence }}</p>
                <template v-if="botDetail(r) as any">
                  <div v-if="botDetail(r).strengths?.length" class="text-xs text-green-600">
                    ✓ {{ botDetail(r).strengths.slice(0, 2).join(' · ') }}
                  </div>
                  <div v-if="botDetail(r).weaknesses?.length" class="text-xs text-red-500">
                    ✗ {{ botDetail(r).weaknesses.slice(0, 2).join(' · ') }}
                  </div>
                </template>
              </div>
            </div>
          </Card>
        </div>

      </template>
    </main>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted, defineComponent } from 'vue'
import { useRoute, RouterLink } from 'vue-router'
import Header from '@/components/layout/Header.vue'
import { Button, Card, Badge, Skeleton } from '@/components/ui'
import { fetchQualityJobRun, fetchQualityResults } from '@/api/quality'
import { formatDateTime } from '@/lib/utils'
import type { QualityJobRun, QualityResult, QualityRunSummary } from '@/types'

const verdictLabels: Record<string, string> = {
  PASS: 'PASS', FAIL: 'FAIL', SKIP: 'SKIP',
  NGHIEM_TRONG: 'Nghiêm trọng', CAN_CAI_THIEN: 'Cần cải thiện',
}
const verdictCls: Record<string, string> = {
  PASS: 'bg-green-100 text-green-700', FAIL: 'bg-red-100 text-red-700',
  SKIP: 'bg-gray-100 text-gray-500', NGHIEM_TRONG: 'bg-red-100 text-red-700',
  CAN_CAI_THIEN: 'bg-yellow-100 text-yellow-700',
}

// Inline verdict badge component
const VerdictBadge = {
  props: ['verdict'],
  setup(props: { verdict: string }) {
    const label = computed(() => verdictLabels[props.verdict] ?? props.verdict)
    const cls   = computed(() => verdictCls[props.verdict] ?? 'bg-gray-100 text-gray-500')
    return { label, cls }
  },
  template: `<span :class="['inline-flex items-center rounded-full px-2 py-0.5 text-[10px] font-semibold', cls]">{{ label }}</span>`,
}

const route   = useRoute()
const runId   = route.params.runId as string

const run     = ref<QualityJobRun | null>(null)
const results = ref<QualityResult[]>([])
const loading = ref(true)
const activeTab = ref<QualityResult['resultType']>('conversation_evaluation')

const tabs = [
  { type: 'conversation_evaluation' as const, label: 'Tổng quan' },
  { type: 'qc_violation' as const,            label: 'Vi phạm' },
  { type: 'classification_tag' as const,      label: 'Phân loại' },
  { type: 'bot_score' as const,               label: 'Bot Score' },
]

onMounted(async () => {
  const [r, rs] = await Promise.all([
    fetchQualityJobRun(runId),
    fetchQualityResults(runId),
  ]).finally(() => { loading.value = false })
  run.value = r
  results.value = rs ?? []

  // Auto-select relevant tab
  if (results.value.some(r => r.resultType === 'qc_violation')) activeTab.value = 'qc_violation'
  else if (results.value.some(r => r.resultType === 'bot_score')) activeTab.value = 'bot_score'
  else if (results.value.some(r => r.resultType === 'classification_tag')) activeTab.value = 'classification_tag'
})

const s = computed<QualityRunSummary>(() => {
  try { return JSON.parse(run.value?.summary ?? '{}') } catch { return {} as QualityRunSummary }
})

const filteredResults = computed(() =>
  results.value.filter(r => r.resultType === activeTab.value)
)

function tabCount(type: string) {
  return results.value.filter(r => r.resultType === type).length
}

function statusVariant(s: string): 'success' | 'destructive' | 'warning' | 'muted' {
  return ({ success: 'success', error: 'destructive', running: 'warning', cancelled: 'muted' } as const)[s] ?? 'muted'
}

function tagConfidence(r: QualityResult) {
  try { return JSON.parse(r.detail)?.confidence ?? 0 } catch { return 0 }
}

function botDetail(r: QualityResult) {
  try { return JSON.parse(r.detail) } catch { return {} }
}
</script>
