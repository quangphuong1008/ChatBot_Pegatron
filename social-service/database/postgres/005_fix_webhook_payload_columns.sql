-- Fix schema drift for webhook_incoming_payloads on legacy deployments.
-- Canonical shape:
--   channel/external_page_id/sender_id/event_name: VARCHAR
--   payload_json: JSONB

DO $$
BEGIN
    IF EXISTS (
        SELECT 1
        FROM information_schema.columns
        WHERE table_schema = 'public'
          AND table_name = 'webhook_incoming_payloads'
          AND column_name = 'channel'
          AND data_type IN ('json', 'jsonb')
    ) THEN
        ALTER TABLE public.webhook_incoming_payloads
            ALTER COLUMN channel TYPE VARCHAR(32)
            USING trim(both '"' FROM channel::text);
    END IF;

    IF EXISTS (
        SELECT 1
        FROM information_schema.columns
        WHERE table_schema = 'public'
          AND table_name = 'webhook_incoming_payloads'
          AND column_name = 'event_name'
          AND data_type IN ('json', 'jsonb')
    ) THEN
        ALTER TABLE public.webhook_incoming_payloads
            ALTER COLUMN event_name TYPE VARCHAR(100)
            USING trim(both '"' FROM event_name::text);
    END IF;

    IF EXISTS (
        SELECT 1
        FROM information_schema.columns
        WHERE table_schema = 'public'
          AND table_name = 'webhook_incoming_payloads'
          AND column_name = 'external_page_id'
          AND data_type IN ('json', 'jsonb')
    ) THEN
        ALTER TABLE public.webhook_incoming_payloads
            ALTER COLUMN external_page_id TYPE VARCHAR(255)
            USING trim(both '"' FROM external_page_id::text);
    END IF;

    IF EXISTS (
        SELECT 1
        FROM information_schema.columns
        WHERE table_schema = 'public'
          AND table_name = 'webhook_incoming_payloads'
          AND column_name = 'sender_id'
          AND data_type IN ('json', 'jsonb')
    ) THEN
        ALTER TABLE public.webhook_incoming_payloads
            ALTER COLUMN sender_id TYPE VARCHAR(255)
            USING trim(both '"' FROM sender_id::text);
    END IF;
END $$;

