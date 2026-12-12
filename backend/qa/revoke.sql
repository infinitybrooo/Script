-- Apply only to the QA database. Keep the boundary disabled while investigating.
UPDATE maintenance_boundary SET enabled = 0 WHERE id = 1;
UPDATE mcp_grants SET revoked = 1 WHERE client_id = 'infinity-maintenance';
DELETE FROM sessions WHERE user_sub IN ('qa:maintenance', 'qa:maintenance-reader');
