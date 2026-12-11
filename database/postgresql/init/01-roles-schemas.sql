\set ON_ERROR_STOP on
\getenv migrator_password HV_MIGRATOR_PASSWORD
\getenv runtime_password HV_RUNTIME_PASSWORD
\getenv db_name POSTGRES_DB
SELECT format('CREATE ROLE hv_migrator LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS PASSWORD %L', :'migrator_password') \gexec
SELECT format('CREATE ROLE hv_runtime LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS PASSWORD %L', :'runtime_password') \gexec
SELECT format('REVOKE CONNECT ON DATABASE %I FROM PUBLIC', :'db_name') \gexec
SELECT format('GRANT CONNECT ON DATABASE %I TO hv_migrator, hv_runtime', :'db_name') \gexec
-- EF comprueba/crea esquemas durante migración; solo el rol migrador puede hacerlo.
SELECT format('GRANT CREATE ON DATABASE %I TO hv_migrator', :'db_name') \gexec
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
CREATE EXTENSION IF NOT EXISTS btree_gist;
CREATE SCHEMA identity AUTHORIZATION hv_migrator;
CREATE SCHEMA rooms AUTHORIZATION hv_migrator;
CREATE SCHEMA reservations AUTHORIZATION hv_migrator;
CREATE SCHEMA billing AUTHORIZATION hv_migrator;
CREATE SCHEMA notifications AUTHORIZATION hv_migrator;
CREATE SCHEMA reporting AUTHORIZATION hv_migrator;
CREATE SCHEMA website AUTHORIZATION hv_migrator;
GRANT USAGE ON SCHEMA identity, rooms, reservations, billing, notifications, reporting, website TO hv_runtime;
-- Los permisos DML se conceden explícitamente por tabla en migraciones revisadas.
