import { type ClassValue, clsx } from 'clsx'
import { twMerge } from 'tailwind-merge'

export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs))
}

export function formatDate(dateStr: string | Date): string {
  const d = new Date(dateStr)
  return d.toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit', year: 'numeric' })
}

export function formatDateTime(dateStr: string | Date): string {
  const d = new Date(dateStr)
  return d.toLocaleString('vi-VN', {
    day: '2-digit', month: '2-digit', year: 'numeric',
    hour: '2-digit', minute: '2-digit',
  })
}

export function formatPhone(phone: string): string {
  // 0901234567 → 090 123 4567
  return phone.replace(/(\d{3})(\d{3})(\d{4})/, '$1 $2 $3')
}

export function funnelLabel(stage: string): string {
  const map: Record<string, string> = {
    cold: 'Lạnh', warm: 'Ấm', hot: 'Nóng', customer: 'Khách hàng',
  }
  return map[stage] ?? stage
}

export function leadStatusLabel(status: string): string {
  const map: Record<string, string> = {
    pending: 'Chờ gọi', contacted: 'Đã liên hệ', converted: 'Chốt được', lost: 'Bỏ qua',
  }
  return map[status] ?? status
}
