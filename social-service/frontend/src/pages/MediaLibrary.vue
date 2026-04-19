<template>
  <div class="flex flex-col overflow-hidden h-full">
    <Header title="Media Library">
      <Select v-model="filterCategory" class="w-44">
        <option value="">Tất cả loại</option>
        <option value="product">Sản phẩm</option>
        <option value="feedback">Feedback</option>
        <option value="certificate">Chứng nhận</option>
        <option value="price_card">Bảng giá</option>
      </Select>
      <Button size="sm" @click="showUpload = true">+ Thêm media</Button>
    </Header>

    <main class="flex-1 overflow-y-auto p-6">

      <!-- Empty state -->
      <div
        v-if="!loading && items.length === 0"
        class="flex flex-col items-center justify-center rounded-xl border-2 border-dashed py-20 text-center"
      >
        <ImageIcon class="mb-3 h-10 w-10 text-muted-foreground/50" />
        <p class="font-medium text-sm">Chưa có media nào</p>
        <p class="mt-1 text-xs text-muted-foreground">Thêm ảnh sản phẩm, feedback, bảng giá để bot tự động gửi</p>
        <Button size="sm" class="mt-4" @click="showUpload = true">+ Thêm ngay</Button>
      </div>

      <!-- Loading grid -->
      <div v-else-if="loading" class="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4 xl:grid-cols-5">
        <Skeleton v-for="i in 10" :key="i" class="aspect-square rounded-xl" />
      </div>

      <!-- Media grid -->
      <div v-else class="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4 xl:grid-cols-5">
        <div
          v-for="item in items"
          :key="item.id"
          class="group relative overflow-hidden rounded-xl border bg-card"
        >
          <!-- Thumbnail -->
          <div class="aspect-square overflow-hidden bg-muted">
            <img
              v-if="isImage(item.mimeType)"
              :src="item.url"
              :alt="item.name"
              class="h-full w-full object-cover transition-transform group-hover:scale-105"
              @error="($event.target as HTMLImageElement).parentElement!.innerHTML = fallbackIcon"
            />
            <div v-else class="flex h-full w-full items-center justify-center">
              <FileIcon class="h-10 w-10 text-muted-foreground" />
            </div>
          </div>

          <!-- Overlay controls (hover) -->
          <div class="absolute inset-0 flex flex-col justify-end bg-gradient-to-t from-black/60 to-transparent opacity-0 transition-opacity group-hover:opacity-100 p-2">
            <div class="flex items-end justify-between gap-2">
              <div class="min-w-0">
                <p class="truncate text-xs font-medium text-white">{{ item.name }}</p>
                <Badge :variant="categoryVariant(item.category)" class="mt-0.5 text-[10px]">
                  {{ categoryLabel(item.category) }}
                </Badge>
              </div>
              <button
                class="flex-shrink-0 rounded-md bg-white/20 p-1.5 text-white backdrop-blur hover:bg-destructive transition-colors"
                @click.stop="confirmRemove(item)"
              >
                <Trash2 class="h-3.5 w-3.5" />
              </button>
            </div>
          </div>
        </div>
      </div>
    </main>

    <!-- Upload dialog -->
    <Dialog :open="showUpload" title="Thêm Media" @update:open="showUpload = $event">
      <form @submit.prevent="submitUpload" class="space-y-4">

        <div class="space-y-1.5">
          <label class="text-xs font-medium">Tên media</label>
          <Input v-model="uploadForm.name" placeholder="Ảnh sản phẩm A - góc 1" required />
        </div>

        <div class="grid grid-cols-2 gap-3">
          <div class="space-y-1.5">
            <label class="text-xs font-medium">Loại</label>
            <Select v-model="uploadForm.category" class="w-full" required>
              <option value="">Chọn loại</option>
              <option value="product">Sản phẩm</option>
              <option value="feedback">Feedback</option>
              <option value="certificate">Chứng nhận</option>
              <option value="price_card">Bảng giá</option>
            </Select>
          </div>
          <div class="space-y-1.5">
            <label class="text-xs font-medium">MIME type</label>
            <Select v-model="uploadForm.mimeType" class="w-full">
              <option value="image/jpeg">image/jpeg</option>
              <option value="image/png">image/png</option>
              <option value="image/webp">image/webp</option>
              <option value="application/pdf">application/pdf</option>
            </Select>
          </div>
        </div>

        <div class="space-y-1.5">
          <label class="text-xs font-medium">URL</label>
          <Input v-model="uploadForm.url" type="url" placeholder="https://res.cloudinary.com/..." required />
          <!-- Preview -->
          <div v-if="uploadForm.url && isImage(uploadForm.mimeType)" class="mt-2 overflow-hidden rounded-lg border aspect-video w-full bg-muted">
            <img :src="uploadForm.url" class="h-full w-full object-contain" alt="Preview" @error="previewError = true" />
          </div>
          <p v-if="previewError" class="text-xs text-destructive">Không load được ảnh từ URL này</p>
        </div>

        <div class="space-y-1.5">
          <label class="text-xs font-medium">Tags <span class="text-muted-foreground">(phân cách bằng dấu phẩy)</span></label>
          <Input v-model="tagsInput" placeholder="hài lòng, 5 sao, trước sau" />
        </div>

        <!-- URL preview bar -->
        <div v-if="uploadForm.url" class="flex items-center gap-2 rounded-md border px-3 py-2 text-xs text-muted-foreground">
          <LinkIcon class="h-3.5 w-3.5 flex-shrink-0" />
          <span class="truncate">{{ uploadForm.url }}</span>
          <a :href="uploadForm.url" target="_blank" rel="noopener" class="ml-auto flex-shrink-0 text-primary hover:underline">
            Mở
          </a>
        </div>

        <div class="flex justify-end gap-2 pt-1">
          <Button type="button" variant="outline" size="sm" @click="showUpload = false">Hủy</Button>
          <Button type="submit" size="sm" :disabled="uploading">
            {{ uploading ? 'Đang lưu...' : 'Thêm' }}
          </Button>
        </div>
      </form>
    </Dialog>

    <!-- Delete confirm dialog -->
    <Dialog
      :open="!!deleteTarget"
      :title="`Xóa &quot;${deleteTarget?.name}&quot;?`"
      description="Hành động này không thể hoàn tác."
      @update:open="(v) => { if (!v) deleteTarget = null }"
    >
      <div class="flex justify-end gap-2 mt-4">
        <Button variant="outline" size="sm" @click="deleteTarget = null">Hủy</Button>
        <Button variant="destructive" size="sm" @click="doDelete" :disabled="deleting">
          {{ deleting ? 'Đang xóa...' : 'Xóa' }}
        </Button>
      </div>
    </Dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, watch, onMounted } from 'vue'
