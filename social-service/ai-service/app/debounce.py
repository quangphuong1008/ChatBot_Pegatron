"""
Bộ đệm debounce theo từng conversation (chạy trong asyncio).

Mỗi lần có message mới:
1) append vào buffer của conversation
2) hủy timer cũ (nếu có)
3) tạo timer mới
4) nếu im lặng đủ delay thì gom tất cả message và gọi handler

Lưu ý: hiện tại là in-memory, phù hợp chạy 1 worker.
"""

import asyncio
import logging
from collections import defaultdict
from typing import Awaitable, Callable

logger = logging.getLogger(__name__)

# Buffer: conversation_id -> danh sách message dict.
_buffers: dict[str, list[dict]] = defaultdict(list)

# Task timer đang hoạt động cho từng conversation.
_tasks: dict[str, asyncio.Task] = {}


async def push(
    conv_id: str,
    message: dict,
    context: dict,
    handler: Callable[[str, list[dict], dict], Awaitable[None]],
    delay: float = 3.0,
) -> None:
    """
    Thêm message vào buffer và reset countdown cho conversation tương ứng.
    Context giữ nguyên để truyền tiếp cho handler khi timer nổ.
    """
    _buffers[conv_id].append(message)

    # Nếu có timer cũ chưa chạy xong thì hủy để bắt đầu lại từ đầu.
    existing = _tasks.get(conv_id)
    if existing and not existing.done():
        existing.cancel()

    async def _fire() -> None:
        try:
            await asyncio.sleep(delay)
        except asyncio.CancelledError:
            return

        messages = _buffers.pop(conv_id, [])
        _tasks.pop(conv_id, None)

        if not messages:
            return

        logger.info("debounce: firing conv=%s messages=%d", conv_id, len(messages))
        try:
            await handler(conv_id, messages, context)
        except Exception:
            logger.exception("debounce: handler raised for conv=%s", conv_id)

    _tasks[conv_id] = asyncio.create_task(_fire())
