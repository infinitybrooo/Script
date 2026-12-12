-- Execute only on the newly provisioned Infinity Script QA database.
-- Replace this example with the exact origin written into QA_ORIGIN.
INSERT INTO maintenance_boundary (id, origin, enabled)
VALUES (1, 'https://infinity-script-maintenance-qa.YOUR-SUBDOMAIN.workers.dev', 1);
