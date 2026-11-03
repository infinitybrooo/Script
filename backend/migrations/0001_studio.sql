-- Local/staging schema only. Never applied to the public CheatGuys site.
CREATE TABLE users (
  sub TEXT PRIMARY KEY, email TEXT NOT NULL UNIQUE, display_name TEXT NOT NULL,
  role TEXT NOT NULL CHECK(role IN ('administrator','editor','commenter','reader')),
  active INTEGER NOT NULL DEFAULT 1 CHECK(active IN (0,1)),
  verified_at INTEGER NOT NULL
);
CREATE TABLE founder_candidates (
  email TEXT PRIMARY KEY, verified_sub TEXT UNIQUE REFERENCES users(sub),
  verified_at INTEGER
);
CREATE TABLE sessions (
  token_hash TEXT PRIMARY KEY, user_sub TEXT NOT NULL REFERENCES users(sub),
  expires_at INTEGER NOT NULL
);
CREATE TABLE login_challenges (
  id TEXT PRIMARY KEY, nonce_hash TEXT NOT NULL, expires_at INTEGER NOT NULL,
  consumed INTEGER NOT NULL DEFAULT 0 CHECK(consumed IN (0,1))
);
CREATE TABLE projects (
  id TEXT PRIMARY KEY, name TEXT NOT NULL, provider TEXT NOT NULL DEFAULT 'Local',
  drive_folder_id TEXT
);
CREATE TABLE project_permissions (
  project_id TEXT NOT NULL REFERENCES projects(id), user_sub TEXT NOT NULL REFERENCES users(sub),
  role TEXT NOT NULL CHECK(role IN ('editor','commenter','reader')),
  PRIMARY KEY(project_id,user_sub)
);
CREATE TABLE admin_events (
  id TEXT PRIMARY KEY, actor_sub TEXT NOT NULL, action TEXT NOT NULL,
  target_sub TEXT, at INTEGER NOT NULL
);
-- The database, not just the UI, prevents removal of the last active admin.
CREATE TRIGGER protect_last_admin_update BEFORE UPDATE OF role,active ON users
WHEN OLD.role='administrator' AND OLD.active=1
 AND (NEW.role!='administrator' OR NEW.active!=1)
 AND (SELECT COUNT(*) FROM users WHERE role='administrator' AND active=1)<=1
BEGIN SELECT RAISE(ABORT,'last_active_administrator'); END;
CREATE TRIGGER protect_last_admin_delete BEFORE DELETE ON users
WHEN OLD.role='administrator' AND OLD.active=1
 AND (SELECT COUNT(*) FROM users WHERE role='administrator' AND active=1)<=1
BEGIN SELECT RAISE(ABORT,'last_active_administrator'); END;
