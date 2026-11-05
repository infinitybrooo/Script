CREATE TABLE document_details (
 project_id TEXT NOT NULL, document_id TEXT NOT NULL, hash TEXT NOT NULL,
 episode TEXT NOT NULL, category TEXT NOT NULL,
 PRIMARY KEY(project_id,document_id),
 FOREIGN KEY(project_id,document_id) REFERENCES api_documents(project_id,document_id)
);
