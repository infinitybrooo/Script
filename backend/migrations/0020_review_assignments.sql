CREATE TABLE review_assignments(
 project_id TEXT NOT NULL, document_id TEXT NOT NULL, note_id TEXT NOT NULL,
 assignee_sub TEXT, status TEXT NOT NULL, version INTEGER NOT NULL,
 PRIMARY KEY(project_id,document_id,note_id)
);
CREATE INDEX review_inbox ON review_assignments(project_id,assignee_sub,status,document_id);
