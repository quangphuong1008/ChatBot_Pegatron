"""Tạo embedding cho text theo provider/model đã cấu hình."""

from app.config import get_settings
from app.model_factory import build_embedding_model
from app.models import EmbeddingTextResponse


def embed_text(text: str) -> EmbeddingTextResponse:
    # Validate input đầu vào.
    if not text or not text.strip():
        raise ValueError("text must not be empty")

    s = get_settings()
    provider, model, embedder = build_embedding_model(s)

    # Với LangChain embeddings, embed_query dùng cho 1 câu truy vấn.
    vector = embedder.embed_query(text.strip())
    if not vector:
        raise ValueError("embedding vector is empty")

    return EmbeddingTextResponse(
        provider=provider,
        model=model,
        dimensions=len(vector),
        vector=vector,
    )
