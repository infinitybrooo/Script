CREATE TABLE IF NOT EXISTS maintenance_boundary (
  id INTEGER PRIMARY KEY CHECK (id = 1),
  origin TEXT NOT NULL,
  enabled INTEGER NOT NULL DEFAULT 0 CHECK (enabled IN (0,1))
);
CREATE TABLE IF NOT EXISTS maintenance_assertions (
  jti TEXT PRIMARY KEY,
  expires_at INTEGER NOT NULL
);
