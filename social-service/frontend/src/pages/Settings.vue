<template>
  <div class="flex flex-col overflow-hidden h-full">
    <Header title="Cài đặt" />

    <main class="flex-1 overflow-y-auto p-6 space-y-4 max-w-xl">

      <!-- Account -->
      <Card class="p-5 space-y-4">
        <h2 class="text-sm font-semibold">Tài khoản</h2>
        <div class="flex items-center gap-4">
          <Avatar :fallback="user?.name?.[0]" size="lg" />
          <div>
            <p class="font-medium">{{ user?.name }}</p>
            <p class="text-sm text-muted-foreground">{{ user?.email }}</p>
          </div>
        </div>
        <Separator />
        <Button variant="outline" size="sm" @click="logout">
          <LogOut class="mr-2 h-4 w-4" />
          Đăng xuất
        </Button>
      </Card>

      <!-- Service info -->
      <Card class="p-5 space-y-3">
        <h2 class="text-sm font-semibold">Thông tin hệ thống</h2>
        <div class="space-y-2 text-sm">
          <div class="flex justify-between py-1 border-b">
            <span class="text-muted-foreground">Service</span>
            <span class="font-medium font-mono">social-service</span>
          </div>
          <div class="flex justify-between py-1 border-b">
            <span class="text-muted-foreground">Frontend port</span>
            <span class="font-medium font-mono">:5400</span>
          </div>
          <div class="flex justify-between py-1 border-b">
            <span class="text-muted-foreground">Backend port</span>
            <span class="font-medium font-mono">:1008</span>
          </div>
          <div class="flex justify-between py-1">
            <span class="text-muted-foreground">Phiên bản</span>
            <Badge variant="secondary">v0.1.0</Badge>
          </div>
        </div>
      </Card>

      <!-- Quick links -->
      <Card class="p-5 space-y-3">
        <h2 class="text-sm font-semibold">Liên kết nhanh</h2>
        <div class="space-y-2">
          <RouterLink
            v-for="link in quickLinks"
            :key="link.to"
            :to="link.to"
            class="flex items-center gap-3 rounded-md px-3 py-2 text-sm hover:bg-accent transition-colors"
          >
            <component :is="link.icon" class="h-4 w-4 text-muted-foreground" />
            {{ link.label }}
            <ChevronRight class="ml-auto h-4 w-4 text-muted-foreground" />
          </RouterLink>
        </div>
      </Card>

    </main>
  </div>
</template>

<script setup lang="ts">
import { useRouter, RouterLink } from 'vue-router'
import { LogOut, Radio, Users, PhoneCall, MessageSquare, ChevronRight } from 'lucide-vue-next'
import Header from '@/components/layout/Header.vue'
import { Button, Card, Badge, Avatar, Separator } from '@/components/ui'
import { getUser, clearAuth } from '@/lib/auth'

const user   = getUser()
const router = useRouter()

const quickLinks = [
  { to: '/fanpages',     label: 'Quản lý Fanpages',   icon: Radio },
  { to: '/customers',   label: 'Danh sách Khách hàng', icon: Users },
  { to: '/leads',       label: 'Leads cần telesale',  icon: PhoneCall },
  { to: '/conversations', label: 'Tất cả hội thoại',  icon: MessageSquare },
]

function logout() {
  clearAuth()
  router.push('/auth/callback')
}
</script>
