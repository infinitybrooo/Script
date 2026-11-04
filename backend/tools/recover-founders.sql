-- Protected operator recovery. Never exposed as an HTTP endpoint.
-- Restore only founder identities already verified through Google.
-- No account is created and an unverified candidate receives no privilege.
UPDATE users SET role='administrator',active=1
WHERE sub IN (SELECT verified_sub FROM founder_candidates WHERE verified_sub IS NOT NULL);
DELETE FROM sessions WHERE user_sub IN
  (SELECT verified_sub FROM founder_candidates WHERE verified_sub IS NOT NULL);
INSERT INTO admin_events(id,actor_sub,action,target_sub,at)
VALUES(lower(hex(randomblob(16))),'cloudflare-operator','founders.recovered',NULL,unixepoch());
