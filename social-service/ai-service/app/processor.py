"""Processor generate-only: AI service chi goi model tu prompt backend gui len."""

from langchain_core.messages import HumanMessage

from app.model_factory import build_chat_model


def generate_reply_from_prompt(req, settings) -> dict:
    prompt = (req.prompt or "").strip()
    if not prompt:
        raise ValueError("prompt is required")

    llm = build_chat_model(settings)
    result = llm.invoke([HumanMessage(content=prompt)])
    content = result.content if isinstance(result.content, str) else str(result.content)
    return {"response": content.strip(), "detectedPhone": "", "error": ""}
