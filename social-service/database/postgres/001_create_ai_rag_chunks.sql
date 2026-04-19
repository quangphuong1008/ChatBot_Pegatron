-- PostgreSQL migration for AI RAG embedding storage
-- Compatible with ai-service/app/rag.py (embedding column as JSONB array of floats)

BEGIN;

CREATE SCHEMA IF NOT EXISTS public;

CREATE TABLE IF NOT EXISTS public.ai_rag_chunks (
    id BIGSERIAL PRIMARY KEY,
    chunk_id VARCHAR(191) NOT NULL,
    namespace VARCHAR(191) NOT NULL DEFAULT 'default',
    content TEXT NOT NULL,
    embedding JSONB NOT NULL,
    metadata JSONB NULL,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT uq_ai_rag_chunks_chunk_namespace UNIQUE (chunk_id, namespace),
    CONSTRAINT ck_ai_rag_chunks_embedding_array CHECK (jsonb_typeof(embedding) = 'array')
);

CREATE INDEX IF NOT EXISTS idx_ai_rag_chunks_namespace
    ON public.ai_rag_chunks (namespace);

CREATE INDEX IF NOT EXISTS idx_ai_rag_chunks_updated_at
    ON public.ai_rag_chunks (updated_at DESC);

-- Optional helper: cosine similarity for JSONB vector arrays.
-- Returns NULL when vector dimensions mismatch or zero-vector detected.
CREATE OR REPLACE FUNCTION public.cosine_similarity_jsonb(a JSONB, b JSONB)
RETURNS DOUBLE PRECISION
LANGUAGE plpgsql
IMMUTABLE
AS $$
DECLARE
    len_a INT;
    len_b INT;
    i INT;
    va DOUBLE PRECISION;
    vb DOUBLE PRECISION;
    dot DOUBLE PRECISION := 0;
    norm_a DOUBLE PRECISION := 0;
    norm_b DOUBLE PRECISION := 0;
BEGIN
    IF jsonb_typeof(a) <> 'array' OR jsonb_typeof(b) <> 'array' THEN
        RETURN NULL;
    END IF;

    len_a := jsonb_array_length(a);
    len_b := jsonb_array_length(b);

    IF len_a = 0 OR len_b = 0 OR len_a <> len_b THEN
        RETURN NULL;
    END IF;

    FOR i IN 0..len_a - 1 LOOP
        va := (a ->> i)::DOUBLE PRECISION;
        vb := (b ->> i)::DOUBLE PRECISION;
        dot := dot + (va * vb);
        norm_a := norm_a + (va * va);
        norm_b := norm_b + (vb * vb);
    END LOOP;

    IF norm_a = 0 OR norm_b = 0 THEN
        RETURN NULL;
    END IF;

    RETURN dot / sqrt(norm_a * norm_b);
END;
$$;

COMMIT;

-- Example semantic query (replace :query_embedding with your JSON array):
-- SELECT chunk_id, namespace, content,
--        public.cosine_similarity_jsonb(embedding, :query_embedding::jsonb) AS score
-- FROM public.ai_rag_chunks
-- WHERE namespace = 'fanpage-uuid'
-- ORDER BY score DESC NULLS LAST
-- LIMIT 5;
