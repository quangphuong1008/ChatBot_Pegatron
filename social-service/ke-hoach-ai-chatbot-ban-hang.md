# Kế Hoạch Xây Dựng AI Chatbot Bán Hàng Đa Kênh

> **Phiên bản:** 1.0  
> **Ngày cập nhật:** Tháng 4, 2026  
> **Mục tiêu:** Xây dựng hệ thống chatbot AI tự động hóa toàn bộ quy trình tư vấn bán hàng trên Facebook Messenger và Zalo OA

---

## Mục Lục

1. [Tổng Quan Hệ Thống](#1-tổng-quan-hệ-thống)
2. [Danh Sách Tính Năng](#2-danh-sách-tính-năng)
3. [Kiến Trúc Kỹ Thuật](#3-kiến-trúc-kỹ-thuật)
4. [Stack Công Nghệ](#4-stack-công-nghệ)
5. [Lộ Trình Triển Khai](#5-lộ-trình-triển-khai)
6. [RAG Nâng Cao](#6-rag-nâng-cao)
7. [LangGraph — State Machine Hội Thoại](#7-langgraph--state-machine-hội-thoại)
8. [Opensource Theo Từng Tầng](#8-opensource-theo-từng-tầng)
9. [Admin Dashboard](#9-admin-dashboard)
10. [Chi Phí Ước Tính](#10-chi-phí-ước-tính)
11. [Rủi Ro & Giải Pháp](#11-rủi-ro--giải-pháp)
12. [Checklist Triển Khai](#12-checklist-triển-khai)

---

## 1. Tổng Quan Hệ Thống

### Mục tiêu kinh doanh

| Chỉ số | Hiện tại (thủ công) | Mục tiêu sau triển khai |
|--------|---------------------|------------------------|
| Thời gian phản hồi | 5–30 phút | < 30 giây |
| Tỷ lệ phản hồi 24/7 | ~40% | 100% |
| Lead được telesale trong 1h | ~30% | > 90% |
| Chi phí nhân sự chat | Cao | Giảm 60–70% |
| Tỷ lệ chuyển đổi | Baseline | Tăng 20–40% |

### Phạm vi hệ thống

```
Kênh đầu vào:
  ├── Facebook Messenger (Fanpage)
  └── Zalo OA (Official Account)

Chức năng lõi:
  ├── Tiếp nhận đa phương thức (text, audio, hình ảnh)
  ├── Hiểu ngôn ngữ tự nhiên tiếng Việt
  ├── Trả lời cá nhân hóa theo từng khách
  ├── Gửi media tự động (ảnh, báo giá, chứng nhận)
  ├── Quản lý handoff admin
  └── Automation follow-up và lead nurturing

Kênh đầu ra:
  ├── Messenger (phản hồi khách)
  ├── Zalo (follow-up + notify telesale)
  └── CRM / Dashboard nội bộ
```

---

## 2. Danh Sách Tính Năng

### 2.1 Nhận tin nhắn đa định dạng

**Yêu cầu:** Bot phải hiểu và xử lý được text, audio và hình ảnh từ khách hàng.

**Giải pháp kỹ thuật:**

- **Text** → xử lý trực tiếp qua LLM pipeline
- **Audio** → `faster-whisper` chuyển sang transcript → xử lý như text
- **Hình ảnh** → GPT-4o Vision / LLaVA nhận dạng sản phẩm, đọc thông tin

```python
async def process_input(message: dict) -> str:
    match message["type"]:
        case "text":
            return message["content"]
        case "audio":
            return await whisper_transcribe(message["url"])
        case "image":
            return await vision_describe(message["url"])
```

---

### 2.2 Đợi tin nhắn rời rạc (Debounce Buffer)

**Yêu cầu:** Bot không trả lời ngay từng tin, mà đợi khách nhắn hết rồi mới phản hồi.

**Cơ chế:**

```
Khách nhắn tin 1  ──┐
Khách nhắn tin 2  ──┤  Timer reset mỗi lần có tin mới
Khách nhắn tin 3  ──┤  
                    └──► [3 giây im lặng] ──► Gộp tất cả ──► Xử lý 1 lần
```

**Triển khai với Redis:**

```python
async def message_buffer_node(state: ChatState) -> ChatState:
    redis = await get_redis()
    key = f"buffer:{state['psid']}"
    
    # Thêm tin vào buffer
    await redis.rpush(key, state["new_message"])
    await redis.expire(key, 5)  # TTL 5 giây
    
    # Debounce: đợi 3 giây
    await asyncio.sleep(3)
    
    # Lấy tất cả tin trong buffer
    messages = await redis.lrange(key, 0, -1)
    await redis.delete(key)
    
    state["buffered_messages"] = messages
    return state
```

---

### 2.3 Chia phản hồi nhiều phần (Human-like)

**Yêu cầu:** Bot gửi 2–4 tin nhắn ngắn, có typing indicator và delay ngẫu nhiên.

**Logic chia tin:**

```python
async def response_splitter_node(state: ChatState) -> ChatState:
    full_response = state["llm_response"]
    
    # Chia thành các đoạn ngắn theo ngữ nghĩa
    parts = split_by_semantic_boundary(full_response, max_parts=4)
    
    for i, part in enumerate(parts):
        # Hiện typing...
        await send_typing_on(state["psid"])
        
        # Delay ngẫu nhiên theo độ dài tin
        delay = random.uniform(1.0, 2.5) + len(part) * 0.02
        await asyncio.sleep(delay)
        
        await send_message(state["psid"], part)
    
    return state
```

---

### 2.4 Cá nhân hóa và gọi tên khách hàng

**Yêu cầu:** Bot tự động lấy tên Facebook, gọi đúng tên trong hội thoại.

**Luồng:**

1. Lần đầu tiếp xúc → lấy tên qua Facebook User Profile API
2. Lưu vào CRM (Supabase) theo `psid`
3. Inject vào system prompt mỗi lần hội thoại

```python
SYSTEM_PROMPT = """
Bạn là tư vấn viên của {brand_name}. 
Đang chat với khách hàng tên: {customer_name}
Nguồn: Fanpage {fanpage_name}
Lịch sử mua hàng: {purchase_history}
Giai đoạn trong funnel: {funnel_stage}

Hãy gọi tên khách hàng một cách tự nhiên, không gọi mỗi câu.
Trả lời thân thiện, tư vấn như người thật.
"""
```

---

### 2.5 Gửi media tự động

**Yêu cầu:** Bot tự động đính kèm ảnh sản phẩm, báo giá, chứng nhận, feedback khi phù hợp.

**Cấu trúc Media Library:**

```yaml
media_library:
  products:
    - id: sp001
      name: "Sản phẩm A"
      images: ["url1", "url2"]
      price_card: "url_bao_gia.pdf"
      certificate: "url_chung_nhan.jpg"
  
  social_proof:
    - type: feedback
      tags: ["hài lòng", "hiệu quả", "5 sao"]
      images: ["feedback1.jpg", "feedback2.jpg"]
    
  triggers:
    - intent: "hỏi giá"
      send: ["price_card"]
    - intent: "do dự, không chắc"
      send: ["feedback", "certificate"]
    - intent: "hỏi sản phẩm cụ thể"
      send: ["product_images"]
```

---

### 2.6 Nhường Admin 30 Phút

**Yêu cầu:** Khi admin Fanpage vào tiếp quản, bot tự động nhường quyền và lấy lại sau 30 phút.

**Facebook Handover Protocol:**

```python
async def admin_handoff_node(state: ChatState) -> ChatState:
    if state["admin_online"]:
        # Nhường quyền cho admin inbox
        await facebook_api.pass_thread_control(
            recipient_id=state["psid"],
            target_app_id=PAGE_INBOX_APP_ID,
            metadata="admin_takeover"
        )
        
        # Set timer 30 phút bằng Redis TTL
        await redis.setex(
            f"admin_active:{state['psid']}", 
            1800,  # 30 phút
            "1"
        )
        
        state["handoff_active"] = True
    return state

# Cron job check mỗi phút
async def check_admin_timeout():
    for psid in await get_handoff_active_psids():
        if not await redis.exists(f"admin_active:{psid}"):
            # Admin đã hết 30p → lấy lại quyền
            await facebook_api.take_thread_control(psid)
```

---

### 2.7 Thông báo SĐT về Zalo cho Telesale

**Yêu cầu:** Khi bot detect số điện thoại, tự động push thông báo về Zalo nhóm nhân viên.

**Flow:**

```
Khách nhắn: "SĐT mình là 0901234567"
        ↓
crm_update_node phát hiện SĐT (regex + NLP)
        ↓
lead_notify_node gửi Zalo message:
  "🔔 LEAD MỚI
   Tên FB: Nguyễn Văn A
   SĐT: 0901234567
   Fanpage: [Tên Fanpage]
   Nhu cầu: Hỏi về sản phẩm X
   Link hội thoại: [URL]"
        ↓
Nhân viên telesale gọi ngay trong 5–10 phút
```

**Regex detect SĐT tiếng Việt:**

```python
PHONE_PATTERN = r'(?:0|\+84)[3|5|7|8|9][0-9]{8}'

def extract_phone(text: str) -> str | None:
    match = re.search(PHONE_PATTERN, text)
    return match.group() if match else None
```

---

### 2.8 Bám Đuổi Vượt 24h

**Vấn đề:** Facebook giới hạn gửi tin sau 24h nếu khách không tương tác.

**Giải pháp đa kênh:**

| Kênh | Phương thức | Giới hạn |
|------|-------------|----------|
| Messenger | Message Tags (CONFIRMED_EVENT_UPDATE) | Hạn chế |
| Messenger | Sponsored Messages (remarketing) | Tốn phí |
| **Zalo OA** | **ZNS + OA message** | **Không giới hạn** |

**Sequence follow-up qua Zalo:**

```
D+0: Kết thúc hội thoại → lưu SĐT, trạng thái
D+1: "Chào [Tên], hôm qua bạn hỏi về [SP]. Bạn có cần tư vấn thêm không?"
D+3: Gửi thêm feedback/review + offer đặc biệt
D+7: "Tuần này [SP] đang có ưu đãi X%, bạn muốn đặt hàng không?"
D+14: Re-engage với nội dung mới (bài viết, sản phẩm mới)
```

**BullMQ scheduler:**

```javascript
const followUpQueue = new Queue('follow-up', { connection: redis });

// Lên lịch khi có lead mới
await followUpQueue.add('d1-followup', { psid, phone, name }, {
    delay: 24 * 60 * 60 * 1000  // 24 giờ
});
await followUpQueue.add('d3-followup', { psid, phone, name }, {
    delay: 3 * 24 * 60 * 60 * 1000
});
```

---

### 2.9 Mời Vào Nhóm Zalo

**Yêu cầu:** Khi khách để lại SĐT, tự động gửi link tham gia nhóm Zalo chăm sóc.

```python
async def zalo_group_invite_node(state: ChatState):
    if state["phone_detected"]:
        group_link = get_group_link_by_fanpage(state["fanpage_id"])
        
        await zalo_api.send_message(
            phone=state["phone_detected"],
            message=f"""Chào {state['customer_name']}!

Cảm ơn bạn đã quan tâm đến sản phẩm của chúng tôi.
Mời bạn tham gia nhóm Zalo để nhận:
- Ưu đãi độc quyền cho thành viên
- Cập nhật sản phẩm mới nhất  
- Hỗ trợ tư vấn 1-1 từ chuyên gia

👉 Link tham gia: {group_link}""")
```

---

## 3. Kiến Trúc Kỹ Thuật

### Sơ đồ tổng thể

```
┌─────────────────────────────────────────────────────────┐
│                    TẦNG TIẾP NHẬN                        │
│  Facebook Messenger ──┐                                  │
│  Zalo OA ─────────────┼──► Webhook Gateway (Node.js)     │
│  (Text / Audio / Ảnh) ┘         │                       │
└─────────────────────────────────┼───────────────────────┘
                                  │
┌─────────────────────────────────▼───────────────────────┐
│                  MESSAGE BUFFER LAYER                    │
│         Redis Debounce (3–5s) · Gộp tin rời rạc         │
└─────────────────────────────────┼───────────────────────┘
                                  │
┌─────────────────────────────────▼───────────────────────┐
│               LANGGRAPH STATE MACHINE                    │
│                                                          │
│  intent_classifier ──► route_by_intent                  │
│         │                    │                          │
│         ├── rag_retrieval     ├── admin_handoff          │
│         │         │          └── followup_node          │
│         └── llm_generate                                │
│                   │                                     │
│            response_splitter                            │
│                   │                                     │
│            media_selector                               │
│                   │                                     │
│            messenger_sender                             │
│                   │                                     │
│            crm_update ──► lead_notify                   │
└─────────────────────────────────────────────────────────┘
                                  │
┌─────────────────────────────────▼───────────────────────┐
│                    DATA LAYER                            │
│  Qdrant (vector) · Meilisearch (BM25) · Supabase (CRM)  │
│  Redis (cache/queue) · Cloudinary (media)               │
└─────────────────────────────────────────────────────────┘
                                  │
┌─────────────────────────────────▼───────────────────────┐
│               AUTOMATION LAYER (n8n)                    │
│  Follow-up Zalo · Lead Notify · Zalo Group Invite       │
│  Admin Alert · BullMQ Scheduler                         │
└─────────────────────────────────────────────────────────┘
```

### ChatState — Cấu trúc dữ liệu LangGraph

```python
class ChatState(TypedDict):
    # Identity
    psid: str                    # Facebook Page-Scoped User ID
    fanpage_id: str
    
    # Input
    raw_input: str               # Tin nhắn gốc
    input_type: str              # text | audio | image
    buffered_messages: list[str] # Tin nhắn sau debounce
    
    # Customer
    customer_name: str
    customer_phone: str | None
    purchase_history: list
    funnel_stage: str            # cold | warm | hot | customer
    lead_score: int
    
    # Processing
    intent: str
    entities: dict
    retrieved_docs: list
    
    # Response
    llm_response: str
    response_parts: list[str]
    media_to_send: list[dict]
    
    # Control
    admin_active: bool
    handoff_active: bool
    phone_detected: str | None
    
    # History
    messages: list               # LangGraph message history
```

---

## 4. Stack Công Nghệ

### 4.1 Combo khuyên dùng (Production-ready)

| Tầng | Công nghệ | Mục đích | Giấy phép |
|------|-----------|----------|-----------|
| **Bot Platform** | Botpress v12 | Visual flow + Messenger connector | Apache 2.0 |
| **Automation** | n8n (self-host) | Workflow, Zalo notify, scheduler | Fair-code |
| **AI Orchestration** | LangGraph | State machine hội thoại | MIT |
| **LLM** | GPT-4o / Qwen2.5 | Sinh ngôn ngữ | API / Apache |
| **Speech-to-Text** | faster-whisper | Audio → text tiếng Việt | MIT |
| **Vision** | GPT-4o Vision | Nhận dạng ảnh | API |
| **Embedding** | bge-m3 (BAAI) | Vector embedding tiếng Việt | MIT |
| **Vector DB** | Qdrant | Semantic search | Apache 2.0 |
| **Full-text Search** | Meilisearch | BM25 keyword search | MIT |
| **CRM Database** | Supabase | PostgreSQL + REST API | Apache 2.0 |
| **Cache / Queue** | Redis + BullMQ | Debounce, session, scheduler | BSD |
| **Media Storage** | Cloudinary / MinIO | Ảnh, PDF sản phẩm | Freemium / AGPL |
| **Monitoring** | Langfuse | LLM trace, eval, cost | MIT |
| **Dashboard** | Grafana | Metrics, conversion rate | AGPL |

### 4.2 Combo thay thế (Ít code hơn)

| Tầng | Thay bằng | Đánh đổi |
|------|-----------|----------|
| LangGraph + code | **Dify.ai** | Ít kiểm soát hơn, UI kéo thả |
| Qdrant + Meilisearch | **Weaviate** | Setup đơn giản hơn, tốn RAM |
| GPT-4o (API cost) | **Ollama + Qwen2.5** | Cần GPU, latency cao hơn |
| Supabase | **NocoDB** | Ít tính năng backend hơn |

### 4.3 Yêu cầu hạ tầng

**Tối thiểu (combo A — no-code):**
```
VPS 4 CPU / 8GB RAM / 80GB SSD
  └── Docker Compose: n8n + Qdrant + Redis + Supabase
Chi phí: ~$20–30/tháng (Hetzner, DigitalOcean)
```

**Khuyên dùng (combo B — production):**
```
VPS 8 CPU / 16GB RAM / 200GB SSD
  └── Docker Compose: tất cả services
Chi phí: ~$40–60/tháng
```

**Full local AI (combo C — GPU server):**
```
Server RTX 3090 / 24GB VRAM / 32GB RAM
  └── Ollama (Qwen2.5-72B-Q4) + faster-whisper + LLaVA
Chi phí: CapEx ~$1,500–2,000 (1 lần)
```

---

## 5. Lộ Trình Triển Khai

### Tổng quan timeline

```
Tuần:  1    2    3    4    5    6    7    8    9    10   11   12+
       ├────Phase 1────┤
                       ├──────────Phase 2──────────┤
                                                    ├───Phase 3───┤
                                                                   ├─Phase 4─►
```

---

### Phase 1 — Foundation (Tuần 1–3)

**Mục tiêu:** Kết nối kênh, webhook cơ bản, database khách hàng

**Công nghệ:** Manychat/Botpress + n8n + Supabase + Redis

#### Tuần 1
- [ ] Setup Fanpage → kết nối Botpress hoặc Manychat
- [ ] Cấu hình Facebook Webhook nhận message events
- [ ] Setup n8n server (Docker trên VPS)
- [ ] Tạo schema CRM trong Supabase: bảng `customers`, `conversations`, `messages`

#### Tuần 2
- [ ] Build webhook pipeline: nhận tin → parse → lưu Supabase
- [ ] Implement debounce buffer với Redis (3–5s timer)
- [ ] Setup Zalo OA, test gửi tin nhắn cơ bản
- [ ] Build flow thông báo SĐT → Zalo nhóm telesale

#### Tuần 3
- [ ] Test toàn bộ pipeline đầu vào
- [ ] Setup môi trường staging vs production
- [ ] Viết unit test cho debounce buffer
- [ ] **Deliverable:** Bot phản hồi cơ bản + CRM tự động + Alert SĐT

---

### Phase 2 — AI Core (Tuần 4–7)

**Mục tiêu:** Tích hợp LLM, RAG, xử lý đa phương thức

**Công nghệ:** LangGraph + GPT-4o + Qdrant + Meilisearch + bge-m3

#### Tuần 4
- [ ] Xây dựng Knowledge Base: thu thập nội dung sản phẩm, FAQ, chính sách
- [ ] Thiết kế cấu trúc chunk: parent-child chunking với metadata
- [ ] Setup Qdrant, embed KB với bge-m3, test semantic search

#### Tuần 5
- [ ] Setup Meilisearch cho BM25 full-text search tiếng Việt
- [ ] Implement hybrid search: kết hợp Qdrant + Meilisearch + Cohere Rerank
- [ ] Build `rag_retrieval_node` trong LangGraph

#### Tuần 6
- [ ] Tích hợp faster-whisper: audio message → transcript
- [ ] Tích hợp GPT-4o Vision: ảnh khách gửi → mô tả/nhận dạng
- [ ] Build `intent_classifier_node` với few-shot examples tiếng Việt

#### Tuần 7
- [ ] Viết system prompt cá nhân hóa (tên, fanpage, lịch sử)
- [ ] Setup LangGraph checkpointer với PostgreSQL (Supabase)
- [ ] Setup Langfuse logging cho toàn bộ pipeline
- [ ] **Deliverable:** Bot hiểu text/audio/ảnh + RAG đúng + Cá nhân hóa

---

### Phase 3 — Humanize (Tuần 8–10)

**Mục tiêu:** Giao tiếp giống người thật, gửi media, nhường admin

**Công nghệ:** Facebook Graph API v19 + Cloudinary + Redis TTL

#### Tuần 8
- [ ] Build `response_splitter_node`: chia câu trả lời thành 2–4 tin
- [ ] Implement typing indicator (`sender_action=typing_on`) + delay ngẫu nhiên
- [ ] Test cảm giác "người thật" với 20–30 kịch bản hội thoại

#### Tuần 9
- [ ] Xây Media Library: upload ảnh sản phẩm, báo giá PDF, chứng nhận
- [ ] Build `media_selector_node`: trigger media theo intent
- [ ] Implement `admin_handoff_node` với Facebook Handover Protocol
- [ ] Timer 30 phút: Redis TTL + cron job lấy lại quyền

#### Tuần 10
- [ ] Tinh chỉnh ngưỡng chia tin (A/B test độ dài)
- [ ] Test admin handoff với nhiều tình huống edge case
- [ ] Viết prompt cho từng loại media trigger
- [ ] **Deliverable:** Bot human-like + Media tự động + Admin handoff

---

### Phase 4 — Retention & Scale (Tuần 11–16)

**Mục tiêu:** Follow-up tự động, mời Zalo, monitoring, tối ưu

**Công nghệ:** n8n Cron + BullMQ + Zalo API + Grafana

#### Tuần 11–12
- [ ] Build follow-up sequence: D+1, D+3, D+7 qua Zalo OA
- [ ] Phân loại nội dung follow-up theo funnel stage (cold/warm/hot)
- [ ] Setup BullMQ jobs: delayed queue cho từng bước follow-up

#### Tuần 13
- [ ] Build flow mời nhóm Zalo: detect SĐT → gửi link → track trạng thái
- [ ] Integrate Facebook Sponsored Messages cho remarketing Messenger
- [ ] Test toàn bộ retention flow end-to-end

#### Tuần 14–15
- [ ] Setup Grafana dashboard: lead count, conversion rate, response time
- [ ] A/B test nội dung follow-up (tone, thời điểm, CTA)
- [ ] Tối ưu RAG: thêm/sửa chunk theo các câu hỏi thực tế của khách
- [ ] Load test hệ thống với 100+ concurrent conversations

#### Tuần 16
- [ ] Full system test
- [ ] Viết runbook vận hành
- [ ] Training nhân viên admin sử dụng dashboard
- [ ] **Deliverable:** Hệ thống hoàn chỉnh, production-ready

---

## 6. RAG Nâng Cao

### 6.1 Các vấn đề RAG truyền thống và giải pháp

| Vấn đề | Nguyên nhân | Giải pháp |
|--------|-------------|-----------|
| Chunk bị cắt giữa ý | Fixed-size chunking | Parent-child chunking |
| Chỉ semantic, bỏ sót keyword | Dense-only search | Hybrid: Dense + BM25 |
| Sai thứ tự kết quả | Không rerank | Cross-encoder reranker |
| Không hiểu quan hệ | Flat chunks | Knowledge graph |
| Hallucination | Ngưỡng confidence thấp | Confidence threshold + fallback |
| Tiếng Việt kém | Model Anh ngữ | bge-m3 + PhoBERT |

### 6.2 Kiến trúc Parent-Child Chunking

```
Document: "Hướng dẫn sử dụng Sản phẩm X"
│
├── Parent Chunk (500 tokens): Toàn bộ chương 1
│   ├── Child Chunk 1 (100 tokens): Phần giới thiệu
│   ├── Child Chunk 2 (100 tokens): Thành phần
│   └── Child Chunk 3 (100 tokens): Cách dùng
│
└── Parent Chunk (500 tokens): Toàn bộ chương 2
    ├── Child Chunk 4 (100 tokens): Lưu ý
    └── Child Chunk 5 (100 tokens): FAQ

Khi retrieval:
  → Tìm Child Chunk phù hợp nhất
  → Trả về Parent Chunk để có đủ context
```

### 6.3 Hybrid Search Pipeline

```python
async def hybrid_search(query: str, top_k: int = 5) -> list[Document]:
    
    # 1. Dense vector search (semantic)
    query_embedding = await embed(query)  # bge-m3
    dense_results = await qdrant.search(
        collection="products",
        query_vector=query_embedding,
        limit=20
    )
    
    # 2. Sparse keyword search (BM25)
    sparse_results = await meilisearch.search(
        index="products",
        query=query,
        limit=20
    )
    
    # 3. Reciprocal Rank Fusion
    fused = reciprocal_rank_fusion(dense_results, sparse_results)
    
    # 4. Cross-encoder rerank
    reranked = await cohere_rerank(query, fused[:20], top_n=top_k)
    
    # 5. Fetch parent chunk cho context đầy đủ
    return [fetch_parent_chunk(doc) for doc in reranked]
```

### 6.4 Metadata Schema cho Qdrant

```python
{
    "id": "chunk_001",
    "content": "Sản phẩm X giúp...",
    "metadata": {
        "source": "product_catalog",
        "product_id": "sp001",
        "category": "skincare",
        "fanpage_id": "fp_123",      # Filter theo fanpage
        "language": "vi",
        "chunk_type": "child",
        "parent_id": "parent_001",
        "last_updated": "2026-04-01"
    }
}
```

---

## 7. LangGraph — State Machine Hội Thoại

### 7.1 Cấu trúc Graph

```python
from langgraph.graph import StateGraph, END
from langgraph.checkpoint.postgres import PostgresSaver

def build_chatbot_graph():
    graph = StateGraph(ChatState)
    
    # Thêm các nodes
    graph.add_node("message_buffer",    message_buffer_node)
    graph.add_node("intent_classifier", intent_classifier_node)
    graph.add_node("rag_retrieval",     rag_retrieval_node)
    graph.add_node("llm_generate",      llm_generate_node)
    graph.add_node("response_splitter", response_splitter_node)
    graph.add_node("media_selector",    media_selector_node)
    graph.add_node("messenger_sender",  messenger_sender_node)
    graph.add_node("crm_update",        crm_update_node)
    graph.add_node("admin_handoff",     admin_handoff_node)
    graph.add_node("followup_node",     followup_schedule_node)
    graph.add_node("lead_notify",       lead_notify_node)
    
    # Entry point
    graph.set_entry_point("message_buffer")
    
    # Edges tuyến tính
    graph.add_edge("message_buffer",    "intent_classifier")
    graph.add_edge("rag_retrieval",     "llm_generate")
    graph.add_edge("llm_generate",      "response_splitter")
    graph.add_edge("response_splitter", "media_selector")
    graph.add_edge("media_selector",    "messenger_sender")
    graph.add_edge("messenger_sender",  "crm_update")
    
    # Conditional routing
    graph.add_conditional_edges(
        "intent_classifier",
        route_by_intent,
        {
            "main":         "rag_retrieval",
            "admin_online": "admin_handoff",
            "re_engage":    "followup_node",
        }
    )
    
    # Lead detection
    graph.add_conditional_edges(
        "crm_update",
        check_phone_detected,
        {
            "has_phone": "lead_notify",
            "no_phone":  END
        }
    )
    
    graph.add_edge("admin_handoff", END)
    graph.add_edge("followup_node", END)
    graph.add_edge("lead_notify",   END)
    
    # Checkpointer: lưu state giữa các turn
    checkpointer = PostgresSaver.from_conn_string(SUPABASE_URL)
    
    return graph.compile(checkpointer=checkpointer)
```

### 7.2 Invoke với thread_id

```python
async def handle_message(psid: str, message: dict):
    app = build_chatbot_graph()
    
    config = {
        "configurable": {
            "thread_id": psid  # Mỗi khách = 1 thread riêng
        }
    }
    
    result = await app.ainvoke(
        {"psid": psid, "new_message": message},
        config=config
    )
    
    return result
```

---

## 8. Opensource Theo Từng Tầng

### 8.1 Bảng so sánh đầy đủ

| Tầng | Tool 1 (Khuyên dùng) | Tool 2 (Thay thế) | Stars GitHub | Self-host |
|------|---------------------|-------------------|-------------|-----------|
| Bot Platform | Botpress v12 | Typebot | 13k / 7k | ✅ |
| AI Orchestration | LangGraph | Dify.ai | 10k / 50k | ✅ |
| LLM Local | Ollama + Qwen2.5 | LocalAI | 90k / 25k | ✅ |
| LLM API Proxy | LiteLLM | — | 15k | ✅ |
| Vector DB | Qdrant | Weaviate | 21k / 12k | ✅ |
| Full-text Search | Meilisearch | Typesense | 47k / 21k | ✅ |
| Embedding | bge-m3 | PhoBERT | — | ✅ |
| Speech-to-Text | faster-whisper | Whisper.cpp | 13k / 36k | ✅ |
| Vision | LLaVA (qua Ollama) | PaddleOCR | — / 43k | ✅ |
| Automation | n8n | Activepieces | 46k / 10k | ✅ |
| CRM/Database | Supabase | AppFlowy | 73k / 57k | ✅ |
| Cache/Queue | Redis + BullMQ | Valkey | — | ✅ |
| Monitoring LLM | Langfuse | Helicone | 7k / 2k | ✅ |
| Metrics | Grafana + Prometheus | — | 65k | ✅ |

### 8.2 Docker Compose cơ bản

```yaml
version: '3.8'

services:
  qdrant:
    image: qdrant/qdrant:latest
    ports: ["6333:6333"]
    volumes: ["./qdrant_data:/qdrant/storage"]

  meilisearch:
    image: getmeili/meilisearch:latest
    ports: ["7700:7700"]
    volumes: ["./meili_data:/meili_data"]

  redis:
    image: redis:alpine
    ports: ["6379:6379"]

  n8n:
    image: n8nio/n8n:latest
    ports: ["5678:5678"]
    environment:
      - N8N_BASIC_AUTH_ACTIVE=true
    volumes: ["./n8n_data:/home/node/.n8n"]

  langfuse:
    image: ghcr.io/langfuse/langfuse:latest
    ports: ["3000:3000"]
    environment:
      - DATABASE_URL=postgresql://...

  ollama:
    image: ollama/ollama:latest
    ports: ["11434:11434"]
    volumes: ["./ollama_models:/root/.ollama"]
    deploy:
      resources:
        reservations:
          devices:
            - driver: nvidia
              count: 1
              capabilities: [gpu]
```

---

## 9. Admin Dashboard

Admin Dashboard là giao diện web cho phép quản trị viên kiểm soát toàn bộ hệ thống chatbot mà **không cần đụng vào code**. Mọi thay đổi từ prompt, cấu hình AI, đến knowledge base đều được thực hiện tại đây và có hiệu lực ngay sau khi nhấn Deploy.

### 9.1 Các trang chức năng

| Trang | Mô tả | Người dùng chính |
|-------|-------|-----------------|
| **Dashboard** | Tổng quan metrics, hội thoại live, alerts | Admin, Manager |
| **Prompt Manager** | Chỉnh sửa toàn bộ prompt của bot | Admin AI |
| **Knowledge Base** | Quản lý tài liệu, re-embed, test RAG | Admin nội dung |
| **Flow Builder** | Xem và cấu hình luồng LangGraph | Dev / Admin |
| **Media Library** | Upload ảnh, báo giá, chứng nhận, feedback | Admin marketing |
| **Hội thoại** | Monitor live, tiếp quản, xem follow-up | Admin support |
| **Leads & CRM** | Danh sách lead, export, gửi Zalo | Telesale Manager |
| **Fanpages** | Cấu hình riêng từng fanpage | Admin |
| **Cài đặt** | API keys, LLM params, bot behavior | Super Admin |

---

### 9.2 Prompt Manager — Tính năng cốt lõi

Đây là tính năng quan trọng nhất của dashboard — cho phép **chỉnh sửa trực tiếp toàn bộ prompt** mà không cần deploy lại code.

#### Các prompt có thể chỉnh sửa

```
Prompt Manager
├── System Prompt         → Nhân cách, vai trò, quy tắc giao tiếp
├── Cá nhân hóa          → Gọi tên, lịch sử, phân khúc khách hàng
├── Phân loại Intent      → Routing logic, entity extraction
├── Follow-up
│   ├── D+1 Prompt       → Bám đuổi ngày 1
│   ├── D+3 Prompt       → Kèm social proof
│   └── D+7 Prompt       → Offer đặc biệt
└── Fallback             → Khi bot không chắc chắn
```

#### Biến động có thể dùng trong prompt

Mỗi prompt hỗ trợ các biến được inject tự động từ hệ thống:

| Biến | Mô tả | Ví dụ |
|------|-------|-------|
| `{customer_name}` | Tên Facebook của khách | Nguyễn Thị Mai |
| `{brand_name}` | Tên thương hiệu của fanpage | Mỹ phẩm ABC |
| `{fanpage_name}` | Tên fanpage nguồn | ABC Official |
| `{funnel_stage}` | Giai đoạn trong phễu | cold / warm / hot |
| `{purchase_history}` | Lịch sử mua hàng | Đã mua 2 lần |
| `{retrieved_context}` | Kết quả RAG | (nội dung KB) |
| `{confidence_score}` | Độ tin cậy của RAG | 0.87 |
| `{product_interest}` | Sản phẩm khách quan tâm | Combo 3 hộp |
| `{current_offer}` | Ưu đãi hiện tại | Giảm 20% + freeship |
| `{customer_gender}` | Giới tính | Nữ |
| `{purchase_count}` | Số lần mua | 3 lần |
| `{customer_tags}` | Tags phân loại | VIP, repeat_buyer |
| `{social_proof_text}` | Feedback khách khác | (nội dung review) |
| `{num_parts}` | Số tin cần chia | 3 |
| `{full_response}` | Câu trả lời cần chia | (LLM output) |
| `{clarifying_question}` | Câu hỏi làm rõ | Bạn muốn dùng cho da dầu hay da thường? |
| `{additional_rules}` | Quy tắc bổ sung từng fanpage | (cấu hình fanpage) |

#### Ví dụ System Prompt mẫu

```
Bạn là tư vấn viên của {brand_name}, một chuyên gia nhiệt tình và am hiểu sản phẩm.

Đang chat với khách hàng tên: {customer_name}
Nguồn fanpage: {fanpage_name}
Lịch sử mua hàng: {purchase_history}
Giai đoạn funnel: {funnel_stage}

## Phong cách giao tiếp:
- Gọi tên khách hàng một cách tự nhiên, không lặp lại mỗi câu
- Trả lời ngắn gọn, thân thiện như người thật
- Chia thành 2-3 đoạn ngắn, không viết dài một lần
- Dùng emoji phù hợp (không lạm dụng)

## Quy tắc:
- Không bịa thông tin sản phẩm
- Không hứa hẹn những gì chưa được xác nhận
- Khi không chắc → hỏi lại hoặc chuyển admin
- Luôn dẫn dắt đến hành động (đặt hàng, để lại SĐT)

{additional_rules}
```

---

### 9.3 Cài đặt hệ thống qua Dashboard

Toàn bộ tham số kỹ thuật được điều chỉnh qua UI, không cần sửa file `.env`:

#### Cấu hình LLM

```yaml
model: gpt-4o                    # Chọn model từ dropdown
temperature: 0.7                 # Slider 0.0 → 2.0
max_tokens: 800                  # Input số
confidence_threshold: 0.75       # Slider 0.0 → 1.0
```

#### Cấu hình RAG

```yaml
embedding_model: bge-m3
top_k: 5
chunk_size: 256
dense_weight: 0.6                # Slider
bm25_weight: 0.4                 # Slider
reranker: cohere-rerank-v3
```

#### Hành vi bot (Toggle on/off)

```yaml
debounce_buffer: true            # Đợi hết tin rời rạc
human_like_delay: true           # Typing indicator + delay
response_splitting: true         # Chia 2–4 tin nhắn
admin_handoff: true              # Nhường 30 phút
auto_media_send: true            # Gửi ảnh/PDF theo intent
lead_notify_zalo: true           # Push SĐT về Zalo
zalo_group_invite: true          # Mời vào nhóm Zalo
followup_auto: true              # Bám đuổi D+1/3/7
```

#### Timing

```yaml
debounce_time: 3                 # Giây (slider)
admin_handoff_timeout: 30        # Phút (slider)
min_typing_delay: 1.0            # Giây
max_typing_delay: 2.5            # Giây
```

---

### 9.4 Cấu hình riêng từng Fanpage

Mỗi fanpage có thể được cấu hình độc lập, cho phép một hệ thống phục vụ nhiều thương hiệu khác nhau:

```yaml
fanpage_id: "fp_123"
brand_name: "Mỹ phẩm ABC"
zalo_group_link: "https://zalo.me/g/abcxyz"
knowledge_base_mode: "shared + fanpage"    # Dùng KB chung + KB riêng
additional_rules: |
  Fanpage này tập trung sản phẩm skincare cao cấp.
  Ưu tiên tư vấn combo và gói VIP.
  Không giảm giá quá 15%.
bot_active: true
admin_handoff_enabled: true
```

---

### 9.5 Tech Stack cho Dashboard

| Thành phần | Công nghệ | Lý do |
|-----------|-----------|-------|
| Frontend | Next.js 14 + TypeScript | SSR, routing, DX tốt |
| UI Components | shadcn/ui + Tailwind | Đẹp, dễ customize |
| State | Zustand | Nhẹ, đơn giản |
| API Client | tRPC hoặc REST | Type-safe |
| Auth | NextAuth.js | Google / Email login |
| Real-time | Supabase Realtime | Live conversation updates |
| Charts | Recharts | Nhẹ, đẹp |
| Deploy | Vercel / VPS Docker | Nhanh, free tier |

#### Cấu trúc thư mục Dashboard

```
dashboard/
├── app/
│   ├── (auth)/
│   │   └── login/
│   ├── dashboard/
│   ├── prompts/
│   │   ├── page.tsx          # Danh sách prompt
│   │   └── [id]/edit/        # Editor prompt
│   ├── settings/
│   ├── leads/
│   ├── conversations/
│   ├── knowledge/
│   ├── flows/
│   ├── media/
│   └── fanpages/
├── components/
│   ├── prompt-editor/
│   │   ├── PromptCard.tsx    # Card chỉnh sửa prompt
│   │   ├── VarChip.tsx       # Chip biến động
│   │   └── CharCounter.tsx
│   ├── settings/
│   │   ├── LLMSettings.tsx
│   │   ├── RAGSettings.tsx
│   │   └── BehaviorToggles.tsx
│   └── shared/
└── lib/
    ├── api/                  # API calls đến backend
    ├── store/                # Zustand stores
    └── hooks/
```

#### API endpoints cần thiết

```typescript
// Prompt CRUD
GET    /api/prompts              → Lấy tất cả prompt
GET    /api/prompts/:id          → Lấy 1 prompt
PUT    /api/prompts/:id          → Cập nhật prompt
POST   /api/prompts/deploy       → Deploy tất cả prompt đang active

// Settings
GET    /api/settings             → Lấy cấu hình hiện tại
PUT    /api/settings             → Cập nhật cấu hình
POST   /api/settings/test-llm    → Test kết nối LLM
POST   /api/settings/test-rag    → Test RAG với query mẫu

// Knowledge Base
GET    /api/knowledge            → Danh sách tài liệu
POST   /api/knowledge/upload     → Upload tài liệu mới
POST   /api/knowledge/:id/reembed → Re-embed 1 tài liệu
DELETE /api/knowledge/:id        → Xoá tài liệu

// Fanpages
GET    /api/fanpages             → Danh sách fanpage
PUT    /api/fanpages/:id/config  → Cập nhật config fanpage

// Dashboard metrics
GET    /api/metrics/today        → Stats hôm nay
GET    /api/metrics/conversations → Hội thoại live
GET    /api/metrics/leads        → Danh sách lead
```

---

### 9.6 Phân quyền người dùng

```
Super Admin
  ├── Toàn quyền trên tất cả tính năng
  ├── Quản lý API keys
  └── Xem Audit log

Admin
  ├── Chỉnh sửa prompt
  ├── Upload knowledge base
  ├── Cấu hình fanpage
  └── Xem dashboard & leads

Content Manager
  ├── Chỉnh sửa prompt
  ├── Upload media
  └── Cập nhật knowledge base

Telesale Manager
  ├── Xem danh sách leads
  ├── Export CSV
  └── Xem lịch sử hội thoại
```

---

## 10. Chi Phí Ước Tính

### 10.1 Chi phí vận hành hàng tháng (sau khi build)

| Hạng mục | Combo A (No-code) | Combo B (Recommended) | Combo C (Full local) |
|----------|-------------------|----------------------|---------------------|
| LLM API (OpenAI) | $30–80 | $30–80 | $0 (local) |
| Embedding API | $5–15 | $0 (bge-m3 local) | $0 |
| VPS / Server | $20–30 | $40–60 | $0 (server riêng) |
| Manychat/Botpress | $15–45 | $0 (self-host) | $0 |
| Cohere Rerank | $5–10 | $5–10 | $0 (local model) |
| Zalo OA ZNS | ~$0.001/tin | ~$0.001/tin | ~$0.001/tin |
| **Tổng/tháng** | **~$75–180** | **~$75–150** | **~$5–10** |

> **Lưu ý Combo C:** Cần đầu tư ban đầu ~$1,500–2,000 cho GPU server (RTX 3090 hoặc thuê cloud GPU).

### 10.2 Chi phí xây dựng (một lần)

| Hạng mục | Tự làm (có dev) | Thuê agency |
|----------|-----------------|-------------|
| Phase 1 (3 tuần) | $0 (dev cost) | $1,500–3,000 |
| Phase 2 (4 tuần) | $0 | $3,000–6,000 |
| Phase 3 (3 tuần) | $0 | $2,000–4,000 |
| Phase 4 (6 tuần) | $0 | $3,000–5,000 |
| **Tổng** | **Dev time ~16 tuần** | **$9,500–18,000** |

---

## 11. Rủi Ro & Giải Pháp

### 11.1 Rủi ro kỹ thuật

| Rủi ro | Mức độ | Giải pháp |
|--------|--------|-----------|
| Facebook API thay đổi policy | Cao | Theo dõi changelog, test định kỳ |
| LLM hallucination | Trung bình | Confidence threshold + fallback + human review |
| Latency cao (> 3s) | Trung bình | Cache response phổ biến, stream response |
| Vector DB out of memory | Thấp | Monitoring RAM, scale theo nhu cầu |
| Whisper nhận dạng sai tiếng Việt | Trung bình | Fine-tune với audio tiếng Việt, có fallback text |
| Zalo API rate limit | Thấp | Queue + exponential backoff |

### 11.2 Rủi ro vận hành

| Rủi ro | Giải pháp |
|--------|-----------|
| Bot trả lời sai gây khách khó chịu | Confidence threshold + escalate to human |
| Spam detection của Facebook | Randomize delay, không gửi bulk |
| Knowledge base lỗi thời | Pipeline cập nhật KB hàng tuần |
| Admin quên lấy lại quyền | Timer tự động 30 phút |

### 11.3 Fallback khi bot không chắc

```python
CONFIDENCE_THRESHOLD = 0.75

async def llm_generate_node(state: ChatState) -> ChatState:
    response, confidence = await generate_with_confidence(state)
    
    if confidence < CONFIDENCE_THRESHOLD:
        # Không chắc → hỏi lại hoặc chuyển người
        state["response"] = (
            f"Xin lỗi {state['customer_name']}, "
            "để tư vấn chính xác hơn bạn có thể cho mình biết thêm "
            "về nhu cầu cụ thể không? Hoặc mình có thể kết nối bạn "
            "với chuyên gia tư vấn ngay bây giờ."
        )
        state["needs_escalation"] = True
    else:
        state["response"] = response
    
    return state
```

---

## 12. Checklist Triển Khai

### Phase 1 ✅
- [ ] Facebook App tạo và approved
- [ ] Webhook endpoint hoạt động và verify thành công
- [ ] Supabase schema tạo đầy đủ
- [ ] n8n server chạy và kết nối Zalo
- [ ] Redis debounce buffer hoạt động đúng
- [ ] CRM tự động lưu khi có tin nhắn mới
- [ ] Alert SĐT test thành công qua Zalo

### Phase 2 ✅
- [ ] Knowledge Base > 100 câu hỏi/sản phẩm
- [ ] Qdrant embed xong toàn bộ KB
- [ ] Hybrid search test accuracy > 80%
- [ ] faster-whisper nhận dạng audio test OK
- [ ] GPT-4o Vision nhận dạng ảnh sản phẩm OK
- [ ] LangGraph checkpointer lưu state đúng
- [ ] Langfuse logging trace đầy đủ

### Phase 3 ✅
- [ ] Response splitter chia tin tự nhiên
- [ ] Typing delay cảm giác như người thật
- [ ] Media Library upload đủ ảnh/PDF
- [ ] Media trigger đúng theo intent
- [ ] Admin handoff hoạt động
- [ ] Timer 30 phút tự lấy lại quyền đúng

### Phase 4 ✅
- [ ] Follow-up D+1/3/7 chạy đúng giờ
- [ ] Zalo group invite gửi khi có SĐT
- [ ] Grafana dashboard có đủ metrics
- [ ] A/B test follow-up setup
- [ ] Load test 100 concurrent conversations OK
- [ ] Runbook vận hành viết xong
- [ ] Training nhân viên hoàn thành

---

## Phụ Lục

### A. Cấu trúc thư mục dự án

```
chatbot-sales/
├── apps/
│   ├── webhook/          # Node.js webhook receiver
│   ├── bot-engine/       # LangGraph + LangChain
│   └── admin-dashboard/  # Next.js dashboard
├── packages/
│   ├── rag/              # RAG pipeline (Python)
│   ├── media/            # Media Library manager
│   └── zalo-client/      # Zalo API wrapper
├── infra/
│   ├── docker-compose.yml
│   ├── docker-compose.prod.yml
│   └── nginx.conf
├── scripts/
│   ├── seed-knowledge-base.py
│   ├── update-embeddings.py
│   └── test-rag-accuracy.py
└── n8n-workflows/
    ├── followup-sequence.json
    ├── lead-notify.json
    └── zalo-group-invite.json
```

### B. Biến môi trường cần thiết

```env
# Facebook
FB_PAGE_ACCESS_TOKEN=
FB_VERIFY_TOKEN=
FB_APP_SECRET=
FB_PAGE_INBOX_APP_ID=

# OpenAI
OPENAI_API_KEY=

# Zalo
ZALO_ACCESS_TOKEN=
ZALO_OA_ID=
ZALO_GROUP_NOTIFY_ID=

# Database
SUPABASE_URL=
SUPABASE_KEY=
REDIS_URL=

# Search
QDRANT_URL=
QDRANT_API_KEY=
MEILISEARCH_URL=
MEILISEARCH_KEY=

# Monitoring  
LANGFUSE_PUBLIC_KEY=
LANGFUSE_SECRET_KEY=

# Cohere (rerank)
COHERE_API_KEY=
```

### C. Tài liệu tham khảo

- [Facebook Messenger Platform Docs](https://developers.facebook.com/docs/messenger-platform)
- [Facebook Handover Protocol](https://developers.facebook.com/docs/messenger-platform/handover-protocol)
- [LangGraph Documentation](https://langchain-ai.github.io/langgraph/)
- [Qdrant Documentation](https://qdrant.tech/documentation/)
- [Zalo OA API](https://developers.zalo.me/docs)
- [faster-whisper](https://github.com/SYSTRAN/faster-whisper)
- [bge-m3 Model](https://huggingface.co/BAAI/bge-m3)
- [n8n Documentation](https://docs.n8n.io)

---

*Tài liệu này được cập nhật lần cuối: Tháng 4, 2026*  
*Phiên bản: 1.0*
