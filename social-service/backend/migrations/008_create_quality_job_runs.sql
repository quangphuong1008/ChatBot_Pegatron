CREATE TABLE IF NOT EXISTS quality_job_runs (
    id            VARCHAR(36)   NOT NULL PRIMARY KEY,
    job_id        VARCHAR(36)   NOT NULL,
    status        VARCHAR(20)   NOT NULL DEFAULT 'running' COMMENT 'running | success | error | cancelled',
    triggered_by  VARCHAR(30)   NOT NULL DEFAULT 'manual' COMMENT 'manual | scheduler',
    started_at    DATETIME      NOT NULL,
    finished_at   DATETIME      NULL,
    summary       TEXT          NOT NULL DEFAULT '{}' COMMENT 'JSON progress metrics',
    error_message TEXT          NOT NULL DEFAULT '',
    created_at    DATETIME      NOT NULL,
    INDEX idx_job_id    (job_id),
    INDEX idx_status    (status),
    INDEX idx_started   (started_at)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
