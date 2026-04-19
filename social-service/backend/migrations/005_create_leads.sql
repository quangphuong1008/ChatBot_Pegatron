CREATE TABLE IF NOT EXISTS leads (
    id              VARCHAR(36) NOT NULL PRIMARY KEY,
    customer_id     VARCHAR(36) NOT NULL,
    fanpage_id      VARCHAR(36) NOT NULL,
    conversation_id VARCHAR(36) NOT NULL DEFAULT '',
    phone           VARCHAR(20) NOT NULL DEFAULT '',
    status          VARCHAR(20) NOT NULL DEFAULT 'pending' COMMENT 'pending|contacted|converted|lost',
    note            TEXT        NOT NULL DEFAULT '',
    detected_at     DATETIME    NOT NULL,
    updated_at      DATETIME    NOT NULL,
    UNIQUE KEY uq_customer (customer_id),
    INDEX idx_status       (status),
    INDEX idx_fanpage      (fanpage_id),
    INDEX idx_detected_at  (detected_at)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
