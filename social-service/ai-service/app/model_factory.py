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


def _contains_any(text: str, markers: tuple[str, ...]) -> bool:
    normalized = (text or "").strip().lower()
    return any(marker in normalized for marker in markers)


def _validate_chat_model_for_provider(provider: str, model: str) -> None:
    """
    Chặn cấu hình sai phổ biến khi đổi provider nhưng quên đổi model.
    Ví dụ: LLM_PROVIDER=openai nhưng LLM_MODEL=claude-sonnet-4-6.
    """
    if provider == "openai" and _contains_any(model, ("claude", "gemini", "deepseek")):
        raise ValueError(f"LLM_MODEL '{model}' is not valid for LLM_PROVIDER=openai")
    if provider == "anthropic" and _contains_any(model, ("gpt-", "gemini", "deepseek")):
        raise ValueError(f"LLM_MODEL '{model}' is not valid for LLM_PROVIDER=anthropic")
    if provider == "gemini" and _contains_any(model, ("gpt-", "claude", "deepseek")):
        raise ValueError(f"LLM_MODEL '{model}' is not valid for LLM_PROVIDER=gemini")
    if provider == "deepseek" and _contains_any(model, ("gpt-", "claude", "gemini")):
        raise ValueError(f"LLM_MODEL '{model}' is not valid for LLM_PROVIDER=deepseek")


def _validate_embedding_model_for_provider(provider: str, model: str) -> None:
    if provider == "openai" and _contains_any(model, ("gemini", "deepseek")):
        raise ValueError(
            f"EMBEDDING_MODEL '{model}' is not valid for EMBEDDING_PROVIDER=openai"
        )
    if provider == "gemini" and _contains_any(model, ("text-embedding-3", "deepseek")):
        raise ValueError(
            f"EMBEDDING_MODEL '{model}' is not valid for EMBEDDING_PROVIDER=gemini"
        )
    if provider == "deepseek" and _contains_any(model, ("text-embedding-3", "gemini")):
        raise ValueError(
            f"EMBEDDING_MODEL '{model}' is not valid for EMBEDDING_PROVIDER=deepseek"
        )


def _chat_provider_and_model(settings: Settings) -> tuple[str, str]:
    provider = _norm(settings.LLM_PROVIDER) or "anthropic"
    model = settings.LLM_MODEL.strip() if settings.LLM_MODEL else ""

    if provider == "anthropic":
        resolved = model or settings.CLAUDE_MODEL
        _validate_chat_model_for_provider(provider, resolved)
        return provider, resolved
    if provider == "openai":
        resolved = model or "gpt-4o-mini"
        _validate_chat_model_for_provider(provider, resolved)
        return provider, resolved
    if provider == "gemini":
        resolved = model or "gemini-2.5-flash"
        _validate_chat_model_for_provider(provider, resolved)
        return provider, resolved
    if provider == "deepseek":
        resolved = model or settings.DEEPSEEK_MODEL
        _validate_chat_model_for_provider(provider, resolved)
        return provider, resolved
    raise ValueError(f"Unsupported LLM_PROVIDER: {settings.LLM_PROVIDER}")


def _embedding_provider_and_model(settings: Settings) -> tuple[str, str]:
    provider = _norm(settings.EMBEDDING_PROVIDER) or "openai"
    model = settings.EMBEDDING_MODEL.strip() if settings.EMBEDDING_MODEL else ""

    if provider == "openai":
        resolved = model or "text-embedding-3-small"
        _validate_embedding_model_for_provider(provider, resolved)
        return provider, resolved
    if provider == "gemini":
        resolved = model or "models/text-embedding-004"
        _validate_embedding_model_for_provider(provider, resolved)
        return provider, resolved
    if provider == "deepseek":
        resolved = model or "deepseek-embedding"
        _validate_embedding_model_for_provider(provider, resolved)
        return provider, resolved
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
