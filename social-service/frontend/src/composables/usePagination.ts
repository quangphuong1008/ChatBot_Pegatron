import { ref, computed } from 'vue'

/**
 * Simple server-side pagination helper.
 * Call `setPage(n)` after each load; pass `hasMore` = (results.length === pageSize).
 */
export function usePagination(pageSize = 20) {
  const page    = ref(1)
  const hasMore = ref(false)

  const offset  = computed(() => (page.value - 1) * pageSize)
  const hasPrev = computed(() => page.value > 1)

  function prev()  { if (hasPrev.value) page.value-- }
  function next()  { if (hasMore.value) page.value++ }
  function reset() { page.value = 1 }

  /** Call after each fetch: pass fetched array length to determine if more pages exist */
  function setHasMore(fetchedCount: number) {
    hasMore.value = fetchedCount === pageSize
  }

  return { page, offset, hasPrev, hasMore, prev, next, reset, setHasMore, pageSize }
}
