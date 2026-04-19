CREATE TABLE IF NOT EXISTS media_library (
    id         VARCHAR(36)  NOT NULL PRIMARY KEY,
    fanpage_id VARCHAR(36)  NOT NULL,
    name       VARCHAR(255) NOT NULL,
    category   VARCHAR(30)  NOT NULL COMMENT 'product|feedback|certificate|price_card',
    url        TEXT         NOT NULL,
    mime_type  VARCHAR(100) NOT NULL DEFAULT '',
    tags       JSON,
    created_at DATETIME     NOT NULL,
    INDEX idx_fanpage_category (fanpage_id, category)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
