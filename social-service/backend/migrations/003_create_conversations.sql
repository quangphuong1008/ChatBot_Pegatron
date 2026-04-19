CREATE TABLE IF NOT EXISTS conversations (
    id           VARCHAR(36) NOT NULL PRIMARY KEY,
    customer_id  VARCHAR(36) NOT NULL,
    fanpage_id   VARCHAR(36) NOT NULL,
    channel      VARCHAR(20) NOT NULL COMMENT 'messenger | zalo',
    status       VARCHAR(20) NOT NULL DEFAULT 'active' COMMENT 'active|admin|closed',
    admin_active TINYINT(1)  NOT NULL DEFAULT 0,
    started_at   DATETIME    NOT NULL,
    updated_at   DATETIME    NOT NULL,
    INDEX idx_customer   (customer_id),
    INDEX idx_fanpage    (fanpage_id),
    INDEX idx_status     (status),
    INDEX idx_updated_at (updated_at)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
