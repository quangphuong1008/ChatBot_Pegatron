"""
HTTP client gọi các endpoint /internal/* của backend Go.
Tất cả request dùng header X-Internal-Key để xác thực nội bộ.
"""

import logging

import httpx

from app.config import get_settings

logger = logging.getLogger(__name__)


def _headers() -> dict:
    # Header chuẩn cho mọi call internal.
    return {
        "X-Internal-Key": get_settings().INTERNAL_API_KEY,
        "Content-Type": "application/json",
    }


def _base() -> str:
    return get_settings().BACKEND_URL


async def log_bot_message(conv_id: str, content: str, media_url: str = "") -> None:
    """POST /internal/messages: lưu tin nhắn bot vào hội thoại."""
    async with httpx.AsyncClient(timeout=10) as c:
        r = await c.post(
            f"{_base()}/internal/messages",
            json={
                "conversationId": conv_id,
                "role": "bot",
                "type": "text",
                "content": content,
                "mediaUrl": media_url,
            },
            headers=_headers(),
        )
        if r.status_code >= 400:
            logger.warning("log_bot_message: %s %s", r.status_code, r.text)


async def create_lead(
    customer_id: str,
    conv_id: str,
    phone: str,
    fanpage_id: str = "",
    funnel_stage: str = "hot",
    note: str = "",
) -> None:
    """POST /internal/leads: tạo hoặc cập nhật lead theo khách hàng."""
    async with httpx.AsyncClient(timeout=10) as c:
        r = await c.post(
            f"{_base()}/internal/leads",
            json={
                "customerId": customer_id,
                "fanpageId": fanpage_id,
                "conversationId": conv_id,
                "phone": phone,
                "funnelStage": funnel_stage,
                "note": note,
            },
            headers=_headers(),
        )
        if r.status_code >= 400:
            logger.warning("create_lead: %s %s", r.status_code, r.text)


async def get_fanpage_config(external_page_id: str) -> dict:
    """
    GET /internal/fanpages/config?pageId=<external_page_id>
    Trả về cấu hình fanpage (name/accessToken/botEnabled...).
    """
    async with httpx.AsyncClient(timeout=10) as c:
        r = await c.get(
            f"{_base()}/internal/fanpages/config",
            params={"pageId": external_page_id},
            headers=_headers(),
        )
        if r.status_code == 200:
            return r.json()
    return {}


async def update_customer(customer_id: str, data: dict) -> None:
    """PUT /internal/customers/{id}: cập nhật thông tin khách hàng."""
    async with httpx.AsyncClient(timeout=10) as c:
        r = await c.put(
            f"{_base()}/internal/customers/{customer_id}",
            json=data,
            headers=_headers(),
        )
        if r.status_code >= 400:
            logger.warning("update_customer: %s %s", r.status_code, r.text)


async def send_facebook_reply(
    external_page_id: str,
    recipient_psid: str,
    text: str,
    conversation_id: str = "",
    role: str = "bot",
) -> bool:
    """
    POST /internal/facebook/reply: để backend gửi ra Facebook Messenger.
    Backend sẽ chịu trách nhiệm gọi Graph API và log message vào hội thoại.
    """
    async with httpx.AsyncClient(timeout=10) as c:
        r = await c.post(
            f"{_base()}/internal/facebook/reply",
            json={
                "externalPageId": external_page_id,
                "recipientPsid": recipient_psid,
                "text": text,
                "conversationId": conversation_id,
                "role": role,
            },
            headers=_headers(),
        )
        if r.status_code >= 400:
            logger.warning("send_facebook_reply: %s %s", r.status_code, r.text)
            return False
    return True
