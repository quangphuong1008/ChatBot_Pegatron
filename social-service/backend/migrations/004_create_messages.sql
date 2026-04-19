CREATE TABLE IF NOT EXISTS messages (
    id              VARCHAR(36)  NOT NULL PRIMARY KEY,
    conversation_id VARCHAR(36)  NOT NULL,
    role            VARCHAR(10)  NOT NULL COMMENT 'user|bot|admin',
    type            VARCHAR(10)  NOT NULL COMMENT 'text|audio|image',
    content         TEXT         NOT NULL,
    media_url       TEXT,
    sent_at         DATETIME     NOT NULL,
    INDEX idx_conv_sent (conversation_id, sent_at)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
