"""Định nghĩa schema request/response cho các API endpoint."""

from pydantic import BaseModel


class ProcessRequest(BaseModel):
    # Dữ liệu webhook được backend Go chuyển tiếp sang AI service.
    conversationId: str
    customerId: str
    customerName: str
    fanpageId: str          # UUID nội bộ trong DB
    externalPageId: str     # page_id thật của Facebook/Zalo OA
    channel: str            # "messenger" | "zalo"
    senderId: str           # PSID (Messenger) hoặc ZaloID
    messageType: str        # "text" | "audio" | "image"
    content: str
    timestamp: int


class IDCardAnalyzeRequest(BaseModel):
    imageUrl: str
    channel: str = "zalo"


class IDCardAnalyzeResponse(BaseModel):
    # Kết quả trích xuất thông tin từ ảnh CCCD/CMND.
    isIdCard: bool
    confidence: float
    fullName: str = ""
    idCardNumber: str = ""
    permanentAddress: str = ""
    currentAddress: str = ""
    issueDate: str = ""      # YYYY-MM-DD
    dateOfBirth: str = ""    # YYYY-MM-DD
    gender: str = ""
    reason: str = ""
    raw: dict = {}


class EmbeddingTextRequest(BaseModel):
    text: str


class EmbeddingTextResponse(BaseModel):
    provider: str
    model: str
    dimensions: int
    vector: list[float]


class RAGUpsertItem(BaseModel):
    chunkId: str
    content: str
    namespace: str = "default"
    metadata: dict = {}


class RAGUpsertRequest(BaseModel):
    items: list[RAGUpsertItem]


class RAGUpsertResponse(BaseModel):
    provider: str
    tableOrCollection: str
    upserted: int
