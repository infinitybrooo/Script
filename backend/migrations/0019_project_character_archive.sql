CREATE TABLE project_character_status (
  project_id TEXT NOT NULL,
  character_id TEXT NOT NULL,
  revision INTEGER NOT NULL,
  archived INTEGER NOT NULL CHECK(archived IN (0,1)),
  PRIMARY KEY (project_id,character_id,revision),
  FOREIGN KEY (project_id,character_id,revision)
    REFERENCES project_character_history(project_id,character_id,revision) ON DELETE CASCADE
);
