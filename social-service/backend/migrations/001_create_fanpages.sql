CREATE TABLE IF NOT EXISTS fanpages (
    id               VARCHAR(36)  NOT NULL PRIMARY KEY,
    name             VARCHAR(255) NOT NULL,
    channel          VARCHAR(20)  NOT NULL COMMENT 'messenger | zalo',
    page_id          VARCHAR(100) NOT NULL,
    access_token     TEXT         NOT NULL DEFAULT '',
    bot_enabled      TINYINT(1)   NOT NULL DEFAULT 1,
    handoff_minutes  INT          NOT NULL DEFAULT 30,
    zalo_notify_phone VARCHAR(20) NOT NULL DEFAULT '',
    created_at       DATETIME     NOT NULL,
    updated_at       DATETIME     NOT NULL,
    INDEX idx_page_id (page_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
