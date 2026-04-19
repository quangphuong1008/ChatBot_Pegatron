"""Phân tích ảnh CCCD/CMND bằng LLM, có fallback heuristic khi lỗi."""

import json
import re
from urllib.parse import urlparse

from langchain_core.messages import HumanMessage, SystemMessage

from app.config import get_settings
from app.model_factory import build_chat_model
from app.models import IDCardAnalyzeResponse

# Heuristic đơn giản: nếu URL có từ khóa liên quan ID card thì tăng khả năng đúng.
_ID_HINT_RE = re.compile(r"(cccd|can[-_ ]?cuoc|cmnd|id[-_ ]?card|national[-_ ]?id)", re.IGNORECASE)

# Prompt ép model trả JSON đúng schema để parse ổn định.
_PROMPT = """\
You are an OCR-style classifier for Vietnamese ID cards.
Given an image URL, return strict JSON with this schema:
{
  "isIdCard": boolean,
  "confidence": number,
  "fullName": string,
  "idCardNumber": string,
  "permanentAddress": string,
  "currentAddress": string,
  "issueDate": string,
  "dateOfBirth": string,
  "gender": string,
  "reason": string
}

Rules:
- If you are not sure this is an ID card, set isIdCard=false and confidence <= 0.5.
- Use ISO format YYYY-MM-DD for issueDate/dateOfBirth when known, else empty string.
- Output JSON only.
"""


def analyze_id_card(image_url: str) -> IDCardAnalyzeResponse:
    if not image_url:
        return IDCardAnalyzeResponse(isIdCard=False, confidence=0, reason="empty image url")

    # Fallback nhanh cho local/test khi LLM lỗi.
    lower_url = image_url.lower()
    heuristic = bool(_ID_HINT_RE.search(lower_url))

    s = get_settings()
    user_text = (
        "Image URL:\n"
        f"{image_url}\n\n"
        "Classify if this image is a Vietnamese citizen ID card and extract fields when possible."
    )

    try:
        llm = build_chat_model(s)
        result = llm.invoke([SystemMessage(content=_PROMPT), HumanMessage(content=user_text)])
        content = result.content if isinstance(result.content, str) else str(result.content)
        parsed = json.loads(content)

        return IDCardAnalyzeResponse(
            isIdCard=bool(parsed.get("isIdCard")),
            confidence=float(parsed.get("confidence", 0)),
            fullName=str(parsed.get("fullName", "") or ""),
            idCardNumber=str(parsed.get("idCardNumber", "") or ""),
            permanentAddress=str(parsed.get("permanentAddress", "") or ""),
            currentAddress=str(parsed.get("currentAddress", "") or ""),
            issueDate=str(parsed.get("issueDate", "") or ""),
            dateOfBirth=str(parsed.get("dateOfBirth", "") or ""),
            gender=str(parsed.get("gender", "") or ""),
            reason=str(parsed.get("reason", "") or ""),
            raw={"mode": "llm", "response": content},
        )
    except Exception as exc:
        # Nếu gọi model lỗi thì vẫn trả về kết quả dự đoán tối thiểu.
        return IDCardAnalyzeResponse(
            isIdCard=heuristic,
            confidence=0.65 if heuristic else 0.15,
            reason=f"llm failed, fallback heuristic: {exc}",
            raw={"mode": "fallback", "urlHost": urlparse(image_url).netloc},
        )
