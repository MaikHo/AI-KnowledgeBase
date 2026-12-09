\set ON_ERROR_STOP on
-- Nur in einem neuen, wegwerfbaren PostgreSQL-19-Testcluster.
CREATE ROLE pool_proj_a NOLOGIN;
CREATE ROLE pool_proj_b NOLOGIN;
CREATE ROLE pool_login LOGIN NOINHERIT;
GRANT pool_proj_a TO pool_login WITH SET TRUE, INHERIT FALSE;
GRANT pool_proj_b TO pool_login WITH SET TRUE, INHERIT FALSE;
CREATE TABLE pool_scope (project_role name NOT NULL, marker text NOT NULL);
INSERT INTO pool_scope VALUES ('pool_proj_a', 'mark-a'), ('pool_proj_b', 'mark-b');
ALTER TABLE pool_scope ENABLE ROW LEVEL SECURITY;
CREATE POLICY own_project ON pool_scope FOR SELECT TO pool_proj_a, pool_proj_b
  USING (project_role = current_user);
GRANT SELECT ON pool_scope TO pool_proj_a, pool_proj_b, pool_login;
