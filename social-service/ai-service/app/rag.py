from __future__ import annotations

"""
Lớp RAG: retrieve context từ Qdrant/Postgres và upsert chunk vào Postgres.

Ý tưởng chính:
- Embed query -> truy xuất top-k đoạn liên quan.
- Cắt context về giới hạn ký tự để nhét vào prompt an toàn.
- Với Postgres, tính cosine similarity ở tầng ứng dụng.
"""

import json
import math
from dataclasses import dataclass
from typing import Any

import httpx
import psycopg
from psycopg.rows import dict_row

from app.config import get_settings
from app.model_factory import build_embedding_model
from app.models import RAGUpsertItem, RAGUpsertResponse


@dataclass
class RAGRetrieveResult:
    provider: str
    collection: str
    top_k: int
    chunks: list[str]
    scores: list[float]
    embedding_provider: str
    embedding_model: str
    embedding_dimensions: int


def _truncate_context(chunks: list[str], max_chars: int) -> str:
    """Ghép nhiều chunk thành 1 context nhưng không vượt quá max_chars."""
    out: list[str] = []
    total = 0
    for idx, chunk in enumerate(chunks, start=1):
        if not chunk:
            continue
        line = f"[{idx}] {chunk.strip()}"
        if total + len(line) > max_chars:
            break
        out.append(line)
        total += len(line)
    return "\n\n".join(out)


def _cosine_similarity(a: list[float], b: list[float]) -> float:
    """Tính cosine similarity giữa 2 vector cùng số chiều."""
    if not a or not b or len(a) != len(b):
        return 0.0
    dot = sum(x * y for x, y in zip(a, b))
    norm_a = math.sqrt(sum(x * x for x in a))
    norm_b = math.sqrt(sum(y * y for y in b))
    if norm_a == 0 or norm_b == 0:
        return 0.0
    return dot / (norm_a * norm_b)


def _safe_ident(name: str, label: str) -> str:
    # Chặn SQL injection với schema/table name.
    if not name.replace("_", "").isalnum():
        raise ValueError(f"{label} must contain only letters, numbers, underscore")
    return name


def _pg_connection():
    s = get_settings()
    return psycopg.connect(
        host=s.PG_HOST,
        port=s.PG_PORT,
        user=s.PG_USER,
        password=s.PG_PASSWORD,
        dbname=s.PG_DATABASE,
        row_factory=dict_row,
    )


def _pg_target() -> tuple[str, str, str]:
    s = get_settings()
    schema = _safe_ident(s.PG_SCHEMA, "PG_SCHEMA")
    table = _safe_ident(s.PG_RAG_TABLE, "PG_RAG_TABLE")
    fq = f'"{schema}"."{table}"'
    return schema, table, fq


def _ensure_postgres_table() -> str:
    """Tự tạo schema/table/index nếu bật PG_RAG_AUTO_CREATE_TABLE."""
    s = get_settings()
    schema, table, fq = _pg_target()
    if not s.PG_RAG_AUTO_CREATE_TABLE:
        return f"{schema}.{table}"

    with _pg_connection() as conn:
        with conn.cursor() as cur:
            cur.execute(f'CREATE SCHEMA IF NOT EXISTS "{schema}"')
            cur.execute(
                f"""
                CREATE TABLE IF NOT EXISTS {fq} (
                  id BIGSERIAL PRIMARY KEY,
                  chunk_id VARCHAR(191) NOT NULL,
                  namespace VARCHAR(191) NOT NULL DEFAULT 'default',
                  content TEXT NOT NULL,
                  embedding JSONB NOT NULL,
                  metadata JSONB NULL,
                  updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                  UNIQUE (chunk_id, namespace)
                )
                """
            )
            cur.execute(
                f'CREATE INDEX IF NOT EXISTS "{table}_namespace_idx" ON {fq} (namespace)'
            )
        conn.commit()
    return f"{schema}.{table}"


def _extract_text(payload: dict[str, Any]) -> str:
    """Lấy text từ payload Qdrant theo một số key phổ biến."""
    if not isinstance(payload, dict):
        return ""
    for key in ("text", "content", "chunk", "document", "body"):
        value = payload.get(key)
        if isinstance(value, str) and value.strip():
            return value
    return ""


def _qdrant_headers(api_key: str) -> dict[str, str]:
    headers = {"Content-Type": "application/json"}
    if api_key:
        headers["api-key"] = api_key
    return headers


def _retrieve_qdrant(query: str) -> tuple[RAGRetrieveResult, str]:
    s = get_settings()
    if not s.QDRANT_URL:
        raise ValueError("QDRANT_URL is required for RAG_PROVIDER=qdrant")
    if not s.QDRANT_COLLECTION:
        raise ValueError("QDRANT_COLLECTION is required for RAG_PROVIDER=qdrant")

    emb_provider, emb_model, embedder = build_embedding_model(s)
    vector = embedder.embed_query(query.strip())
    if not vector:
        raise ValueError("embedding vector is empty")

    body = {
        "vector": vector,
        "limit": max(1, s.RAG_TOP_K),
        "with_payload": True,
        "with_vector": False,
        "score_threshold": s.RAG_SCORE_THRESHOLD,
    }

    with httpx.Client(timeout=15) as client:
        r = client.post(
            f"{s.QDRANT_URL.rstrip('/')}/collections/{s.QDRANT_COLLECTION}/points/query",
            headers=_qdrant_headers(s.QDRANT_API_KEY),
            json=body,
        )
        r.raise_for_status()
        raw = r.json()

    points = raw.get("result", {}).get("points", [])
    chunks: list[str] = []
    scores: list[float] = []
    for point in points:
        text = _extract_text(point.get("payload", {}))
        if text:
            chunks.append(text)
            scores.append(float(point.get("score", 0.0)))

    result = RAGRetrieveResult(
        provider="qdrant",
        collection=s.QDRANT_COLLECTION,
        top_k=max(1, s.RAG_TOP_K),
        chunks=chunks,
        scores=scores,
        embedding_provider=emb_provider,
        embedding_model=emb_model,
        embedding_dimensions=len(vector),
    )
    return result, _truncate_context(chunks, s.RAG_MAX_CONTEXT_CHARS)


