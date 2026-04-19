CREATE TABLE IF NOT EXISTS quality_settings (
    `key`      VARCHAR(100) NOT NULL PRIMARY KEY,
    value      TEXT         NOT NULL DEFAULT '',
    updated_at DATETIME     NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Seed default values
INSERT IGNORE INTO quality_settings (`key`, value, updated_at)
VALUES
  ('ai_provider',  'claude',             NOW()),
  ('ai_model',     'claude-sonnet-4-6',  NOW()),
  ('ai_api_key',   '',                   NOW()),
  ('ai_batch_mode','true',               NOW()),
  ('ai_batch_size','5',                  NOW()),
  ('ai_max_tokens','16384',              NOW());
