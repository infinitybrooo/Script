CREATE TABLE mobile_logins (
 id TEXT PRIMARY KEY, state_hash TEXT UNIQUE NOT NULL, proof_hash TEXT NOT NULL,
 verifier_encrypted TEXT NOT NULL, nonce_hash TEXT NOT NULL, expires_at INTEGER NOT NULL,
 claimed INTEGER NOT NULL DEFAULT 0, result_encrypted TEXT, error TEXT
);
CREATE INDEX mobile_login_expiry ON mobile_logins(expires_at);
