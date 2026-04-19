<script setup lang="ts">
import { computed } from 'vue'
import { cva, type VariantProps } from 'class-variance-authority'
import { cn } from '@/lib/utils'

const variants = cva(
  'inline-flex items-center rounded-full border px-2.5 py-0.5 text-xs font-semibold transition-colors',
  {
    variants: {
      variant: {
        default:     'border-transparent bg-primary text-primary-foreground',
        secondary:   'border-transparent bg-secondary text-secondary-foreground',
        destructive: 'border-transparent bg-destructive text-white',
        outline:     'text-foreground',
        success:     'border-transparent bg-green-100 text-green-800',
        warning:     'border-transparent bg-yellow-100 text-yellow-800',
        info:        'border-transparent bg-blue-100 text-blue-800',
        muted:       'border-transparent bg-muted text-muted-foreground',
      },
    },
    defaultVariants: { variant: 'default' },
  },
)

type Variants = VariantProps<typeof variants>

const props = defineProps<{
  variant?: Variants['variant']
  class?: string
}>()

const cls = computed(() => cn(variants({ variant: props.variant }), props.class))
</script>

<template>
  <span :class="cls"><slot /></span>
</template>
