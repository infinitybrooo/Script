-- Account authorizations are independent of founders and project permissions.
CREATE TABLE invitations (
  email TEXT PRIMARY KEY,
  role TEXT NOT NULL CHECK(role IN ('administrator','editor','commenter','reader')),
  status TEXT NOT NULL CHECK(status IN ('pending','accepted','revoked')),
  created_by TEXT NOT NULL REFERENCES users(sub),
  created_at INTEGER NOT NULL,
  expires_at INTEGER NOT NULL,
  accepted_sub TEXT REFERENCES users(sub)
);
CREATE INDEX sessions_by_user ON sessions(user_sub);
CREATE INDEX project_permissions_by_user ON project_permissions(user_sub);
