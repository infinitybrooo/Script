CREATE TABLE mcp_script_creations (
 project_id TEXT NOT NULL REFERENCES projects(id),request_id TEXT NOT NULL,document_id TEXT NOT NULL UNIQUE,
 actor_sub TEXT NOT NULL REFERENCES users(sub),actor_name TEXT NOT NULL,request_hash TEXT NOT NULL,
 draft TEXT NOT NULL,draft_hash TEXT NOT NULL,season INTEGER NOT NULL,category TEXT NOT NULL,episode_key TEXT NOT NULL,
 created_at INTEGER NOT NULL,PRIMARY KEY(project_id,request_id),UNIQUE(project_id,season,category,episode_key)
);
CREATE TRIGGER script_creation_existing BEFORE INSERT ON mcp_script_creations
WHEN EXISTS(SELECT 1 FROM api_documents d LEFT JOIN document_details m ON m.project_id=d.project_id AND m.document_id=d.document_id AND m.hash=d.hash
 WHERE d.document_id=NEW.document_id OR (d.project_id=NEW.project_id AND d.season=NEW.season AND coalesce(m.category,'Episode')=NEW.category AND
 (CASE WHEN trim(m.episode)<>'' AND trim(m.episode) NOT GLOB '*[^0-9]*' THEN coalesce(nullif(ltrim(trim(m.episode),'0'),''),'0') ELSE lower(trim(coalesce(m.episode,''))) END)=NEW.episode_key))
BEGIN SELECT RAISE(ABORT,'script_identity_exists'); END;
CREATE TRIGGER script_creation_native_guard BEFORE INSERT ON document_details
WHEN EXISTS(SELECT 1 FROM mcp_script_creations c JOIN api_documents d ON d.project_id=NEW.project_id AND d.document_id=NEW.document_id
 WHERE c.project_id=NEW.project_id AND c.document_id<>NEW.document_id AND c.season=d.season AND c.category=NEW.category AND c.episode_key=
 (CASE WHEN trim(NEW.episode)<>'' AND trim(NEW.episode) NOT GLOB '*[^0-9]*' THEN coalesce(nullif(ltrim(trim(NEW.episode),'0'),''),'0') ELSE lower(trim(NEW.episode)) END))
BEGIN SELECT RAISE(ABORT,'script_identity_exists'); END;
CREATE TRIGGER script_creation_native_update_guard BEFORE UPDATE ON document_details
WHEN EXISTS(SELECT 1 FROM mcp_script_creations c JOIN api_documents d ON d.project_id=NEW.project_id AND d.document_id=NEW.document_id
 WHERE c.project_id=NEW.project_id AND c.document_id<>NEW.document_id AND c.season=d.season AND c.category=NEW.category AND c.episode_key=
 (CASE WHEN trim(NEW.episode)<>'' AND trim(NEW.episode) NOT GLOB '*[^0-9]*' THEN coalesce(nullif(ltrim(trim(NEW.episode),'0'),''),'0') ELSE lower(trim(NEW.episode)) END))
BEGIN SELECT RAISE(ABORT,'script_identity_exists'); END;
CREATE TRIGGER script_creation_refresh_insert AFTER INSERT ON document_details
WHEN EXISTS(SELECT 1 FROM api_documents d WHERE d.project_id=NEW.project_id AND d.document_id=NEW.document_id AND d.hash=NEW.hash)
BEGIN UPDATE mcp_script_creations SET season=(SELECT season FROM api_documents WHERE project_id=NEW.project_id AND document_id=NEW.document_id),category=NEW.category,episode_key=(CASE WHEN trim(NEW.episode)<>'' AND trim(NEW.episode) NOT GLOB '*[^0-9]*' THEN coalesce(nullif(ltrim(trim(NEW.episode),'0'),''),'0') ELSE lower(trim(NEW.episode)) END) WHERE project_id=NEW.project_id AND document_id=NEW.document_id; END;
CREATE TRIGGER script_creation_refresh_update AFTER UPDATE ON document_details
WHEN EXISTS(SELECT 1 FROM api_documents d WHERE d.project_id=NEW.project_id AND d.document_id=NEW.document_id AND d.hash=NEW.hash)
BEGIN UPDATE mcp_script_creations SET season=(SELECT season FROM api_documents WHERE project_id=NEW.project_id AND document_id=NEW.document_id),category=NEW.category,episode_key=(CASE WHEN trim(NEW.episode)<>'' AND trim(NEW.episode) NOT GLOB '*[^0-9]*' THEN coalesce(nullif(ltrim(trim(NEW.episode),'0'),''),'0') ELSE lower(trim(NEW.episode)) END) WHERE project_id=NEW.project_id AND document_id=NEW.document_id; END;
