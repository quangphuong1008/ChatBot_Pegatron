CREATE TABLE IF NOT EXISTS customers (
    id            VARCHAR(36)  NOT NULL PRIMARY KEY,
    psid          VARCHAR(100) NOT NULL DEFAULT '' COMMENT 'Facebook Page-Scoped User ID',
    zalo_id       VARCHAR(100) NOT NULL DEFAULT '',
    fanpage_id    VARCHAR(36)  NOT NULL,
    name          VARCHAR(255) NOT NULL DEFAULT '',
    phone         VARCHAR(20)  NOT NULL DEFAULT '',
    avatar_url    TEXT         NOT NULL DEFAULT '',
    funnel_stage  VARCHAR(20)  NOT NULL DEFAULT 'cold' COMMENT 'cold|warm|hot|customer',
    lead_score    INT          NOT NULL DEFAULT 0,
    notes         TEXT         NOT NULL DEFAULT '',
    last_seen_at  DATETIME     NOT NULL,
    created_at    DATETIME     NOT NULL,
    INDEX idx_fanpage_psid   (fanpage_id, psid),
    INDEX idx_fanpage_zalo   (fanpage_id, zalo_id),
    INDEX idx_funnel_stage   (funnel_stage),
    INDEX idx_phone          (phone)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
