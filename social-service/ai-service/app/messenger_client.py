"""
Client gửi tin nhắn Facebook Messenger.

Chiến lược gửi:
- Cắt câu trả lời dài thành nhiều đoạn ngắn.
- Bật typing indicator trước từng đoạn.
- Delay theo độ dài đoạn để mô phỏng tốc độ gõ tự nhiên.
"""

import asyncio
import json
import logging
import re

import httpx

from app.config import get_settings

logger = logging.getLogger(__name__)

_FB_SEND_URL = "https://graph.facebook.com/v19.0/me/messages"

# Giả định tốc độ gõ để tính delay.
_CHARS_PER_SEC = 50
_MIN_DELAY = 0.6
_MAX_DELAY = 2.8


def _get_token(page_id: str) -> str:
    """Lấy page access token theo page_id."""
    tokens: dict = json.loads(get_settings().FB_PAGE_TOKENS)
    return tokens.get(page_id, "")


async def _send_action(psid: str, token: str, action: str) -> None:
    # sender_action: typing_on / typing_off / mark_seen.
    async with httpx.AsyncClient(timeout=10) as c:
        await c.post(
            _FB_SEND_URL,
            params={"access_token": token},
            json={"recipient": {"id": psid}, "sender_action": action},
        )


async def _send_text(psid: str, token: str, text: str) -> None:
    async with httpx.AsyncClient(timeout=10) as c:
        r = await c.post(
            _FB_SEND_URL,
            params={"access_token": token},
            json={"recipient": {"id": psid}, "message": {"text": text}},
        )
        if r.status_code >= 400:
            logger.warning("messenger send error %s: %s", r.status_code, r.text[:200])


def _split_response(text: str) -> list[str]:
    """
    Cắt 1 câu trả lời dài thành 2-4 đoạn tự nhiên.
    Ưu tiên tách theo dấu câu hoặc xuống dòng.
    """
    raw = re.split(r"(?<=[.!?…])\s+|\n{1,}", text.strip())
    sentences = [s.strip() for s in raw if s.strip()]

    if len(sentences) <= 3:
        return sentences

    # Gom lại tối đa khoảng 3 đoạn có độ dài tương đối cân bằng.
    total_chars = sum(len(s) for s in sentences)
    target = total_chars // 3
    chunks: list[str] = []
    current: list[str] = []
    current_len = 0

    for s in sentences:
        current.append(s)
        current_len += len(s)
        if current_len >= target and len(chunks) < 2:
            chunks.append(" ".join(current))
            current = []
            current_len = 0

    if current:
        chunks.append(" ".join(current))

    return [c for c in chunks if c]


async def send_response(psid: str, page_id: str, text: str) -> None:
    """
    Gửi tin nhắn text cho PSID theo từng đoạn có delay mô phỏng người thật.
    Nếu không có token cho page thì bỏ qua để không làm vỡ pipeline.
    """
    if not get_settings().SOCIAL_OUTBOUND_ENABLED:
        logger.info(
            "messenger_client: social outbound disabled - skip send (page_id=%s psid=%s)",
            page_id,
            psid,
        )
        return

    token = _get_token(page_id)
    if not token:
        logger.warning("messenger_client: no token for page_id=%s - skipping send", page_id)
        return

    chunks = _split_response(text)
    if not chunks:
        return

    for chunk in chunks:
        await _send_action(psid, token, "typing_on")
        delay = min(max(len(chunk) / _CHARS_PER_SEC, _MIN_DELAY), _MAX_DELAY)
        await asyncio.sleep(delay)
        await _send_text(psid, token, chunk)

        # Nghỉ ngắn giữa các đoạn để nhịp hội thoại tự nhiên.
        if chunk is not chunks[-1]:
            await asyncio.sleep(0.4)


async def send_image(psid: str, page_id: str, image_url: str) -> None:
    """Gửi ảnh qua attachment API của Messenger."""
    if not get_settings().SOCIAL_OUTBOUND_ENABLED:
        logger.info(
            "messenger_client: social outbound disabled - skip image send (page_id=%s psid=%s)",
            page_id,
            psid,
        )
        return

    token = _get_token(page_id)
    if not token:
        return
    async with httpx.AsyncClient(timeout=10) as c:
        await c.post(
            _FB_SEND_URL,
            params={"access_token": token},
            json={
                "recipient": {"id": psid},
                "message": {
                    "attachment": {
                        "type": "image",
                        "payload": {"url": image_url, "is_reusable": True},
                    }
                },
            },
        )
