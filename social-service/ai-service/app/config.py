"""Khai báo cấu hình toàn cục đọc từ biến môi trường/.env."""

from functools import lru_cache

from pydantic_settings import BaseSettings


class Settings(BaseSettings):
    # Host/port để FastAPI bind.
    HOST: str = "0.0.0.0"
    PORT: int = 8200

    # Redis + debounce cho gom nhiều message liên tiếp.
    REDIS_URL: str = "redis://localhost:6379"
    DEBOUNCE_SECONDS: float = 3.0

    # Go backend internal API.
    BACKEND_URL: str = "http://localhost:9100"
    INTERNAL_API_KEY: str = ""

    # Chọn LLM cho bước generate.
    LLM_PROVIDER: str = "openai"  # anthropic | openai | gemini | deepseek
    LLM_MODEL: str = "gpt-4o-mini"
    LLM_TEMPERATURE: float = 0.4

    # Claude / Anthropic.
    ANTHROPIC_API_KEY: str = ""
    CLAUDE_MODEL: str = "claude-sonnet-4-6"

    # OpenAI-compatible.
    OPENAI_API_KEY: str = ""
    OPENAI_BASE_URL: str = ""

    # Gemini.
    GOOGLE_API_KEY: str = ""

    # DeepSeek (API tương thích OpenAI SDK).
    DEEPSEEK_API_KEY: str = ""
    DEEPSEEK_BASE_URL: str = "https://api.deepseek.com"
    DEEPSEEK_MODEL: str = "deepseek-chat"

    # Giới hạn số token output cho model chat.
    MAX_TOKENS: int = 1024

    # Cấu hình embedding (dùng cho RAG và endpoint embeddings).
    EMBEDDING_PROVIDER: str = "openai"  # openai | gemini | deepseek
    EMBEDDING_MODEL: str = "text-embedding-3-small"
    EMBEDDING_REQUIRED_FOR_REPLY: bool = True

    # Cấu hình lớp truy xuất tri thức (RAG).
    RAG_PROVIDER: str = "qdrant"  # qdrant | postgres
    RAG_REQUIRED_FOR_REPLY: bool = True
    RAG_TOP_K: int = 5
    RAG_SCORE_THRESHOLD: float = 0.25
    RAG_MAX_CONTEXT_CHARS: int = 4000

    # Qdrant.
    QDRANT_URL: str = ""
    QDRANT_API_KEY: str = ""
    QDRANT_COLLECTION: str = "social_kb"

    # PostgreSQL vector store.
    PG_HOST: str = "127.0.0.1"
    PG_PORT: int = 5432
    PG_USER: str = "postgres"
    PG_PASSWORD: str = ""
    PG_DATABASE: str = "social_service"
    PG_SCHEMA: str = "public"
    PG_RAG_TABLE: str = "ai_rag_chunks"
    PG_RAG_AUTO_CREATE_TABLE: bool = True
    PG_RAG_SCAN_LIMIT: int = 500

    # JSON map: {"pageId": "EAATOKEN..."}
    FB_PAGE_TOKENS: str = "{}"
    SOCIAL_OUTBOUND_ENABLED: bool = True

    # Tự đọc từ file .env trong thư mục project.
    model_config = {"env_file": ".env"}


@lru_cache
def get_settings() -> Settings:
    # Cache singleton: tránh đọc/parsing .env lặp lại nhiều lần.
    return Settings()
