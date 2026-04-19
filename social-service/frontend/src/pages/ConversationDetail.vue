<template>
  <div class="flex h-full flex-col overflow-hidden">
    <Header :title="conv ? `${conv.channel === 'messenger' ? 'Messenger' : 'Zalo'} · ${conv.id.slice(0, 8)}` : 'Hoi thoai'">
      <Button v-if="conv?.status === 'active'" size="sm" :disabled="handoffLoading" @click="takeover">
        Tiep quan
      </Button>
      <Button v-if="conv?.status === 'admin'" variant="outline" size="sm" :disabled="handoffLoading" @click="release">
        Tra ve Bot
      </Button>
      <Button v-if="conv && conv.status !== 'closed'" variant="outline" size="sm" :disabled="handoffLoading" @click="doClose">
        Dong
      </Button>
      <Badge v-if="conv" :variant="statusVariant(conv.status)">{{ statusLabel(conv.status) }}</Badge>

      <template v-if="botScore">
        <div
          :class="[
            'flex items-center gap-1 rounded-full px-2.5 py-1 text-xs font-semibold',
            botScore.score >= 70 ? 'bg-green-100 text-green-700' : 'bg-red-100 text-red-700',
          ]"
        >
          Bot {{ botScore.score }}/100
          <span class="font-normal opacity-75">{{ botScore.verdict }}</span>
        </div>
      </template>
    </Header>

    <main class="flex-1 space-y-3 overflow-y-auto p-6">
      <template v-if="loading">
        <div v-for="i in 5" :key="i" :class="['flex', i % 2 === 0 ? 'justify-end' : 'justify-start']">
          <Skeleton class="h-12 w-64" />
        </div>
      </template>

      <template v-else>
        <div v-for="msg in messages" :key="msg.id" :class="['flex', msg.role === 'user' ? 'justify-start' : 'justify-end']">
          <div
            :class="[
              'max-w-sm rounded-2xl px-4 py-2.5 text-sm shadow-sm',
              msg.role === 'user'
                ? 'rounded-tl-none bg-muted text-foreground'
                : msg.role === 'bot'
                  ? 'rounded-tr-none bg-primary text-primary-foreground'
                  : 'rounded-tr-none bg-yellow-100 text-yellow-900',
            ]"
          >
            <img
              v-if="msg.type === 'image' && resolveMediaUrl(msg)"
              :src="resolveMediaUrl(msg)!"
              class="mb-1 max-h-48 rounded-lg object-cover"
              :alt="msg.content"
            />

            <audio
              v-else-if="msg.type === 'audio' && resolveMediaUrl(msg)"
              :src="resolveMediaUrl(msg)!"
              controls
              preload="none"
              class="mb-1 w-64 max-w-full"
            />

            <div v-else-if="msg.type === 'audio'" class="text-xs opacity-80">Audio message</div>

            <p v-else>{{ msg.content }}</p>

            <p :class="['mt-1 text-[10px] opacity-60', msg.role !== 'user' ? 'text-right' : '']">
              {{ formatDateTime(msg.sentAt) }}
            </p>
          </div>
        </div>

        <p v-if="messages.length === 0" class="py-8 text-center text-sm text-muted-foreground">Chua co tin nhan nao</p>
      </template>
    </main>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import Header from '@/components/layout/Header.vue'
import { Badge, Button, Skeleton } from '@/components/ui'
import { closeConversation, fetchConversation, fetchMessages, handoffConversation } from '@/api/conversations'
import { fetchQualityResultsByConv } from '@/api/quality'
import { formatDateTime } from '@/lib/utils'
import type { Conversation, ConvStatus, Message, QualityResult } from '@/types'

const route = useRoute()
const conv = ref<Conversation | null>(null)
const messages = ref<Message[]>([])
const loading = ref(true)
const handoffLoading = ref(false)
const botScore = ref<{ score: number; verdict: string } | null>(null)
const id = route.params.id as string

function statusVariant(s: ConvStatus) {
  return ({ active: 'success', admin: 'warning', closed: 'muted' } as const)[s]
}

function statusLabel(s: ConvStatus) {
  return {
    active: 'Bot dang xu ly',
    admin: 'Admin tiep quan',
    closed: 'Da dong',
  }[s] ?? s
}

function resolveMediaUrl(msg: Message): string | null {
  if (msg.mediaUrl && isHttpUrl(msg.mediaUrl)) return msg.mediaUrl
  if (isHttpUrl(msg.content)) return msg.content
  return null
}

function isHttpUrl(v: string): boolean {
  if (!v) return false
  return v.startsWith('http://') || v.startsWith('https://')
}

onMounted(async () => {
  ;[conv.value, messages.value] = (await Promise.all([
    fetchConversation(id),
    fetchMessages(id),
  ]).finally(() => {
    loading.value = false
  })) as [Conversation, Message[]]

  if (conv.value?.status === 'closed') {
    loadBotScore()
  }
})

async function loadBotScore() {
  try {
    const results = await fetchQualityResultsByConv(id)
    const score = results?.find((r: QualityResult) => r.resultType === 'bot_score')
    if (score) botScore.value = { score: score.score, verdict: score.verdict }
  } catch {
    // ignore
  }
}

async function takeover() {
  handoffLoading.value = true
  await handoffConversation(id, 'takeover').finally(() => {
    handoffLoading.value = false
  })
  if (conv.value) conv.value.status = 'admin'
}

async function release() {
  handoffLoading.value = true
  await handoffConversation(id, 'release').finally(() => {
    handoffLoading.value = false
  })
  if (conv.value) conv.value.status = 'active'
}

async function doClose() {
  handoffLoading.value = true
  try {
    await closeConversation(id)
    if (conv.value) conv.value.status = 'closed'
    setTimeout(loadBotScore, 8000)
  } finally {
    handoffLoading.value = false
  }
}
</script>
