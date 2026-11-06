CREATE TABLE android_releases (
 id TEXT PRIMARY KEY,
 channel TEXT NOT NULL CHECK(channel IN ('stable','beta')),
 version TEXT NOT NULL,
 version_code INTEGER NOT NULL CHECK(version_code>0),
 package TEXT NOT NULL,
 size INTEGER NOT NULL CHECK(size>0),
 sha256 TEXT NOT NULL,
 certificate_sha256 TEXT NOT NULL,
 min_sdk INTEGER NOT NULL,
 notes TEXT NOT NULL,
 provider TEXT NOT NULL CHECK(provider IN ('drive','r2')),
 artifact_id TEXT NOT NULL,
 artifact_version TEXT NOT NULL,
 published_at INTEGER NOT NULL,
 published_by TEXT NOT NULL,
 revoked_at INTEGER,
 UNIQUE(channel,version_code)
);
CREATE INDEX android_releases_latest ON android_releases(channel,version_code DESC);
