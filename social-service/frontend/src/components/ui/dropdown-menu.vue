<script setup lang="ts">
import {
  DropdownMenuRoot,
  DropdownMenuTrigger,
  DropdownMenuPortal,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuLabel,
} from 'radix-vue'
import { cn } from '@/lib/utils'

export type MenuItem = {
  label: string
  icon?: object
  action?: () => void
  separator?: never
} | {
  separator: true
  label?: never
  icon?: never
  action?: never
}

const props = defineProps<{
  items: MenuItem[]
  align?: 'start' | 'end' | 'center'
  class?: string
}>()
</script>

<template>
  <DropdownMenuRoot>
    <DropdownMenuTrigger as-child>
      <slot />
    </DropdownMenuTrigger>

    <DropdownMenuPortal>
      <DropdownMenuContent
        :align="align ?? 'end'"
        :side-offset="4"
        :class="cn(
          'z-50 min-w-32 overflow-hidden rounded-md border bg-popover p-1 text-popover-foreground shadow-md',
          'data-[state=open]:animate-in data-[state=closed]:animate-out',
          'data-[state=closed]:fade-out-0 data-[state=open]:fade-in-0',
          'data-[state=closed]:zoom-out-95 data-[state=open]:zoom-in-95',
          props.class
        )"
      >
        <template v-for="(item, i) in items" :key="i">
          <DropdownMenuSeparator v-if="'separator' in item && item.separator" class="my-1 h-px bg-border" />
          <DropdownMenuItem
            v-else
            class="relative flex cursor-pointer select-none items-center gap-2 rounded-sm px-2 py-1.5 text-sm outline-none transition-colors hover:bg-accent hover:text-accent-foreground data-[disabled]:pointer-events-none data-[disabled]:opacity-50"
            @click="item.action?.()"
          >
            <component :is="item.icon" v-if="item.icon" class="h-4 w-4" />
            {{ item.label }}
          </DropdownMenuItem>
        </template>
      </DropdownMenuContent>
    </DropdownMenuPortal>
  </DropdownMenuRoot>
</template>
