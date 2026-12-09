CREATE TABLE IF NOT EXISTS "__SecurityMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___SecurityMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;


DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__SecurityMigrationsHistory" WHERE "MigrationId" = '20260711221948_InitialSecurity') THEN
    CREATE TABLE rol (
        id uuid NOT NULL,
        nombre character varying(40) NOT NULL,
        descripcion character varying(200),
        CONSTRAINT pk_rol PRIMARY KEY (id)
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__SecurityMigrationsHistory" WHERE "MigrationId" = '20260711221948_InitialSecurity') THEN
    CREATE TABLE usuario (
        id uuid NOT NULL,
        nombre_usuario character varying(80) NOT NULL,
        nombre_usuario_normalizado character varying(80) NOT NULL,
        email character varying(254) NOT NULL,
        email_normalizado character varying(254) NOT NULL,
        password_hash character varying(500) NOT NULL,
        activo boolean NOT NULL DEFAULT TRUE,
        debe_cambiar_password boolean NOT NULL DEFAULT FALSE,
        fecha_creacion timestamp with time zone NOT NULL,
        ultimo_acceso timestamp with time zone,
        id_comision integer,
        identificacion_participante character varying(20),
        CONSTRAINT pk_usuario PRIMARY KEY (id)
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__SecurityMigrationsHistory" WHERE "MigrationId" = '20260711221948_InitialSecurity') THEN
    CREATE TABLE refresh_token (
        id uuid NOT NULL,
        usuario_id uuid NOT NULL,
        token_hash character varying(64) NOT NULL,
        fecha_creacion timestamp with time zone NOT NULL,
        fecha_expiracion timestamp with time zone NOT NULL,
        fecha_revocacion timestamp with time zone,
        CONSTRAINT pk_refresh_token PRIMARY KEY (id),
        CONSTRAINT "FK_refresh_token_usuario_usuario_id" FOREIGN KEY (usuario_id) REFERENCES usuario (id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__SecurityMigrationsHistory" WHERE "MigrationId" = '20260711221948_InitialSecurity') THEN
    CREATE TABLE usuario_rol (
        usuario_id uuid NOT NULL,
        rol_id uuid NOT NULL,
        CONSTRAINT pk_usuario_rol PRIMARY KEY (usuario_id, rol_id),
        CONSTRAINT "FK_usuario_rol_rol_rol_id" FOREIGN KEY (rol_id) REFERENCES rol (id) ON DELETE CASCADE,
        CONSTRAINT "FK_usuario_rol_usuario_usuario_id" FOREIGN KEY (usuario_id) REFERENCES usuario (id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__SecurityMigrationsHistory" WHERE "MigrationId" = '20260711221948_InitialSecurity') THEN
    INSERT INTO rol (id, descripcion, nombre)
    VALUES ('a1111111-1111-4111-8111-111111111111', 'Administración completa del sistema', 'ADMINISTRADOR');
    INSERT INTO rol (id, descripcion, nombre)
    VALUES ('a2222222-2222-4222-8222-222222222222', 'Gestión y consolidación de la convocatoria', 'COMITE_CENTRAL');
    INSERT INTO rol (id, descripcion, nombre)
    VALUES ('a3333333-3333-4333-8333-333333333333', 'Evaluación de aspirantes asignados', 'EVALUADOR');
    INSERT INTO rol (id, descripcion, nombre)
    VALUES ('a4444444-4444-4444-8444-444444444444', 'Registro y seguimiento de la inscripción', 'ASPIRANTE');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__SecurityMigrationsHistory" WHERE "MigrationId" = '20260711221948_InitialSecurity') THEN
    CREATE INDEX ix_refresh_token_usuario_expiracion ON refresh_token (usuario_id, fecha_expiracion);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__SecurityMigrationsHistory" WHERE "MigrationId" = '20260711221948_InitialSecurity') THEN
    CREATE UNIQUE INDEX ux_refresh_token_hash ON refresh_token (token_hash);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__SecurityMigrationsHistory" WHERE "MigrationId" = '20260711221948_InitialSecurity') THEN
    CREATE UNIQUE INDEX ux_rol_nombre ON rol (nombre);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__SecurityMigrationsHistory" WHERE "MigrationId" = '20260711221948_InitialSecurity') THEN
    CREATE INDEX ix_usuario_comision ON usuario (id_comision);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__SecurityMigrationsHistory" WHERE "MigrationId" = '20260711221948_InitialSecurity') THEN
    CREATE INDEX ix_usuario_participante ON usuario (identificacion_participante);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__SecurityMigrationsHistory" WHERE "MigrationId" = '20260711221948_InitialSecurity') THEN
    CREATE UNIQUE INDEX ux_usuario_email_normalizado ON usuario (email_normalizado);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__SecurityMigrationsHistory" WHERE "MigrationId" = '20260711221948_InitialSecurity') THEN
    CREATE UNIQUE INDEX ux_usuario_nombre_normalizado ON usuario (nombre_usuario_normalizado);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__SecurityMigrationsHistory" WHERE "MigrationId" = '20260711221948_InitialSecurity') THEN
    CREATE INDEX "IX_usuario_rol_rol_id" ON usuario_rol (rol_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__SecurityMigrationsHistory" WHERE "MigrationId" = '20260711221948_InitialSecurity') THEN
    INSERT INTO "__SecurityMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20260711221948_InitialSecurity', '8.0.20');
    END IF;
END $EF$;
COMMIT;

