<template>
  <aside class="flex h-full w-60 flex-col border-r bg-card">

    <!-- Logo -->
    <div class="flex h-14 items-center gap-2.5 border-b px-4">
      <div class="flex h-7 w-7 items-center justify-center rounded-lg bg-primary text-primary-foreground text-xs font-bold select-none">
        SB
      </div>
      <span class="font-semibold text-sm">Social Bot</span>
      <Badge variant="secondary" class="ml-auto text-[10px] px-1.5 py-0">Admin</Badge>
    </div>

    <!-- Nav groups -->
    <nav class="flex-1 overflow-y-auto px-2 py-3 space-y-1">

      <!-- Main -->
      <p class="px-3 mb-1 text-[10px] font-semibold uppercase tracking-widest text-muted-foreground">
        Chính
      </p>
      <SidebarLink
        v-for="item in mainNav"
        :key="item.to"
        v-bind="item"
      />

      <Separator class="my-3" />

      <!-- Quality -->
      <p class="px-3 mb-1 text-[10px] font-semibold uppercase tracking-widest text-muted-foreground">
        Chất lượng
      </p>
      <SidebarLink
        v-for="item in qualityNav"
        :key="item.to"
        v-bind="item"
      />

      <Separator class="my-3" />

      <!-- Config -->
      <p class="px-3 mb-1 text-[10px] font-semibold uppercase tracking-widest text-muted-foreground">
        Cấu hình
      </p>
      <SidebarLink
        v-for="item in configNav"
        :key="item.to"
        v-bind="item"
      />
    </nav>

    <!-- User footer -->
    <div class="border-t p-2">
      <DropdownMenu :items="userMenuItems">
        <button
          class="flex w-full items-center gap-2 rounded-md px-2 py-1.5 text-sm hover:bg-accent transition-colors"
        >
          <Avatar :fallback="userInitial" size="sm" />
          <div class="flex-1 min-w-0 text-left">
            <p class="truncate text-sm font-medium leading-none">{{ user?.name }}</p>
            <p class="truncate text-xs text-muted-foreground mt-0.5">{{ user?.email }}</p>
          </div>
          <ChevronsUpDown class="h-4 w-4 text-muted-foreground flex-shrink-0" />
        </button>
      </DropdownMenu>
    </div>
  </aside>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { useRouter } from 'vue-router'
import {
  LayoutDashboard, MessageSquare, Users, PhoneCall,
  Radio, Settings, LogOut, ChevronsUpDown, Image, ShieldCheck,
} from 'lucide-vue-next'
import { Badge, Separator, Avatar, DropdownMenu } from '@/components/ui'
import SidebarLink from './SidebarLink.vue'
import { getUser, clearAuth } from '@/lib/auth'

const user   = getUser()
const router = useRouter()

const userInitial = computed(() => user?.name?.[0]?.toUpperCase() ?? 'U')

const mainNav = [
  { to: '/',              label: 'Dashboard',   icon: LayoutDashboard },
  { to: '/conversations', label: 'Hội thoại',   icon: MessageSquare },
  { to: '/customers',     label: 'Khách hàng',  icon: Users },
  { to: '/leads',         label: 'Leads',        icon: PhoneCall },
]

const qualityNav = [
  { to: '/quality/jobs', label: 'Đánh giá chất lượng', icon: ShieldCheck },
]

const configNav = [
  { to: '/fanpages',  label: 'Fanpages',     icon: Radio },
  { to: '/media',     label: 'Media Library', icon: Image },
  { to: '/settings',  label: 'Cài đặt',       icon: Settings },
]

const userMenuItems = [
  { label: 'Cài đặt', icon: Settings,  action: () => router.push('/settings') },
  { separator: true as const },
  { label: 'Đăng xuất', icon: LogOut, action: () => { clearAuth(); router.push('/auth/callback') } },
]
</script>
