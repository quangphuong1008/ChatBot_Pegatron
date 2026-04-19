"""Khai báo kiểu dữ liệu state dùng xuyên suốt trong LangGraph."""

from typing import TypedDict


class ChatState(TypedDict):
    # Input context từ webhook/process endpoint.
    conversation_id: str
    customer_id: str
    customer_name: str
    fanpage_id: str
    channel: str
    sender_id: str

    # Dữ liệu message đã gom trong cửa sổ debounce.
    messages: list[dict]
    combined_text: str

    # Cấu hình fanpage lấy từ backend.
    fanpage_config: dict

    # Kết quả xử lý trung gian/cuối cùng.
    detected_phone: str
    rag_provider: str
    rag_collection: str
    rag_context: str
    rag_chunks_count: int
    response: str
    embedding_provider: str
    embedding_model: str
    embedding_dimensions: int

    # Thông tin lỗi nếu có.
    error: str
