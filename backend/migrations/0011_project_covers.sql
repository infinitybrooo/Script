CREATE TABLE IF NOT EXISTS project_covers(project_id TEXT PRIMARY KEY REFERENCES projects(id),image TEXT,version INTEGER NOT NULL,updated_at INTEGER NOT NULL);

CREATE TABLE IF NOT EXISTS project_character_images(project_id TEXT NOT NULL REFERENCES projects(id),character_id TEXT NOT NULL,image TEXT,version INTEGER NOT NULL,updated_at INTEGER NOT NULL,PRIMARY KEY(project_id,character_id));