import { Image as ImageIcon, FileIcon, Trash2, Link as LinkIcon } from 'lucide-vue-next'
import Header from '@/components/layout/Header.vue'
import { Button, Select, Input, Skeleton, Badge, Dialog } from '@/components/ui'
import { fetchMedia, createMedia, deleteMedia } from '@/api/media'
import { useToast } from '@/stores/toast'
import type { MediaItem, MediaCategory } from '@/types'

const { success, error: toastError } = useToast()

const items          = ref<MediaItem[]>([])
const loading        = ref(true)
const filterCategory = ref('')
const showUpload     = ref(false)
const uploading      = ref(false)
const deleteTarget   = ref<MediaItem | null>(null)
const deleting       = ref(false)
const previewError   = ref(false)
const tagsInput      = ref('')

const uploadForm = reactive({
  name: '', category: '' as MediaCategory | '', url: '', mimeType: 'image/jpeg',
})

const fallbackIcon = `<div class="flex h-full w-full items-center justify-center bg-muted"><svg xmlns="http://www.w3.org/2000/svg" class="h-10 w-10 text-muted-foreground" fill="none" viewBox="0 0 24 24" stroke="currentColor"><path stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5" d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" /></svg></div>`

const categoryLabel = (c: MediaCategory) => ({
  product: 'Sản phẩm', feedback: 'Feedback', certificate: 'Chứng nhận', price_card: 'Bảng giá',
})[c] ?? c

const categoryVariant = (c: MediaCategory) => ({
  product: 'info', feedback: 'success', certificate: 'warning', price_card: 'secondary',
} as const)[c]

const isImage = (mime: string) => mime.startsWith('image/')

async function load() {
  loading.value = true
  items.value = await fetchMedia({ category: filterCategory.value }).finally(() => { loading.value = false }) ?? []
}

watch(filterCategory, load)
onMounted(load)

watch(() => uploadForm.url, () => { previewError.value = false })

async function submitUpload() {
  if (!uploadForm.category) return
  uploading.value = true
  try {
    const tags = tagsInput.value.split(',').map(t => t.trim()).filter(Boolean)
    const created = await createMedia({ ...uploadForm, tags, category: uploadForm.category as MediaCategory })
    items.value.unshift(created)
    showUpload.value = false
    Object.assign(uploadForm, { name: '', category: '', url: '', mimeType: 'image/jpeg' })
    tagsInput.value = ''
    success('Đã thêm media', created.name)
  } catch {
    toastError('Thêm thất bại', 'Kiểm tra lại URL hoặc kết nối.')
  } finally {
    uploading.value = false
  }
}

function confirmRemove(item: MediaItem) {
  deleteTarget.value = item
}

async function doDelete() {
  if (!deleteTarget.value) return
  deleting.value = true
  try {
    await deleteMedia(deleteTarget.value.id)
    items.value = items.value.filter(i => i.id !== deleteTarget.value!.id)
    success('Đã xóa', deleteTarget.value.name)
    deleteTarget.value = null
  } catch {
    toastError('Xóa thất bại', 'Thử lại sau.')
  } finally {
    deleting.value = false
  }
}
</script>
