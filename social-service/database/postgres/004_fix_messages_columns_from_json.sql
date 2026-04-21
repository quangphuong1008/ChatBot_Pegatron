-- Fix production drift: some deployments have messages.role/type/content as json/jsonb.
-- Canonical schema (002_social_service_schema.sql) expects:
--   role    VARCHAR(10)
--   type    VARCHAR(10)
--   content TEXT
--
-- This migration is idempotent and only alters columns when they are json/jsonb.

DO $$
BEGIN
    IF EXISTS (
        SELECT 1
        FROM information_schema.columns
        WHERE table_schema = 'public'
          AND table_name = 'messages'
          AND column_name = 'role'
          AND data_type IN ('json', 'jsonb')
    ) THEN
        ALTER TABLE public.messages
            ALTER COLUMN role TYPE VARCHAR(10)
            USING trim(both '"' FROM role::text);
    END IF;

    IF EXISTS (
        SELECT 1
        FROM information_schema.columns
        WHERE table_schema = 'public'
          AND table_name = 'messages'
          AND column_name = 'type'
          AND data_type IN ('json', 'jsonb')
    ) THEN
        ALTER TABLE public.messages
            ALTER COLUMN type TYPE VARCHAR(10)
            USING trim(both '"' FROM type::text);
    END IF;

    IF EXISTS (
        SELECT 1
        FROM information_schema.columns
        WHERE table_schema = 'public'
          AND table_name = 'messages'
          AND column_name = 'content'
          AND data_type IN ('json', 'jsonb')
    ) THEN
        ALTER TABLE public.messages
            ALTER COLUMN content TYPE TEXT
            USING trim(both '"' FROM content::text);
    END IF;
END $$;

