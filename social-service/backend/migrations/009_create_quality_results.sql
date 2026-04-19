CREATE TABLE IF NOT EXISTS quality_results (
    id               VARCHAR(36)   NOT NULL PRIMARY KEY,
    job_run_id       VARCHAR(36)   NOT NULL,
    conversation_id  VARCHAR(36)   NOT NULL,
    result_type      VARCHAR(50)   NOT NULL COMMENT 'conversation_evaluation | qc_violation | classification_tag | bot_score',
    verdict          VARCHAR(30)   NOT NULL DEFAULT '' COMMENT 'PASS | FAIL | SKIP | NGHIEM_TRONG | CAN_CAI_THIEN',
    score            INT           NOT NULL DEFAULT 0,
    rule_name        VARCHAR(255)  NOT NULL DEFAULT '',
    evidence         TEXT          NOT NULL DEFAULT '',
    explanation      TEXT          NOT NULL DEFAULT '',
    suggestion       TEXT          NOT NULL DEFAULT '',
    detail           MEDIUMTEXT    NOT NULL DEFAULT '' COMMENT 'JSON: {review, summary, confidence, ...}',
    ai_raw_response  MEDIUMTEXT    NOT NULL DEFAULT '',
    created_at       DATETIME      NOT NULL,
    INDEX idx_job_run_id      (job_run_id),
    INDEX idx_conversation_id (conversation_id),
    INDEX idx_result_type     (result_type),
    INDEX idx_verdict         (verdict)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
