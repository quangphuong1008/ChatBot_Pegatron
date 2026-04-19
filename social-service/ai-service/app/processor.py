"""
Processor chạy sau khi debounce timer kết thúc.

Luồng xử lý:
1) Lấy cấu hình fanpage từ backend
2) Chạy LangGraph để tạo phản hồi
3) Gửi tin nhắn về kênh (Messenger/Zalo)
4) Log tin nhắn bot vào DB backend
5) Nếu phát hiện số điện thoại thì tạo/cập nhật lead
"""

import asyncio
import logging

from app import backend_client, messenger_client
from app.graph.graph import graph
from app.graph.state import ChatState

logger = logging.getLogger(__name__)


async def handle(conv_id: str, messages: list[dict], context: dict) -> None:
    """
    Entry point được gọi từ debounce.push() khi hết thời gian chờ.

    Args:
        conv_id: khóa hội thoại (đồng thời là checkpoint key cho graph).
        messages: danh sách tin nhắn đã gom.
        context: thông tin khách/kênh được truyền từ endpoint /process.
    """
    logger.info("processor: conv=%s  messages=%d", conv_id, len(messages))

    # 1) Lấy config fanpage theo page_id bên ngoài (không dùng UUID nội bộ).
    fanpage_config = await backend_client.get_fanpage_config(context["external_page_id"])

    # 2) Khởi tạo state đầu vào cho graph.
    state: ChatState = {
        "conversation_id": conv_id,
        "customer_id": context["customer_id"],
        "customer_name": context["customer_name"],
        "fanpage_id": context["fanpage_id"],
        "channel": context["channel"],
        "sender_id": context["sender_id"],
        "messages": messages,
        "combined_text": "",
        "fanpage_config": fanpage_config,
        "detected_phone": "",
        "rag_provider": "",
        "rag_collection": "",
        "rag_context": "",
        "rag_chunks_count": 0,
        "response": "",
        "embedding_provider": "",
        "embedding_model": "",
        "embedding_dimensions": 0,
        "error": "",
    }

    # graph.invoke là sync, nên bọc qua to_thread để không chặn event loop.
    result: ChatState = await asyncio.to_thread(graph.invoke, state)

    response = result.get("response", "").strip()
    if not response:
        logger.warning("processor: empty response for conv=%s", conv_id)
        return

    channel = context["channel"]
    sender_id = context["sender_id"]
    page_id = context["external_page_id"]

    # 3) Gửi phản hồi cho người dùng.
    if channel == "messenger":
        await messenger_client.send_response(sender_id, page_id, response)
    else:
        # Chưa triển khai gửi Zalo ở service này.
        logger.info(
            "processor: Zalo send not yet implemented (conv=%s zaloId=%s)",
            conv_id,
            sender_id,
        )

    # 4) Ghi lại tin nhắn bot vào backend để lưu lịch sử hội thoại.
    await backend_client.log_bot_message(conv_id, response)

    # 5) Tự động tạo lead nếu có số điện thoại trong hội thoại.
    phone = result.get("detected_phone", "")
    if phone:
        logger.info("processor: phone detected=%s conv=%s", phone, conv_id)
        await backend_client.create_lead(
            customer_id=context["customer_id"],
            conv_id=conv_id,
            phone=phone,
            fanpage_id=context["fanpage_id"],
            funnel_stage="hot",
            note="Khach cung cap SDT trong hoi thoai",
        )
