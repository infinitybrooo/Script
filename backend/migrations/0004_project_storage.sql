ALTER TABLE projects ADD COLUMN system_key TEXT;
ALTER TABLE projects ADD COLUMN drive_folder_name TEXT;
ALTER TABLE projects ADD COLUMN storage_state TEXT NOT NULL DEFAULT 'unconfigured';
CREATE UNIQUE INDEX project_system_key ON projects(system_key) WHERE system_key IS NOT NULL;
CREATE UNIQUE INDEX project_name_normalized ON projects(lower(trim(name)));
CREATE UNIQUE INDEX project_drive_root ON projects(drive_folder_id) WHERE drive_folder_id IS NOT NULL;
CREATE TABLE project_storage_plans (
  id TEXT PRIMARY KEY, actor_sub TEXT NOT NULL REFERENCES users(sub),
  project_id TEXT NOT NULL, spec_json TEXT NOT NULL, preview_json TEXT NOT NULL,
  expires_at INTEGER NOT NULL, completed INTEGER NOT NULL DEFAULT 0, progress_index INTEGER NOT NULL DEFAULT 0
);
CREATE TABLE project_storage_leases (
  project_id TEXT PRIMARY KEY, owner TEXT NOT NULL, expires_at INTEGER NOT NULL
);
CREATE TABLE project_storage_folders (
  project_id TEXT NOT NULL REFERENCES projects(id), path TEXT NOT NULL,
  drive_id TEXT NOT NULL, state TEXT NOT NULL CHECK(state IN ('reserved','ready')),
  PRIMARY KEY(project_id,path)
);
CREATE TABLE project_storage_layout (
  project_id TEXT NOT NULL REFERENCES projects(id), key TEXT NOT NULL,
  path TEXT NOT NULL, drive_id TEXT NOT NULL,
  PRIMARY KEY(project_id,key)
);
CREATE TABLE project_storage_roots (
  root_key TEXT PRIMARY KEY, project_id TEXT NOT NULL UNIQUE REFERENCES projects(id)
);
