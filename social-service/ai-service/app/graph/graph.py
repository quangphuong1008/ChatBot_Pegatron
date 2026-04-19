"""
Định nghĩa state machine của LangGraph cho pipeline hội thoại.
Sơ đồ: combine -> detect_phone -> retrieve_rag -> generate -> END
"""

from langgraph.graph import END, StateGraph

from app.graph.nodes import (
    combine_messages_node,
    detect_phone_node,
    generate_response_node,
    retrieve_rag_node,
)
from app.graph.state import ChatState


def build_graph():
    g = StateGraph(ChatState)

    # Khai báo node xử lý.
    g.add_node("combine", combine_messages_node)
    g.add_node("detect_phone", detect_phone_node)
    g.add_node("retrieve_rag", retrieve_rag_node)
    g.add_node("generate", generate_response_node)

    # Khai báo luồng chạy cố định.
    g.set_entry_point("combine")
    g.add_edge("combine", "detect_phone")
    g.add_edge("detect_phone", "retrieve_rag")
    g.add_edge("retrieve_rag", "generate")
    g.add_edge("generate", END)

    return g.compile()


# Dùng singleton graph đã compile để tái sử dụng.
graph = build_graph()
