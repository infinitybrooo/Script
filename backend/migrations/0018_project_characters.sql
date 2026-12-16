CREATE TABLE project_characters (
  project_id TEXT NOT NULL REFERENCES projects(id) ON DELETE CASCADE,
  character_id TEXT NOT NULL,
  revision INTEGER NOT NULL CHECK(revision > 0),
  profile TEXT NOT NULL CHECK(json_valid(profile)),
  actor_sub TEXT NOT NULL,
  updated_at INTEGER NOT NULL,
  PRIMARY KEY (project_id, character_id)
);
CREATE TABLE project_character_history (
  project_id TEXT NOT NULL,
  character_id TEXT NOT NULL,
  revision INTEGER NOT NULL,
  profile TEXT NOT NULL,
  actor_sub TEXT NOT NULL,
  updated_at INTEGER NOT NULL,
  PRIMARY KEY (project_id, character_id, revision),
  FOREIGN KEY (project_id, character_id) REFERENCES project_characters(project_id, character_id) ON DELETE CASCADE
);
CREATE TRIGGER project_character_created AFTER INSERT ON project_characters BEGIN
  INSERT INTO project_character_history VALUES (new.project_id,new.character_id,new.revision,new.profile,new.actor_sub,new.updated_at);
END;
CREATE TRIGGER project_character_updated AFTER UPDATE ON project_characters BEGIN
  INSERT INTO project_character_history VALUES (new.project_id,new.character_id,new.revision,new.profile,new.actor_sub,new.updated_at);
END;
