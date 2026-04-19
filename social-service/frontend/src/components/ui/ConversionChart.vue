<template>
  <div class="relative h-48">
    <!-- Simple SVG bar chart — replace with a charting lib if needed -->
    <svg :viewBox="`0 0 ${width} ${height}`" class="w-full h-full" preserveAspectRatio="none">
      <g v-for="(point, i) in data.slice(-14)" :key="point.date">
        <!-- Leads bar -->
        <rect
          :x="barX(i)"
          :y="barY(point.leads)"
          :width="barW * 0.4"
          :height="barH(point.leads)"
          class="fill-muted"
          rx="2"
        />
        <!-- Converted bar -->
        <rect
          :x="barX(i) + barW * 0.45"
          :y="barY(point.converted)"
          :width="barW * 0.4"
          :height="barH(point.converted)"
          class="fill-primary"
          rx="2"
        />
      </g>
    </svg>
    <div class="mt-2 flex gap-4 text-xs text-muted-foreground">
      <span class="flex items-center gap-1"><span class="inline-block h-2 w-2 rounded bg-muted" /> Leads</span>
      <span class="flex items-center gap-1"><span class="inline-block h-2 w-2 rounded bg-primary" /> Chốt được</span>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import type { ConversionPoint } from '@/types'

const props = defineProps<{ data: ConversionPoint[] }>()

const width = 300
const height = 160
const padding = 8

const visible = computed(() => props.data.slice(-14))
const maxVal  = computed(() => Math.max(...visible.value.map(d => d.leads), 1))

const barW = computed(() => (width - padding * 2) / Math.max(visible.value.length, 1))

function barX(i: number) { return padding + i * barW.value }
function barY(v: number) { return padding + (1 - v / maxVal.value) * (height - padding * 2) }
function barH(v: number) { return (v / maxVal.value) * (height - padding * 2) }
</script>
