"""
Entry point của AI service (FastAPI).

Các endpoint chính:
- GET /health: kiểm tra service còn sống.
- POST /process: nhận từng tin nhắn từ backend Go, nhưng xử lý theo lô
  sau khoảng im lặng (debounce) để trả lời tự nhiên hơn.
"""

import logging
from contextlib import asynccontextmanager

import uvicorn
from fastapi import FastAPI, HTTPException

from app.config import get_settings
from app.debounce import push
from app.embeddings import embed_text
from app.id_card_analyzer import analyze_id_card
from app.models import (
    EmbeddingTextRequest,
    IDCardAnalyzeRequest,
    ProcessRequest,
    RAGUpsertRequest,
)
from app.processor import handle
from app.rag import upsert_postgres_chunks

logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s  %(levelname)-8s  %(name)s - %(message)s",
)
logger = logging.getLogger(__name__)


@asynccontextmanager
async def lifespan(app: FastAPI):
    # Chạy khi app khởi động/tắt, tương tự Startup/Shutdown trong ASP.NET.
    s = get_settings()
    logger.info(
        "AI service starting  port=%d  debounce=%.1fs  llm=%s/%s  embedding=%s/%s  rag=%s",
        s.PORT,
        s.DEBOUNCE_SECONDS,
        s.LLM_PROVIDER,
        s.LLM_MODEL,
        s.EMBEDDING_PROVIDER,
        s.EMBEDDING_MODEL,
        s.RAG_PROVIDER,
    )
    yield
    logger.info("AI service stopped")


app = FastAPI(title="Social AI Service", version="0.1.0", lifespan=lifespan)


@app.get("/health")
def health():
    # Endpoint probe cho Docker/K8s/monitoring.
    return {"status": "ok"}


@app.post("/process")
async def process(req: ProcessRequest):
    """
    Được backend Go gọi cho mỗi tin nhắn đến.
    API trả về ngay (queued), còn xử lý thật sẽ diễn ra sau debounce window.
    """
    s = get_settings()

    # Chuẩn hóa payload tin nhắn trước khi đưa vào buffer.
    message = {"type": req.messageType, "content": req.content}

    context = {
        "customer_id": req.customerId,
        "customer_name": req.customerName,
        "fanpage_id": req.fanpageId,            # UUID nội bộ
        "external_page_id": req.externalPageId,  # page_id thật (FB/Zalo OA)
        "channel": req.channel,
        "sender_id": req.senderId,
    }

    # Đẩy tin nhắn vào debounce buffer theo conversation_id.
    await push(req.conversationId, message, context, handle, delay=s.DEBOUNCE_SECONDS)

    return {"status": "queued", "conversationId": req.conversationId}


@app.post("/analyze/id-card")
async def analyze_id_card_endpoint(req: IDCardAnalyzeRequest):
    """
    Phân tích ảnh CCCD/CMND để enrich dữ liệu khách hàng.
    """
    return analyze_id_card(req.imageUrl).model_dump()


@app.post("/embeddings/text")
async def embedding_text_endpoint(req: EmbeddingTextRequest):
    """
    Trả về vector embedding từ text theo provider/model đã cấu hình.
    """
    try:
        return embed_text(req.text).model_dump()
    except Exception as exc:
        raise HTTPException(status_code=400, detail=str(exc)) from exc


@app.post("/rag/upsert")
async def rag_upsert_endpoint(req: RAGUpsertRequest):
    """
    Upsert các chunk tri thức vào PostgreSQL (embedding tạo phía server).
    """
    try:
        return upsert_postgres_chunks(req.items).model_dump()
    except Exception as exc:
        raise HTTPException(status_code=400, detail=str(exc)) from exc


if __name__ == "__main__":
    # Chạy trực tiếp bằng `python main.py`.
    s = get_settings()
    uvicorn.run("main:app", host=s.HOST, port=s.PORT, reload=False)
