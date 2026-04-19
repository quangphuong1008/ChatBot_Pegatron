CREATE TABLE IF NOT EXISTS core_users (
    id BIGSERIAL PRIMARY KEY,
    email VARCHAR(255) NOT NULL UNIQUE,
    name VARCHAR(255) NOT NULL,
    created_at TIMESTAMPTZ NOT NULL,
    updated_at TIMESTAMPTZ NOT NULL
);

CREATE TABLE IF NOT EXISTS core_sso_tickets (
    ticket VARCHAR(128) NOT NULL PRIMARY KEY,
    user_id BIGINT NOT NULL,
    expires_at TIMESTAMPTZ NOT NULL,
    used_at TIMESTAMPTZ NULL,
    created_at TIMESTAMPTZ NOT NULL,
    CONSTRAINT fk_core_sso_user FOREIGN KEY (user_id) REFERENCES core_users(id)
        ON DELETE CASCADE ON UPDATE CASCADE
);

CREATE INDEX IF NOT EXISTS idx_core_sso_tickets_user ON core_sso_tickets(user_id);
CREATE INDEX IF NOT EXISTS idx_core_sso_tickets_expires ON core_sso_tickets(expires_at);
