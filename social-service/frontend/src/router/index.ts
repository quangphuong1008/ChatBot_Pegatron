import { createRouter, createWebHistory } from 'vue-router'
import { isAuthenticated, redirectToCore } from '@/lib/auth'

const coreUrl = (import.meta.env.VITE_CORE_URL ?? '').trim()
const skipAuthInDev = import.meta.env.DEV && !coreUrl

const router = createRouter({
  history: createWebHistory(),
  routes: [
    // Public
    {
      path: '/auth/callback',
      component: () => import('@/pages/AuthCallback.vue'),
    },

    // Protected
    {
      path: '/',
      component: () => import('@/components/layout/AppShell.vue'),
      beforeEnter: () => {
        if (skipAuthInDev) return true
        if (!isAuthenticated()) {
          if (redirectToCore()) return false
          return { path: '/auth/callback' }
        }
      },
      children: [
        { path: '',              component: () => import('@/pages/Dashboard.vue') },
        { path: 'conversations', component: () => import('@/pages/Conversations.vue') },
        { path: 'conversations/:id', component: () => import('@/pages/ConversationDetail.vue') },
        { path: 'customers',     component: () => import('@/pages/Customers.vue') },
        { path: 'customers/:id', component: () => import('@/pages/CustomerDetail.vue') },
        { path: 'leads',         component: () => import('@/pages/Leads.vue') },
        { path: 'fanpages',      component: () => import('@/pages/Fanpages.vue') },
        { path: 'fanpages/:id',  component: () => import('@/pages/FanpageDetail.vue') },
        { path: 'media',         component: () => import('@/pages/MediaLibrary.vue') },
        { path: 'settings',      component: () => import('@/pages/Settings.vue') },
        { path: 'quality/jobs',           component: () => import('@/pages/QualityJobs.vue') },
        { path: 'quality/jobs/:id',       component: () => import('@/pages/QualityJobDetail.vue') },
        { path: 'quality/runs/:runId',    component: () => import('@/pages/QualityResults.vue') },
        { path: ':pathMatch(.*)*', redirect: '/' },
      ],
    },
  ],
})

export default router
