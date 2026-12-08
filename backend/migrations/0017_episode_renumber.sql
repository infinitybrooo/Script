
-- Preview data never overrides the catalog. Switch all registered revisions in one batch.
CREATE TABLE episode_number_previews (
 project_id TEXT NOT NULL, id TEXT NOT NULL, actor TEXT NOT NULL, season INTEGER NOT NULL,
 expires INTEGER NOT NULL, catalog TEXT NOT NULL, plan TEXT NOT NULL, reviewed INTEGER NOT NULL DEFAULT 0,
 receipt TEXT, restore_of TEXT, PRIMARY KEY(project_id,id)
);
CREATE TABLE episode_number_operations (
 project_id TEXT NOT NULL, id TEXT NOT NULL, preview TEXT NOT NULL, actor TEXT NOT NULL, actor_name TEXT NOT NULL,
 created INTEGER NOT NULL, state TEXT NOT NULL CHECK(state IN ('staging','committing','committed','complete','canceling','canceled')),
 retry_at INTEGER, error TEXT, PRIMARY KEY(project_id,id), UNIQUE(project_id,preview)
);
CREATE UNIQUE INDEX episode_number_active ON episode_number_operations(project_id)
 WHERE state IN ('staging','committing','committed','canceling');
CREATE TABLE episode_number_items (
 project_id TEXT NOT NULL, operation TEXT NOT NULL, document TEXT NOT NULL, position INTEGER NOT NULL,
 basis TEXT NOT NULL, staged TEXT, finished INTEGER NOT NULL DEFAULT 0,
 PRIMARY KEY(project_id,operation,document)
);
CREATE VIEW episode_number_catalog AS
 SELECT d.project_id,d.document_id,d.season,d.title,d.hash,d.cgs_id,d.word_id,m.episode,m.category,0 AS pending
 FROM api_documents d LEFT JOIN document_details m ON m.project_id=d.project_id AND m.document_id=d.document_id AND m.hash=d.hash
 UNION ALL
 SELECT c.project_id,c.document_id,c.season,json_extract(c.draft,'$.Title'),c.draft_hash,NULL,NULL,
  json_extract(c.draft,'$.Identity.Episode'),c.category,1
 FROM mcp_script_creations c WHERE NOT EXISTS(SELECT 1 FROM api_documents d WHERE d.project_id=c.project_id AND d.document_id=c.document_id);
CREATE VIEW episode_number_commit_items AS
 SELECT i.*,o.actor,o.created FROM episode_number_items i JOIN episode_number_operations o
 ON o.project_id=i.project_id AND o.id=i.operation WHERE o.state='committing' AND i.staged IS NOT NULL;
CREATE TRIGGER episode_number_commit_basis BEFORE UPDATE OF state ON episode_number_operations
 WHEN NEW.state='committing' AND (
  NOT EXISTS(SELECT 1 FROM episode_number_items i WHERE i.project_id=NEW.project_id AND i.operation=NEW.id)
  OR EXISTS(SELECT 1 FROM episode_number_items i LEFT JOIN episode_number_catalog c ON c.project_id=i.project_id AND c.document_id=i.document
   WHERE i.project_id=NEW.project_id AND i.operation=NEW.id
   AND (i.staged IS NULL OR c.hash IS NOT json_extract(i.basis,'$.hash') OR c.episode IS NOT json_extract(i.basis,'$.from')
    OR c.category IS NOT json_extract(i.basis,'$.category') OR c.season IS NOT json_extract(i.basis,'$.season')))
 )
 BEGIN SELECT RAISE(ABORT,'episode_number_basis_changed'); END;
CREATE TRIGGER episode_number_creation_fence BEFORE INSERT ON mcp_script_creations
 WHEN EXISTS(SELECT 1 FROM episode_number_operations o WHERE o.project_id=NEW.project_id AND o.state IN ('staging','committing','committed','canceling'))
 BEGIN SELECT RAISE(ABORT,'episode_number_busy'); END;
CREATE TRIGGER episode_number_catalog_insert_fence BEFORE INSERT ON api_documents
 WHEN EXISTS(SELECT 1 FROM episode_number_operations o WHERE o.project_id=NEW.project_id AND o.state IN ('staging','committing','committed','canceling'))
 BEGIN SELECT RAISE(ABORT,'episode_number_busy'); END;
CREATE TRIGGER episode_number_catalog_update_fence BEFORE UPDATE ON api_documents
 WHEN EXISTS(SELECT 1 FROM episode_number_operations o WHERE o.project_id=NEW.project_id AND o.state IN ('staging','committing','committed','canceling'))
 AND NOT EXISTS(SELECT 1 FROM episode_number_commit_items i WHERE i.project_id=NEW.project_id AND i.document=NEW.document_id
  AND json_extract(i.staged,'$.hash')=NEW.hash AND json_extract(i.staged,'$.cgs')=NEW.cgs_id AND json_extract(i.staged,'$.word')=NEW.word_id)
 BEGIN SELECT RAISE(ABORT,'episode_number_busy'); END;
CREATE TRIGGER episode_number_details_insert_fence BEFORE INSERT ON document_details
 WHEN EXISTS(SELECT 1 FROM episode_number_operations o WHERE o.project_id=NEW.project_id AND o.state IN ('staging','committing','committed','canceling'))
 BEGIN SELECT RAISE(ABORT,'episode_number_busy'); END;
