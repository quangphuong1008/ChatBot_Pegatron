-- ── Social Service — Database Init ───────────────────────────────────────────
-- Combines migrations 001–010 into a single bootstrap script.
-- Compatible with MySQL 8.0+

CREATE DATABASE IF NOT EXISTS social_service
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE social_service;

-- ── 001: Fanpages ─────────────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS fanpages (
    id                VARCHAR(36)  NOT NULL PRIMARY KEY,
    name              VARCHAR(255) NOT NULL,
    channel           VARCHAR(20)  NOT NULL COMMENT 'messenger | zalo',
    page_id           VARCHAR(100) NOT NULL,
    access_token      TEXT NULL,
    bot_enabled       TINYINT(1)   NOT NULL DEFAULT 1,
    handoff_minutes   INT          NOT NULL DEFAULT 30,
    zalo_notify_phone VARCHAR(20)  NOT NULL DEFAULT '',
    created_at        DATETIME     NOT NULL,
    updated_at        DATETIME     NOT NULL,
    INDEX idx_page_id (page_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ── 002: Customers ────────────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS customers (
    id           VARCHAR(36)  NOT NULL PRIMARY KEY,
    psid         VARCHAR(100) NOT NULL DEFAULT '' COMMENT 'Facebook Page-Scoped User ID',
    zalo_id      VARCHAR(100) NOT NULL DEFAULT '',
    fanpage_id   VARCHAR(36)  NOT NULL,
    name         VARCHAR(255) NOT NULL DEFAULT '',
    phone        VARCHAR(20)  NOT NULL DEFAULT '',
    avatar_url   TEXT NULL,
    funnel_stage VARCHAR(20)  NOT NULL DEFAULT 'cold' COMMENT 'cold|warm|hot|customer',
    lead_score   INT          NOT NULL DEFAULT 0,
    notes        TEXT NOT NULL,
    last_seen_at DATETIME     NOT NULL,
    created_at   DATETIME     NOT NULL,
    INDEX idx_fanpage_psid (fanpage_id, psid),
    INDEX idx_fanpage_zalo (fanpage_id, zalo_id),
    INDEX idx_funnel_stage (funnel_stage),
    INDEX idx_phone (phone)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ── 003: Conversations ────────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS conversations (
    id           VARCHAR(36) NOT NULL PRIMARY KEY,
    customer_id  VARCHAR(36) NOT NULL,
    fanpage_id   VARCHAR(36) NOT NULL,
    channel      VARCHAR(20) NOT NULL COMMENT 'messenger | zalo',
    status       VARCHAR(20) NOT NULL DEFAULT 'active' COMMENT 'active|admin|closed',
    admin_active TINYINT(1)  NOT NULL DEFAULT 0,
    started_at   DATETIME    NOT NULL,
    updated_at   DATETIME    NOT NULL,
    INDEX idx_customer (customer_id),
    INDEX idx_fanpage (fanpage_id),
    INDEX idx_status (status),
    INDEX idx_updated_at (updated_at)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ── 004: Messages ─────────────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS messages (
    id              VARCHAR(36) NOT NULL PRIMARY KEY,
    conversation_id VARCHAR(36) NOT NULL,
    role            VARCHAR(10) NOT NULL COMMENT 'user|bot|admin',
    type            VARCHAR(10) NOT NULL COMMENT 'text|audio|image',
    content         TEXT NOT NULL,
    media_url       TEXT NULL,
    sent_at         DATETIME NOT NULL,
    INDEX idx_conv_sent (conversation_id, sent_at)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ── 005: Leads ────────────────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS leads (
    id              VARCHAR(36) NOT NULL PRIMARY KEY,
    customer_id     VARCHAR(36) NOT NULL,
    fanpage_id      VARCHAR(36) NOT NULL,
    conversation_id VARCHAR(36) NOT NULL DEFAULT '',
    phone           VARCHAR(20) NOT NULL DEFAULT '',
    status          VARCHAR(20) NOT NULL DEFAULT 'pending' COMMENT 'pending|contacted|converted|lost',
    note            TEXT NOT NULL,
    detected_at     DATETIME NOT NULL,
    updated_at      DATETIME NOT NULL,
    UNIQUE KEY uq_customer (customer_id),
    INDEX idx_status (status),
    INDEX idx_fanpage (fanpage_id),
    INDEX idx_detected_at (detected_at)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ── 006: Media Library ────────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS media_library (
    id         VARCHAR(36)  NOT NULL PRIMARY KEY,
    fanpage_id VARCHAR(36)  NOT NULL,
    name       VARCHAR(255) NOT NULL,
    category   VARCHAR(30)  NOT NULL COMMENT 'product|feedback|certificate|price_card',
    url        TEXT NOT NULL,
    mime_type  VARCHAR(100) NOT NULL DEFAULT '',
    tags       JSON,
    created_at DATETIME NOT NULL,
    INDEX idx_fanpage_category (fanpage_id, category)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ── 007: Quality Jobs ─────────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS quality_jobs (
    id               VARCHAR(36)  NOT NULL PRIMARY KEY,
    fanpage_id       VARCHAR(36)  NOT NULL DEFAULT '' COMMENT 'empty = all fanpages',
    name             VARCHAR(255) NOT NULL,
    job_type         VARCHAR(50)  NOT NULL COMMENT 'qc_analysis | classification | bot_performance',
    rules_content    MEDIUMTEXT NULL COMMENT 'markdown rules for qc_analysis',
    rules_config     MEDIUMTEXT NULL COMMENT 'JSON rules array for classification',
    skip_conditions  TEXT NOT NULL,
    ai_provider      VARCHAR(50)  NOT NULL DEFAULT 'claude' COMMENT 'claude | gemini',
    ai_model         VARCHAR(100) NOT NULL DEFAULT '',
    schedule_type    VARCHAR(20)  NOT NULL DEFAULT 'manual' COMMENT 'manual | cron',
    schedule_cron    VARCHAR(100) NOT NULL DEFAULT '',
    output_config    TEXT NOT NULL COMMENT 'JSON: [{type:telegram,...}]',
    active           TINYINT(1)   NOT NULL DEFAULT 1,
    last_run_at      DATETIME NULL,
    last_run_status  VARCHAR(20)  NOT NULL DEFAULT '',
    created_at       DATETIME NOT NULL,
    updated_at       DATETIME NOT NULL,
    INDEX idx_fanpage_id (fanpage_id),
    INDEX idx_active (active)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ── 008: Quality Job Runs ─────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS quality_job_runs (
    id            VARCHAR(36) NOT NULL PRIMARY KEY,
    job_id        VARCHAR(36) NOT NULL,
    status        VARCHAR(20) NOT NULL DEFAULT 'running' COMMENT 'running | success | error | cancelled',
    triggered_by  VARCHAR(30) NOT NULL DEFAULT 'manual' COMMENT 'manual | scheduler',
    started_at    DATETIME NOT NULL,
    finished_at   DATETIME NULL,
    summary       TEXT NOT NULL COMMENT 'JSON progress metrics',
    error_message TEXT NOT NULL,
    created_at    DATETIME NOT NULL,
    INDEX idx_job_id (job_id),
    INDEX idx_status (status),
    INDEX idx_started (started_at)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ── 009: Quality Results ──────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS quality_results (
    id               VARCHAR(36)  NOT NULL PRIMARY KEY,
    job_run_id       VARCHAR(36)  NOT NULL,
    conversation_id  VARCHAR(36)  NOT NULL,
    result_type      VARCHAR(50)  NOT NULL COMMENT 'conversation_evaluation | qc_violation | classification_tag | bot_score',
    verdict          VARCHAR(30)  NOT NULL DEFAULT '' COMMENT 'PASS | FAIL | SKIP | NGHIEM_TRONG | CAN_CAI_THIEN',
    score            INT          NOT NULL DEFAULT 0,
    rule_name        VARCHAR(255) NOT NULL DEFAULT '',
    evidence         TEXT NOT NULL,
    explanation      TEXT NOT NULL,
    suggestion       TEXT NOT NULL,
    detail           MEDIUMTEXT NOT NULL COMMENT 'JSON: {review, summary, confidence, ...}',
    ai_raw_response  MEDIUMTEXT NOT NULL,
    created_at       DATETIME NOT NULL,
    INDEX idx_job_run_id (job_run_id),
    INDEX idx_conversation_id (conversation_id),
    INDEX idx_result_type (result_type),
    INDEX idx_verdict (verdict)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ── 010: Quality Settings ─────────────────────────────────────────────────────
CREATE TABLE IF NOT EXISTS quality_settings (
    `key`      VARCHAR(100) NOT NULL PRIMARY KEY,
    value      TEXT NOT NULL,
    updated_at DATETIME NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT IGNORE INTO quality_settings (`key`, value, updated_at)
VALUES
  ('ai_provider',   'claude',            NOW()),
  ('ai_model',      'claude-sonnet-4-6', NOW()),
  ('ai_api_key',    '',                  NOW()),
  ('ai_batch_mode', 'true',              NOW()),
  ('ai_batch_size', '5',                 NOW()),
  ('ai_max_tokens', '16384',             NOW());