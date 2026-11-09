-- Dedicated OAuth grants for Work. Google/Drive credentials remain in their existing store.
CREATE TABLE mcp_clients (
 id TEXT PRIMARY KEY, name TEXT NOT NULL, redirects TEXT NOT NULL, created_at INTEGER NOT NULL
);
CREATE TABLE mcp_authorizations (
 id TEXT PRIMARY KEY, client_id TEXT NOT NULL REFERENCES mcp_clients(id),
 redirect_uri TEXT NOT NULL, resource TEXT NOT NULL, scope TEXT NOT NULL,
 state TEXT NOT NULL, challenge TEXT NOT NULL, consent_hash TEXT NOT NULL,
 google_state_hash TEXT UNIQUE, google_verifier TEXT, nonce_hash TEXT,
 user_sub TEXT REFERENCES users(sub), code_hash TEXT UNIQUE, expires_at INTEGER NOT NULL
);
CREATE TABLE mcp_grants (
 id TEXT PRIMARY KEY, client_id TEXT NOT NULL REFERENCES mcp_clients(id),
 user_sub TEXT NOT NULL REFERENCES users(sub), resource TEXT NOT NULL, scope TEXT NOT NULL,
 access_hash TEXT UNIQUE NOT NULL, refresh_hash TEXT UNIQUE NOT NULL,
 access_expires INTEGER NOT NULL, expires_at INTEGER NOT NULL, revoked INTEGER NOT NULL DEFAULT 0
);
CREATE INDEX mcp_authorizations_expiry ON mcp_authorizations(expires_at);
CREATE INDEX mcp_grants_user ON mcp_grants(user_sub);
