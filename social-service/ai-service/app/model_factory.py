from __future__ import annotations

"""Factory tạo chat model và embedding model theo cấu hình runtime."""

from typing import Any

from langchain_anthropic import ChatAnthropic
from langchain_google_genai import ChatGoogleGenerativeAI, GoogleGenerativeAIEmbeddings
from langchain_openai import ChatOpenAI, OpenAIEmbeddings

from app.config import Settings


def _norm(name: str) -> str:
    # Chuẩn hóa giá trị provider để so sánh.
    return (name or "").strip().lower()


def _chat_provider_and_model(settings: Settings) -> tuple[str, str]:
    provider = _norm(settings.LLM_PROVIDER) or "anthropic"
    model = settings.LLM_MODEL.strip() if settings.LLM_MODEL else ""

    if provider == "anthropic":
        return provider, model or settings.CLAUDE_MODEL
    if provider == "openai":
        return provider, model or "gpt-4o-mini"
    if provider == "gemini":
        return provider, model or "gemini-2.5-flash"
    if provider == "deepseek":
        return provider, model or settings.DEEPSEEK_MODEL
    raise ValueError(f"Unsupported LLM_PROVIDER: {settings.LLM_PROVIDER}")


def _embedding_provider_and_model(settings: Settings) -> tuple[str, str]:
    provider = _norm(settings.EMBEDDING_PROVIDER) or "openai"
    model = settings.EMBEDDING_MODEL.strip() if settings.EMBEDDING_MODEL else ""

    if provider == "openai":
        return provider, model or "text-embedding-3-small"
    if provider == "gemini":
        return provider, model or "models/text-embedding-004"
    if provider == "deepseek":
        return provider, model or "deepseek-embedding"
    raise ValueError(f"Unsupported EMBEDDING_PROVIDER: {settings.EMBEDDING_PROVIDER}")


def build_chat_model(settings: Settings) -> Any:
    provider, model = _chat_provider_and_model(settings)

    if provider == "anthropic":
        if not settings.ANTHROPIC_API_KEY:
            raise ValueError("ANTHROPIC_API_KEY is required for LLM_PROVIDER=anthropic")
        return ChatAnthropic(
            model=model,
            max_tokens=settings.MAX_TOKENS,
            temperature=settings.LLM_TEMPERATURE,
            api_key=settings.ANTHROPIC_API_KEY,
        )

    if provider == "openai":
        if not settings.OPENAI_API_KEY:
            raise ValueError("OPENAI_API_KEY is required for LLM_PROVIDER=openai")
        kwargs: dict[str, Any] = {
            "model": model,
            "api_key": settings.OPENAI_API_KEY,
            "max_tokens": settings.MAX_TOKENS,
            "temperature": settings.LLM_TEMPERATURE,
        }
        if settings.OPENAI_BASE_URL:
            kwargs["base_url"] = settings.OPENAI_BASE_URL
        return ChatOpenAI(**kwargs)

    if provider == "gemini":
        if not settings.GOOGLE_API_KEY:
            raise ValueError("GOOGLE_API_KEY is required for LLM_PROVIDER=gemini")
        return ChatGoogleGenerativeAI(
            model=model,
            google_api_key=settings.GOOGLE_API_KEY,
            max_output_tokens=settings.MAX_TOKENS,
            temperature=settings.LLM_TEMPERATURE,
        )

    # deepseek dùng SDK tương thích OpenAI.
    if not settings.DEEPSEEK_API_KEY:
        raise ValueError("DEEPSEEK_API_KEY is required for LLM_PROVIDER=deepseek")
    return ChatOpenAI(
        model=model,
        api_key=settings.DEEPSEEK_API_KEY,
        base_url=settings.DEEPSEEK_BASE_URL or "https://api.deepseek.com",
        max_tokens=settings.MAX_TOKENS,
        temperature=settings.LLM_TEMPERATURE,
    )


def build_embedding_model(settings: Settings) -> tuple[str, str, Any]:
    provider, model = _embedding_provider_and_model(settings)

    if provider == "openai":
        if not settings.OPENAI_API_KEY:
            raise ValueError("OPENAI_API_KEY is required for EMBEDDING_PROVIDER=openai")
        kwargs: dict[str, Any] = {
            "model": model,
            "api_key": settings.OPENAI_API_KEY,
        }
        if settings.OPENAI_BASE_URL:
            kwargs["base_url"] = settings.OPENAI_BASE_URL
        return provider, model, OpenAIEmbeddings(**kwargs)

    if provider == "gemini":
        if not settings.GOOGLE_API_KEY:
            raise ValueError("GOOGLE_API_KEY is required for EMBEDDING_PROVIDER=gemini")
        return (
            provider,
            model,
            GoogleGenerativeAIEmbeddings(
                model=model,
                google_api_key=settings.GOOGLE_API_KEY,
            ),
        )

    # deepseek embedding qua API tương thích OpenAI.
    if not settings.DEEPSEEK_API_KEY:
        raise ValueError("DEEPSEEK_API_KEY is required for EMBEDDING_PROVIDER=deepseek")
    return (
        provider,
        model,
        OpenAIEmbeddings(
            model=model,
            api_key=settings.DEEPSEEK_API_KEY,
            base_url=settings.DEEPSEEK_BASE_URL or "https://api.deepseek.com",
        ),
    )