CREATE TRIGGER episode_number_details_update_fence BEFORE UPDATE ON document_details
 WHEN NOT EXISTS(SELECT 1 FROM episode_number_commit_items i WHERE i.project_id=NEW.project_id AND i.document=NEW.document_id
  AND json_extract(i.staged,'$.hash')=NEW.hash AND json_extract(i.basis,'$.to')=NEW.episode AND json_extract(i.basis,'$.category')=NEW.category)
 AND (EXISTS(SELECT 1 FROM episode_number_operations o WHERE o.project_id=NEW.project_id AND o.state IN ('staging','committing','committed','canceling'))
  OR EXISTS(SELECT 1 FROM episode_number_items i JOIN episode_number_operations o ON o.project_id=i.project_id AND o.id=i.operation
   WHERE i.project_id=NEW.project_id AND i.document=NEW.document_id AND o.state='complete'
   AND (NEW.episode IS NOT OLD.episode OR NEW.category IS NOT OLD.category)))
 BEGIN SELECT RAISE(ABORT,'episode_number_identity_locked'); END;
DROP TRIGGER workflow_publish_update;
CREATE TRIGGER workflow_publish_update BEFORE UPDATE ON api_documents
WHEN EXISTS(SELECT 1 FROM workflow_documents w WHERE w.project_id=NEW.project_id AND w.document_id=NEW.document_id)
AND NOT EXISTS(SELECT 1 FROM workflow_publish_permits p JOIN workflow_documents w ON w.project_id=p.project_id AND w.document_id=p.document_id JOIN users u ON u.sub=p.actor_sub JOIN sessions s ON s.user_sub=u.sub AND s.token_hash=p.session_hash LEFT JOIN project_permissions pp ON pp.project_id=p.project_id AND pp.user_sub=u.sub WHERE p.project_id=NEW.project_id AND p.document_id=NEW.document_id AND p.workflow_version=w.workflow_version AND p.sha256=NEW.hash AND p.expires_at>unixepoch() AND u.active=1 AND s.expires_at>unixepoch() AND ((w.stage='final' AND u.role='administrator' AND EXISTS(SELECT 1 FROM production_deliveries d WHERE d.project_id=p.project_id AND d.document_id=p.document_id AND d.permit_token=p.token AND d.workflow_version=p.workflow_version AND d.content_revision=p.content_revision AND d.profile=p.profile AND d.cgs_hash=NEW.hash AND d.cgs_id=NEW.cgs_id AND d.word_id=NEW.word_id)) OR (w.stage!='final' AND (u.role='administrator' OR (u.role='editor' AND pp.role IN ('editor','administrator') AND (w.stage IN ('draft','review') OR (w.stage='preliminary' AND EXISTS(SELECT 1 FROM json_each(w.editors_json) WHERE value=u.sub))))))))
AND NOT EXISTS(SELECT 1 FROM episode_number_commit_items i WHERE i.project_id=NEW.project_id AND i.document=NEW.document_id AND json_extract(i.staged,'$.hash')=NEW.hash AND json_extract(i.staged,'$.cgs')=NEW.cgs_id AND json_extract(i.staged,'$.word')=NEW.word_id)
BEGIN SELECT RAISE(ABORT,'workflow_publish_fence'); END;
DROP TRIGGER production_delivery_fence;
CREATE TRIGGER production_delivery_fence BEFORE INSERT ON production_deliveries
WHEN NOT EXISTS(SELECT 1 FROM workflow_publish_permits p JOIN workflow_documents w ON w.project_id=p.project_id AND w.document_id=p.document_id JOIN users u ON u.sub=p.actor_sub JOIN sessions s ON s.user_sub=u.sub AND s.token_hash=p.session_hash WHERE p.project_id=NEW.project_id AND p.document_id=NEW.document_id AND p.token=NEW.permit_token AND p.workflow_version=NEW.workflow_version AND p.content_revision=NEW.content_revision AND p.sha256=NEW.cgs_hash AND p.profile=NEW.profile AND p.expires_at>unixepoch() AND w.workflow_version=p.workflow_version AND w.content_revision=p.content_revision AND w.stage='final' AND u.active=1 AND u.role='administrator' AND s.expires_at>unixepoch() AND NEW.actor_sub=u.sub)
AND NOT EXISTS(SELECT 1 FROM episode_number_commit_items i JOIN workflow_documents w ON w.project_id=i.project_id AND w.document_id=i.document WHERE i.project_id=NEW.project_id AND i.document=NEW.document_id AND i.operation=NEW.permit_token AND i.actor=NEW.actor_sub AND w.stage='final' AND w.workflow_version=NEW.workflow_version AND json_extract(i.basis,'$.revision')+1=NEW.content_revision AND json_extract(i.staged,'$.hash')=NEW.cgs_hash AND json_extract(i.staged,'$.delivery.key')=NEW.delivery_key)
BEGIN SELECT RAISE(ABORT,'workflow_publish_fence'); END;
CREATE TABLE episode_number_reviewed (project_id TEXT NOT NULL, preview TEXT NOT NULL, position INTEGER NOT NULL, basis TEXT NOT NULL, PRIMARY KEY(project_id,preview,position));