def _retrieve_postgres(query: str, namespace: str = "") -> tuple[RAGRetrieveResult, str]:
    s = get_settings()
    table_name = _ensure_postgres_table()
    _, _, fq = _pg_target()

    emb_provider, emb_model, embedder = build_embedding_model(s)
    query_vector = embedder.embed_query(query.strip())
    if not query_vector:
        raise ValueError("embedding vector is empty")

    target_namespace = (namespace or "default").strip()
    scan_limit = max(s.RAG_TOP_K, s.PG_RAG_SCAN_LIMIT)

    # Lấy các bản ghi mới nhất rồi chấm điểm cosine ở app layer.
    sql = f"""
    SELECT chunk_id, namespace, content, embedding
    FROM {fq}
    WHERE namespace = %s
    ORDER BY updated_at DESC
    LIMIT %s
    """
    with _pg_connection() as conn:
        with conn.cursor() as cur:
            cur.execute(sql, (target_namespace, scan_limit))
            rows = list(cur.fetchall())

    scored: list[tuple[float, str]] = []
    for row in rows:
        emb = row.get("embedding")
        if isinstance(emb, str):
            try:
                emb = json.loads(emb)
            except json.JSONDecodeError:
                continue
        if not isinstance(emb, list):
            continue
        try:
            doc_vec = [float(v) for v in emb]
        except (TypeError, ValueError):
            continue
        score = _cosine_similarity(query_vector, doc_vec)
        if score >= s.RAG_SCORE_THRESHOLD:
            scored.append((score, str(row.get("content", ""))))

    scored.sort(key=lambda x: x[0], reverse=True)
    top = scored[: max(1, s.RAG_TOP_K)]
    chunks = [chunk for _, chunk in top if chunk]
    scores = [score for score, _ in top]

    result = RAGRetrieveResult(
        provider="postgres",
        collection=table_name,
        top_k=max(1, s.RAG_TOP_K),
        chunks=chunks,
        scores=scores,
        embedding_provider=emb_provider,
        embedding_model=emb_model,
        embedding_dimensions=len(query_vector),
    )
    return result, _truncate_context(chunks, s.RAG_MAX_CONTEXT_CHARS)


def retrieve_context(query: str, namespace: str = "") -> tuple[RAGRetrieveResult, str]:
    """API chung: router sang Qdrant hoặc Postgres theo cấu hình."""
    s = get_settings()
    if not query or not query.strip():
        raise ValueError("query must not be empty")

    provider = (s.RAG_PROVIDER or "").strip().lower()
    if provider == "qdrant":
        return _retrieve_qdrant(query)
    if provider == "postgres":
        return _retrieve_postgres(query, namespace=namespace)
    raise ValueError(f"Unsupported RAG_PROVIDER: {s.RAG_PROVIDER}")


def upsert_postgres_chunks(items: list[RAGUpsertItem]) -> RAGUpsertResponse:
    """Upsert danh sách chunk vào Postgres (kèm embedding)."""
    s = get_settings()
    if (s.RAG_PROVIDER or "").strip().lower() != "postgres":
        raise ValueError("upsert_postgres_chunks requires RAG_PROVIDER=postgres")
    if not items:
        raise ValueError("items must not be empty")

    table_name = _ensure_postgres_table()
    _, _, fq = _pg_target()
    _, _, embedder = build_embedding_model(s)

    sql = f"""
    INSERT INTO {fq} (chunk_id, namespace, content, embedding, metadata, updated_at)
    VALUES (%s, %s, %s, %s::jsonb, %s::jsonb, NOW())
    ON CONFLICT (chunk_id, namespace)
    DO UPDATE SET
      content = EXCLUDED.content,
      embedding = EXCLUDED.embedding,
      metadata = EXCLUDED.metadata,
      updated_at = NOW()
    """

    count = 0
    with _pg_connection() as conn:
        with conn.cursor() as cur:
            for item in items:
                content = item.content.strip()
                if not content:
                    continue

                vector = embedder.embed_query(content)
                if not vector:
                    continue

                cur.execute(
                    sql,
                    (
                        item.chunkId.strip(),
                        (item.namespace or "default").strip(),
                        content,
                        json.dumps(vector, ensure_ascii=False),
                        json.dumps(item.metadata or {}, ensure_ascii=False),
                    ),
                )
                count += 1
        conn.commit()

    return RAGUpsertResponse(
        provider="postgres",
        tableOrCollection=table_name,
        upserted=count,
    )
