\set ON_ERROR_STOP on
-- Nur in einer frischen, isolierten PostgreSQL-19-Testdatenbank.
CREATE ROLE proj_a;
CREATE ROLE proj_b;
CREATE TABLE scoped_intake (
  task_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  project_id name NOT NULL,
  operation_key text NOT NULL,
  payload_digest text NOT NULL,
  UNIQUE (project_id, operation_key)
);
GRANT INSERT, SELECT ON scoped_intake TO proj_a, proj_b;
ALTER TABLE scoped_intake ENABLE ROW LEVEL SECURITY;
CREATE POLICY own_project ON scoped_intake TO proj_a, proj_b
  USING (project_id = current_user)
  WITH CHECK (project_id = current_user);

SET ROLE proj_a;
DO $$
DECLARE first_id bigint; replay_id bigint; digest text;
BEGIN
  INSERT INTO scoped_intake(project_id, operation_key, payload_digest)
  VALUES ('proj_a', 'same-key', 'a-synthetic')
  ON CONFLICT (project_id, operation_key) DO SELECT
  RETURNING task_id INTO STRICT first_id;
  INSERT INTO scoped_intake(project_id, operation_key, payload_digest)
  VALUES ('proj_a', 'same-key', 'a-synthetic')
  ON CONFLICT (project_id, operation_key) DO SELECT
  RETURNING task_id, payload_digest INTO STRICT replay_id, digest;
  IF first_id <> replay_id OR digest <> 'a-synthetic' THEN
    RAISE EXCEPTION 'A-REPLAY';
  END IF;
END $$;
\echo A: Wiederholung gibt dieselbe ID zurueck

SET ROLE proj_b;
DO $$
DECLARE first_id bigint; replay_id bigint; digest text;
BEGIN
  IF EXISTS(SELECT 1 FROM scoped_intake WHERE project_id='proj_a') THEN
    RAISE EXCEPTION 'B-READ';
  END IF;
  BEGIN
    INSERT INTO scoped_intake(project_id, operation_key, payload_digest)
    VALUES ('proj_a', 'same-key', 'b-synthetic')
    ON CONFLICT (project_id, operation_key) DO SELECT
    RETURNING task_id INTO STRICT first_id;
    RAISE EXCEPTION 'B-WRITE';
  EXCEPTION WHEN insufficient_privilege THEN
    NULL;
  END;
  INSERT INTO scoped_intake(project_id, operation_key, payload_digest)
  VALUES ('proj_b', 'same-key', 'b-synthetic')
  ON CONFLICT (project_id, operation_key) DO SELECT
  RETURNING task_id INTO STRICT first_id;
  INSERT INTO scoped_intake(project_id, operation_key, payload_digest)
  VALUES ('proj_b', 'same-key', 'b-synthetic')
  ON CONFLICT (project_id, operation_key) DO SELECT
  RETURNING task_id, payload_digest INTO STRICT replay_id, digest;
  IF first_id <> replay_id OR digest <> 'b-synthetic' OR
     (SELECT count(*) FROM scoped_intake WHERE operation_key='same-key') <> 1 THEN
    RAISE EXCEPTION 'B-REPLAY';
  END IF;
END $$;
\echo B: Fremde Zeile unsichtbar, fremder Insert abgewiesen, eigene Wiederholung gleich

RESET ROLE;
DO $$
BEGIN
 IF (SELECT count(DISTINCT task_id) FROM scoped_intake WHERE operation_key='same-key') <> 2
 OR NOT EXISTS(SELECT 1 FROM scoped_intake WHERE project_id='proj_a' AND payload_digest='a-synthetic')
 OR NOT EXISTS(SELECT 1 FROM scoped_intake WHERE project_id='proj_b' AND payload_digest='b-synthetic') THEN
   RAISE EXCEPTION 'READBACK';
 END IF;
END $$;
\echo Separater Kontrollblick: zwei Auftraege, zwei IDs, unveraenderte Nutzdaten
