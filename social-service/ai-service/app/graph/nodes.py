from __future__ import annotations

"""
Các node trong LangGraph pipeline.
Thứ tự chạy: combine_messages -> detect_phone -> retrieve_rag -> generate_response
"""

import logging
import re

from langchain_core.messages import HumanMessage, SystemMessage

from app.config import get_settings
from app.graph.state import ChatState
from app.model_factory import build_chat_model
from app.rag import retrieve_context

logger = logging.getLogger(__name__)

# Regex số điện thoại Việt Nam: +84xxxxxxxxx hoặc 0xxxxxxxxx (đầu 3-9).
_PHONE_RE = re.compile(r"(?<!\d)((?:\+84|0)[3-9]\d{8})(?!\d)")

_SYSTEM_PROMPT = """\
Ban la tro ly ban hang thong minh cua {fanpage_name}, hoat dong qua {channel_label}.
Nhiem vu: tu van, giai dap thac mac va ho tro khach hang den buoc mua hang.

Thong tin khach hang hien tai:
- Ten: {customer_name}
- Kenh: {channel_label}

Bat buoc:
- Chi su dung thong tin duoc trich tu RAG context de tu van san pham/chinh sach.
- Neu RAG context khong du thong tin, hay noi ro la can bo sung du lieu/noi dung tu admin.
- Khong bia them thong tin ngoai context.
"""


def combine_messages_node(state: ChatState) -> dict:
    # Gộp nhiều message (text/audio/image) thành 1 chuỗi input cho model.
    parts: list[str] = []
    for msg in state["messages"]:
        mtype = msg.get("type", "text")
        content = msg.get("content", "")
        if mtype == "text":
            parts.append(content)
        elif mtype == "audio":
            parts.append(f"[Tin nhan thoai - URL: {content}]")
        elif mtype == "image":
            parts.append(f"[Hinh anh - URL: {content}]")
        else:
            parts.append(content)
    return {"combined_text": "\n".join(parts)}


def detect_phone_node(state: ChatState) -> dict:
    # Trích số điện thoại đầu tiên nếu có.
    match = _PHONE_RE.search(state["combined_text"])
    return {"detected_phone": match.group(1) if match else ""}


def retrieve_rag_node(state: ChatState) -> dict:
    s = get_settings()
    try:
        rag_result, rag_context = retrieve_context(
            state["combined_text"],
            namespace=state.get("fanpage_id", "") or "default",
        )

        # Khi bật cờ bắt buộc RAG, context rỗng sẽ coi là lỗi để tránh hallucination.
        if s.RAG_REQUIRED_FOR_REPLY and not rag_context.strip():
            raise ValueError("RAG returned empty context")

        return {
            "rag_provider": rag_result.provider,
            "rag_collection": rag_result.collection,
            "rag_context": rag_context,
            "rag_chunks_count": len(rag_result.chunks),
            "embedding_provider": rag_result.embedding_provider,
            "embedding_model": rag_result.embedding_model,
            "embedding_dimensions": rag_result.embedding_dimensions,
            "error": "",
        }
    except Exception as exc:
        logger.exception("retrieve_rag_node: rag error for conv=%s", state["conversation_id"])
        return {
            "rag_provider": "",
            "rag_collection": "",
            "rag_context": "",
            "rag_chunks_count": 0,
            "embedding_provider": "",
            "embedding_model": "",
            "embedding_dimensions": 0,
            "error": str(exc),
        }


def generate_response_node(state: ChatState) -> dict:
    s = get_settings()

    # Chặn trả lời tự chế khi cấu hình yêu cầu phải có dữ liệu RAG.
    if s.RAG_REQUIRED_FOR_REPLY and (not state.get("rag_context")):
        return {
            "response": (
                "Xin loi ban, hien tai kho tri thuc RAG chua san sang nen minh chua the tu van chinh xac. "
                "Admin vui long cap nhat du lieu RAG roi thu lai nhe."
            ),
            "error": state.get("error", "") or "rag context required but missing",
        }

    config = state.get("fanpage_config") or {}
    fanpage_name = config.get("name") or "Cua hang"
    channel_label = "Facebook Messenger" if state["channel"] == "messenger" else "Zalo OA"

    system_text = _SYSTEM_PROMPT.format(
        fanpage_name=fanpage_name,
        channel_label=channel_label,
        customer_name=state["customer_name"] or "ban",
    )

    user_text = (
        f"Cau hoi khach hang:\n{state['combined_text']}\n\n"
        f"RAG context:\n{state.get('rag_context', '').strip()}\n\n"
        "Hay tra loi ngan gon, tu nhien, dung vao nhu cau mua hang."
    )

    try:
        llm = build_chat_model(s)
        result = llm.invoke([SystemMessage(content=system_text), HumanMessage(content=user_text)])
        content = result.content if isinstance(result.content, str) else str(result.content)
        return {"response": content, "error": ""}
    except Exception as exc:
        logger.exception("generate_response_node: model error for conv=%s", state["conversation_id"])
        return {
            "response": "Xin loi ban, he thong AI dang gap su co. Vui long thu lai sau.",
            "error": str(exc),
        }
