CREATE TABLE drive_oauth_challenges (
  state_hash TEXT PRIMARY KEY,
  verifier_encrypted TEXT NOT NULL,
  nonce_hash TEXT NOT NULL,
  actor_sub TEXT NOT NULL REFERENCES users(sub),
  expires_at INTEGER NOT NULL
);
CREATE TABLE drive_connection (
  id TEXT PRIMARY KEY CHECK(id='studio'),
  account_sub TEXT NOT NULL,
  email TEXT NOT NULL,
  refresh_encrypted TEXT NOT NULL,
  scope TEXT NOT NULL,
  connected_at INTEGER NOT NULL
);
