# AI Service - Các Luồng Chạy Chính

File này mô tả các luồng xử lý quan trọng của `ai-service` theo thứ tự chạy thực tế.

## 1) Luồng khởi động service

Điểm vào: `main.py`

1. Load cấu hình từ `.env` qua `get_settings()` trong `app/config.py`.
2. Tạo FastAPI app + đăng ký endpoint.
3. Khi chạy `python main.py`, service start bằng `uvicorn.run("main:app", ...)`.
4. Log startup hiển thị các cấu hình chính: port, debounce, LLM, embedding, RAG.

## 2) Luồng xử lý tin nhắn chính `/process` (quan trọng nhất)

Endpoint: `POST /process` trong `main.py`

### Mục tiêu
- Không trả lời ngay từng message.
- Gom message theo `conversationId`, chờ người dùng im lặng vài giây rồi mới xử lý một lần.

### Chuỗi xử lý
1. Backend Go gọi `/process` với payload `ProcessRequest`.
2. Service chuẩn hóa `message` + `context`.
3. Gọi `debounce.push(...)` với `delay = DEBOUNCE_SECONDS`.
4. API trả ngay: `{"status":"queued"}`.
5. Khi hết debounce window, `app/processor.py::handle(...)` được gọi.
6. `handle(...)` lấy fanpage config từ backend (`/internal/fanpages/config`).
7. `handle(...)` chạy LangGraph pipeline (`graph.invoke(state)`):
   - `combine_messages_node`: gộp các message thành `combined_text`.
   - `detect_phone_node`: regex tìm số điện thoại VN.
   - `retrieve_rag_node`: truy xuất ngữ cảnh từ Qdrant/Postgres.
   - `generate_response_node`: gọi LLM tạo câu trả lời.
8. Nếu có `response`:
   - Gửi tin ra kênh (hiện có Messenger).
   - Log tin nhắn bot về backend (`/internal/messages`).
   - Nếu detect được số điện thoại: tạo/upsert lead (`/internal/leads`).

## 3) Luồng debounce theo hội thoại

Module: `app/debounce.py`

1. Mỗi `conversationId` có:
   - `_buffers[conversationId]`: list message.
   - `_tasks[conversationId]`: timer task.
2. Message mới đến:
   - append vào buffer.
   - hủy timer cũ nếu chưa nổ.
   - tạo timer mới.
3. Timer nổ sau `delay`:
   - lấy toàn bộ message đã gom.
   - xóa buffer.
   - gọi handler (`processor.handle`).

Lưu ý: in-memory, phù hợp chạy 1 worker.

## 4) Luồng RAG

Module: `app/rag.py`

### Retrieve (`retrieve_context`)
1. Embed câu hỏi từ `combined_text`.
2. Router theo `RAG_PROVIDER`:
   - `qdrant`: query `/collections/{collection}/points/query`.
   - `postgres`: đọc chunk theo namespace rồi tính cosine similarity trong app.
3. Lấy top-k chunk theo ngưỡng `RAG_SCORE_THRESHOLD`.
4. Cắt context theo `RAG_MAX_CONTEXT_CHARS`.
5. Trả về:
   - metadata truy xuất (provider/collection/scores/embedding info)
   - `rag_context` để đưa vào prompt LLM.

### Upsert (`POST /rag/upsert`)
1. Chỉ chạy khi `RAG_PROVIDER=postgres`.
2. Với mỗi item:
   - embed `content`
   - upsert vào bảng `PG_SCHEMA.PG_RAG_TABLE`.
3. Trả số bản ghi đã upsert.

## 5) Luồng tạo phản hồi AI (LLM)

Module chính: `app/graph/nodes.py`, `app/model_factory.py`

1. `generate_response_node` dựng:
   - `system prompt` (vai trò trợ lý bán hàng + ràng buộc dùng RAG context).
   - `user prompt` (câu hỏi khách + RAG context).
2. `build_chat_model(...)` chọn model theo `LLM_PROVIDER`:
   - `anthropic`, `openai`, `gemini`, `deepseek`.
3. Gọi `llm.invoke(...)` để sinh response.
4. Nếu lỗi model:
   - trả câu lỗi mềm cho khách.
   - ghi chi tiết vào `error`.

## 6) Luồng gửi Messenger

Module: `app/messenger_client.py`

1. Lấy page token từ `FB_PAGE_TOKENS` (map JSON theo `page_id`).
2. Cắt câu trả lời dài thành chunk tự nhiên (`_split_response`).
3. Với từng chunk:
   - gửi `typing_on`
   - chờ delay theo độ dài chunk
   - gửi text thật qua Graph API.

## 7) Luồng phân tích CCCD/CMND

Endpoint: `POST /analyze/id-card`
Module: `app/id_card_analyzer.py`

1. Dựng prompt yêu cầu model trả JSON đúng schema.
2. Gọi LLM để classify + extract field.
3. Nếu LLM lỗi:
   - fallback heuristic (dựa trên từ khóa trong URL ảnh).
   - vẫn trả response hợp lệ để API không vỡ.

## 8) Luồng tạo embedding text

Endpoint: `POST /embeddings/text`
Module: `app/embeddings.py`

1. Validate text không rỗng.
2. Chọn embedding model theo `EMBEDDING_PROVIDER`.
3. Gọi `embed_query`.
4. Trả vector + dimensions.

## 9) Tích hợp backend Go (internal API)

Module: `app/backend_client.py`

- `get_fanpage_config(pageId)`
- `log_bot_message(...)`
- `create_lead(...)`
- `update_customer(...)`

Tất cả call có header `X-Internal-Key`.

## 10) Cấu hình quan trọng cần nhớ

File: `.env`

- Debounce: `DEBOUNCE_SECONDS`
- LLM: `LLM_PROVIDER`, `LLM_MODEL`, API key tương ứng
- Embedding: `EMBEDDING_PROVIDER`, `EMBEDDING_MODEL`
- RAG: `RAG_PROVIDER`, `RAG_TOP_K`, `RAG_SCORE_THRESHOLD`
- Backend: `BACKEND_URL`, `INTERNAL_API_KEY`
- Messenger: `FB_PAGE_TOKENS`

## 11) Điểm lỗi thường gặp

1. Thiếu API key (LLM/Embedding) -> generate hoặc retrieve fail.
2. RAG bắt buộc nhưng context rỗng (`RAG_REQUIRED_FOR_REPLY=true`) -> bot từ chối tư vấn.
3. Thiếu token Messenger theo page_id -> không gửi được tin.
4. Sai `INTERNAL_API_KEY` -> backend từ chối log message/create lead.
5. Chạy nhiều worker với debounce in-memory -> gom message sai kỳ vọng.

