CREATE TABLE IF NOT EXISTS windows_releases (
 id TEXT PRIMARY KEY, channel TEXT NOT NULL CHECK(channel IN ('stable','beta')),
 version TEXT NOT NULL, version_code INTEGER NOT NULL, size INTEGER NOT NULL,
 sha256 TEXT NOT NULL, artifact_id TEXT NOT NULL, artifact_version TEXT NOT NULL,
 envelope_json TEXT NOT NULL, published_at INTEGER NOT NULL, published_by TEXT NOT NULL REFERENCES users(sub),
 revoked_at INTEGER, UNIQUE(channel,version_code)
);
