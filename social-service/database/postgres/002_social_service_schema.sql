CREATE TABLE IF NOT EXISTS fanpages (
    id                VARCHAR(36) PRIMARY KEY,
    name              VARCHAR(255) NOT NULL,
    channel           VARCHAR(20) NOT NULL,
    page_id           VARCHAR(100) NOT NULL,
    access_token      TEXT NOT NULL DEFAULT '',
    bot_enabled       BOOLEAN NOT NULL DEFAULT TRUE,
    handoff_minutes   INTEGER NOT NULL DEFAULT 30,
    zalo_notify_phone VARCHAR(20) NOT NULL DEFAULT '',
    created_at        TIMESTAMPTZ NOT NULL,
    updated_at        TIMESTAMPTZ NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_fanpages_page_id ON fanpages(page_id);

CREATE TABLE IF NOT EXISTS customers (
    id           VARCHAR(36) PRIMARY KEY,
    psid         VARCHAR(100) NOT NULL DEFAULT '',
    zalo_id      VARCHAR(100) NOT NULL DEFAULT '',
    fanpage_id   VARCHAR(36) NOT NULL,
    name         VARCHAR(255) NOT NULL DEFAULT '',
    phone        VARCHAR(20) NOT NULL DEFAULT '',
    avatar_url   TEXT NOT NULL DEFAULT '',
    funnel_stage VARCHAR(20) NOT NULL DEFAULT 'cold',
    lead_score   INTEGER NOT NULL DEFAULT 0,
    notes        TEXT NOT NULL DEFAULT '',
    last_seen_at TIMESTAMPTZ NOT NULL,
    created_at   TIMESTAMPTZ NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_customers_fanpage_psid ON customers(fanpage_id, psid);
CREATE INDEX IF NOT EXISTS idx_customers_fanpage_zalo ON customers(fanpage_id, zalo_id);
CREATE INDEX IF NOT EXISTS idx_customers_funnel_stage ON customers(funnel_stage);
CREATE INDEX IF NOT EXISTS idx_customers_phone ON customers(phone);

CREATE TABLE IF NOT EXISTS conversations (
    id           VARCHAR(36) PRIMARY KEY,
    customer_id  VARCHAR(36) NOT NULL,
    fanpage_id   VARCHAR(36) NOT NULL,
    channel      VARCHAR(20) NOT NULL,
    status       VARCHAR(20) NOT NULL DEFAULT 'active',
    admin_active BOOLEAN NOT NULL DEFAULT FALSE,
    started_at   TIMESTAMPTZ NOT NULL,
    updated_at   TIMESTAMPTZ NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_conversations_customer_id ON conversations(customer_id);
CREATE INDEX IF NOT EXISTS idx_conversations_fanpage_id ON conversations(fanpage_id);
CREATE INDEX IF NOT EXISTS idx_conversations_status ON conversations(status);
CREATE INDEX IF NOT EXISTS idx_conversations_updated_at ON conversations(updated_at);

CREATE TABLE IF NOT EXISTS messages (
    id              VARCHAR(36) PRIMARY KEY,
    conversation_id VARCHAR(36) NOT NULL,
    role            VARCHAR(10) NOT NULL,
    type            VARCHAR(10) NOT NULL,
    content         TEXT NOT NULL,
    media_url       TEXT,
    sent_at         TIMESTAMPTZ NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_messages_conv_sent ON messages(conversation_id, sent_at);

CREATE TABLE IF NOT EXISTS leads (
    id              VARCHAR(36) PRIMARY KEY,
    customer_id     VARCHAR(36) NOT NULL UNIQUE,
    fanpage_id      VARCHAR(36) NOT NULL,
    conversation_id VARCHAR(36) NOT NULL DEFAULT '',
    phone           VARCHAR(20) NOT NULL DEFAULT '',
    status          VARCHAR(20) NOT NULL DEFAULT 'pending',
    note            TEXT NOT NULL DEFAULT '',
    detected_at     TIMESTAMPTZ NOT NULL,
    updated_at      TIMESTAMPTZ NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_leads_status ON leads(status);
CREATE INDEX IF NOT EXISTS idx_leads_fanpage_id ON leads(fanpage_id);
CREATE INDEX IF NOT EXISTS idx_leads_detected_at ON leads(detected_at);

CREATE TABLE IF NOT EXISTS media_library (
    id         VARCHAR(36) PRIMARY KEY,
    fanpage_id VARCHAR(36) NOT NULL,
    name       VARCHAR(255) NOT NULL,
    category   VARCHAR(30) NOT NULL,
    url        TEXT NOT NULL,
    mime_type  VARCHAR(100) NOT NULL DEFAULT '',
    tags       JSONB,
    created_at TIMESTAMPTZ NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_media_fanpage_category ON media_library(fanpage_id, category);

CREATE TABLE IF NOT EXISTS quality_jobs (
    id              VARCHAR(36) PRIMARY KEY,
    fanpage_id      VARCHAR(36) NOT NULL DEFAULT '',
    name            VARCHAR(255) NOT NULL,
    job_type        VARCHAR(50) NOT NULL,
    rules_content   TEXT NOT NULL DEFAULT '',
    rules_config    TEXT NOT NULL DEFAULT '',
    skip_conditions TEXT NOT NULL DEFAULT '',
    ai_provider     VARCHAR(50) NOT NULL DEFAULT 'claude',
    ai_model        VARCHAR(100) NOT NULL DEFAULT '',
    schedule_type   VARCHAR(20) NOT NULL DEFAULT 'manual',
    schedule_cron   VARCHAR(100) NOT NULL DEFAULT '',
    output_config   TEXT NOT NULL DEFAULT '[]',
    active          BOOLEAN NOT NULL DEFAULT TRUE,
    last_run_at     TIMESTAMPTZ NULL,
    last_run_status VARCHAR(20) NOT NULL DEFAULT '',
    created_at      TIMESTAMPTZ NOT NULL,
    updated_at      TIMESTAMPTZ NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_quality_jobs_fanpage_id ON quality_jobs(fanpage_id);
CREATE INDEX IF NOT EXISTS idx_quality_jobs_active ON quality_jobs(active);

CREATE TABLE IF NOT EXISTS quality_job_runs (
    id            VARCHAR(36) PRIMARY KEY,
    job_id        VARCHAR(36) NOT NULL,
    status        VARCHAR(20) NOT NULL DEFAULT 'running',
    triggered_by  VARCHAR(30) NOT NULL DEFAULT 'manual',
    started_at    TIMESTAMPTZ NOT NULL,
    finished_at   TIMESTAMPTZ NULL,
    summary       TEXT NOT NULL DEFAULT '{}',
    error_message TEXT NOT NULL DEFAULT '',
    created_at    TIMESTAMPTZ NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_quality_job_runs_job_id ON quality_job_runs(job_id);
CREATE INDEX IF NOT EXISTS idx_quality_job_runs_status ON quality_job_runs(status);
CREATE INDEX IF NOT EXISTS idx_quality_job_runs_started_at ON quality_job_runs(started_at);

CREATE TABLE IF NOT EXISTS quality_results (
    id              VARCHAR(36) PRIMARY KEY,
    job_run_id      VARCHAR(36) NOT NULL,
    conversation_id VARCHAR(36) NOT NULL,
    result_type     VARCHAR(50) NOT NULL,
    verdict         VARCHAR(30) NOT NULL DEFAULT '',
    score           INTEGER NOT NULL DEFAULT 0,
    rule_name       VARCHAR(255) NOT NULL DEFAULT '',
    evidence        TEXT NOT NULL DEFAULT '',
    explanation     TEXT NOT NULL DEFAULT '',
    suggestion      TEXT NOT NULL DEFAULT '',
    detail          TEXT NOT NULL DEFAULT '',
    ai_raw_response TEXT NOT NULL DEFAULT '',
    created_at      TIMESTAMPTZ NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_quality_results_job_run_id ON quality_results(job_run_id);
CREATE INDEX IF NOT EXISTS idx_quality_results_conversation_id ON quality_results(conversation_id);
CREATE INDEX IF NOT EXISTS idx_quality_results_result_type ON quality_results(result_type);
CREATE INDEX IF NOT EXISTS idx_quality_results_verdict ON quality_results(verdict);

CREATE TABLE IF NOT EXISTS quality_settings (
    "key"      VARCHAR(100) PRIMARY KEY,
    value      TEXT NOT NULL DEFAULT '',
    updated_at TIMESTAMPTZ NOT NULL
);

INSERT INTO quality_settings ("key", value, updated_at)
VALUES
  ('ai_provider',  'claude',            NOW()),
  ('ai_model',     'claude-sonnet-4-6', NOW()),
  ('ai_api_key',   '',                  NOW()),
  ('ai_batch_mode','true',              NOW()),
  ('ai_batch_size','5',                 NOW()),
  ('ai_max_tokens','16384',             NOW())
ON CONFLICT ("key") DO NOTHING;

CREATE TABLE IF NOT EXISTS candidate_profiles (
    id                     VARCHAR(36) PRIMARY KEY,
    customer_id            VARCHAR(36) NOT NULL UNIQUE,
    fanpage_id             VARCHAR(36) NOT NULL,
    channel                VARCHAR(20) NOT NULL,
    external_user_id       VARCHAR(100) NOT NULL DEFAULT '',
    captured_date          DATE NOT NULL,
    facebook_name          VARCHAR(255) NOT NULL DEFAULT '',
    full_name              VARCHAR(255) NOT NULL DEFAULT '',
    contact_phone          VARCHAR(20) NOT NULL DEFAULT '',
    phone_detected         BOOLEAN NOT NULL DEFAULT FALSE,
    id_card_number         VARCHAR(30) NOT NULL DEFAULT '',
    permanent_address      TEXT NOT NULL DEFAULT '',
    current_address        TEXT NOT NULL DEFAULT '',
    id_card_issue_date     DATE NULL,
    date_of_birth          DATE NULL,
    gender                 VARCHAR(20) NOT NULL DEFAULT '',
    care_staff             VARCHAR(255) NOT NULL DEFAULT '',
    candidate_status       VARCHAR(100) NOT NULL DEFAULT '',
    note                   TEXT NOT NULL DEFAULT '',
    applied_position       VARCHAR(100) NOT NULL DEFAULT '',
    interview_schedule     TIMESTAMPTZ NULL,
    available_start_time   TIMESTAMPTZ NULL,
    zalo_id_card_image_url TEXT NOT NULL DEFAULT '',
    id_card_verified       BOOLEAN NOT NULL DEFAULT FALSE,
    id_card_confidence     NUMERIC(5,2) NOT NULL DEFAULT 0,
    id_card_extracted_json JSONB NULL,
    created_at             TIMESTAMPTZ NOT NULL,
    updated_at             TIMESTAMPTZ NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_candidate_fanpage ON candidate_profiles(fanpage_id);
CREATE INDEX IF NOT EXISTS idx_candidate_phone_detected ON candidate_profiles(phone_detected);
CREATE INDEX IF NOT EXISTS idx_candidate_id_card_verified ON candidate_profiles(id_card_verified);
