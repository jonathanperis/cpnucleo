DO $EFHistory$
BEGIN
    IF pg_catalog.to_regclass('"__EFMigrationsHistory"') IS NULL THEN
        BEGIN
            CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);
        EXCEPTION WHEN duplicate_schema OR duplicate_table OR duplicate_object OR unique_violation THEN
            NULL;
        END;
        PERFORM 1 FROM pg_catalog.pg_class LIMIT 1;
    END IF;
END $EFHistory$;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE TABLE "AssignmentTypes" (
        "Id" uuid NOT NULL,
        "Name" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "DeletedAt" timestamp with time zone,
        "Active" boolean NOT NULL,
        CONSTRAINT "PK_AssignmentTypes" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE TABLE "Impediments" (
        "Id" uuid NOT NULL,
        "Name" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "DeletedAt" timestamp with time zone,
        "Active" boolean NOT NULL,
        CONSTRAINT "PK_Impediments" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE TABLE "Organizations" (
        "Id" uuid NOT NULL,
        "Name" text,
        "Description" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "DeletedAt" timestamp with time zone,
        "Active" boolean NOT NULL,
        CONSTRAINT "PK_Organizations" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE TABLE "Users" (
        "Id" uuid NOT NULL,
        "Name" text,
        "Login" text,
        "Password" text,
        "Salt" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "DeletedAt" timestamp with time zone,
        "Active" boolean NOT NULL,
        CONSTRAINT "PK_Users" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE TABLE "Workflows" (
        "Id" uuid NOT NULL,
        "Name" text,
        "Order" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "DeletedAt" timestamp with time zone,
        "Active" boolean NOT NULL,
        CONSTRAINT "PK_Workflows" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE TABLE "Projects" (
        "Id" uuid NOT NULL,
        "Name" text,
        "OrganizationId" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "DeletedAt" timestamp with time zone,
        "Active" boolean NOT NULL,
        CONSTRAINT "PK_Projects" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Projects_Organizations_OrganizationId" FOREIGN KEY ("OrganizationId") REFERENCES "Organizations" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE TABLE "Assignments" (
        "Id" uuid NOT NULL,
        "Name" text,
        "Description" text,
        "StartDate" timestamp with time zone NOT NULL,
        "EndDate" timestamp with time zone NOT NULL,
        "AmountHours" integer NOT NULL,
        "ProjectId" uuid NOT NULL,
        "WorkflowId" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "AssignmentTypeId" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "DeletedAt" timestamp with time zone,
        "Active" boolean NOT NULL,
        CONSTRAINT "PK_Assignments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Assignments_AssignmentTypes_AssignmentTypeId" FOREIGN KEY ("AssignmentTypeId") REFERENCES "AssignmentTypes" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_Assignments_Projects_ProjectId" FOREIGN KEY ("ProjectId") REFERENCES "Projects" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_Assignments_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_Assignments_Workflows_WorkflowId" FOREIGN KEY ("WorkflowId") REFERENCES "Workflows" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE TABLE "UserProjects" (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "ProjectId" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "DeletedAt" timestamp with time zone,
        "Active" boolean NOT NULL,
        CONSTRAINT "PK_UserProjects" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_UserProjects_Projects_ProjectId" FOREIGN KEY ("ProjectId") REFERENCES "Projects" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_UserProjects_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE TABLE "Appointments" (
        "Id" uuid NOT NULL,
        "Description" text,
        "KeepDate" timestamp with time zone NOT NULL,
        "AmountHours" integer NOT NULL,
        "AssignmentId" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "DeletedAt" timestamp with time zone,
        "Active" boolean NOT NULL,
        CONSTRAINT "PK_Appointments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Appointments_Assignments_AssignmentId" FOREIGN KEY ("AssignmentId") REFERENCES "Assignments" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_Appointments_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE TABLE "AssignmentImpediments" (
        "Id" uuid NOT NULL,
        "Description" text,
        "AssignmentId" uuid NOT NULL,
        "ImpedimentId" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "DeletedAt" timestamp with time zone,
        "Active" boolean NOT NULL,
        CONSTRAINT "PK_AssignmentImpediments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_AssignmentImpediments_Assignments_AssignmentId" FOREIGN KEY ("AssignmentId") REFERENCES "Assignments" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_AssignmentImpediments_Impediments_ImpedimentId" FOREIGN KEY ("ImpedimentId") REFERENCES "Impediments" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE TABLE "UserAssignments" (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "AssignmentId" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "DeletedAt" timestamp with time zone,
        "Active" boolean NOT NULL,
        CONSTRAINT "PK_UserAssignments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_UserAssignments_Assignments_AssignmentId" FOREIGN KEY ("AssignmentId") REFERENCES "Assignments" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_UserAssignments_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_Appointments_AssignmentId" ON "Appointments" ("AssignmentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_Appointments_CreatedAt" ON "Appointments" ("CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_Appointments_UserId" ON "Appointments" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_AssignmentImpediments_AssignmentId" ON "AssignmentImpediments" ("AssignmentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_AssignmentImpediments_CreatedAt" ON "AssignmentImpediments" ("CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_AssignmentImpediments_ImpedimentId" ON "AssignmentImpediments" ("ImpedimentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_Assignments_AssignmentTypeId" ON "Assignments" ("AssignmentTypeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_Assignments_CreatedAt" ON "Assignments" ("CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_Assignments_ProjectId" ON "Assignments" ("ProjectId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_Assignments_UserId" ON "Assignments" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_Assignments_WorkflowId" ON "Assignments" ("WorkflowId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_AssignmentTypes_CreatedAt" ON "AssignmentTypes" ("CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_Impediments_CreatedAt" ON "Impediments" ("CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_Organizations_CreatedAt" ON "Organizations" ("CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_Projects_CreatedAt" ON "Projects" ("CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_Projects_OrganizationId" ON "Projects" ("OrganizationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_UserAssignments_AssignmentId" ON "UserAssignments" ("AssignmentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_UserAssignments_CreatedAt" ON "UserAssignments" ("CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_UserAssignments_UserId" ON "UserAssignments" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_UserProjects_CreatedAt" ON "UserProjects" ("CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_UserProjects_ProjectId" ON "UserProjects" ("ProjectId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_UserProjects_UserId" ON "UserProjects" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_Users_CreatedAt" ON "Users" ("CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    CREATE INDEX "IX_Workflows_CreatedAt" ON "Workflows" ("CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20250219224724_InitiaDblMigration') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20250219224724_InitiaDblMigration', '11.0.1');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260916000100_LoginIntegrity') THEN
    CREATE INDEX "IX_Users_ActiveNormalizedLogin" ON "Users" (lower(btrim("Login"))) WHERE "Active";
    CREATE FUNCTION cpnucleo_check_login() RETURNS trigger LANGUAGE plpgsql AS $body$
    BEGIN
        IF NOT NEW."Active" THEN RETURN NEW; END IF;
        IF TG_OP = 'UPDATE' AND NEW."Login" IS NOT DISTINCT FROM OLD."Login"
            AND NEW."Active" IS NOT DISTINCT FROM OLD."Active" THEN RETURN NEW; END IF;
        IF NEW."Login" IS NULL OR btrim(NEW."Login") = '' THEN
            RAISE EXCEPTION 'Login is required' USING ERRCODE = '23514';
        END IF;
        PERFORM pg_advisory_xact_lock(72419, 0);
        IF EXISTS (SELECT 1 FROM "Users" WHERE "Active" AND "Id" <> NEW."Id"
            AND lower(btrim("Login")) = lower(btrim(NEW."Login"))) THEN
            RAISE EXCEPTION 'Login is already in use' USING ERRCODE = '23505', CONSTRAINT = 'Users_ActiveLogin';
        END IF;
        RETURN NEW;
    END;
    $body$;
    CREATE TRIGGER "Users_LoginIntegrity" BEFORE INSERT OR UPDATE OF "Login", "Active" ON "Users"
        FOR EACH ROW EXECUTE FUNCTION cpnucleo_check_login();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260916000100_LoginIntegrity') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20260916000100_LoginIntegrity', '11.0.1');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000100_RelationshipIntegrity') THEN
    CREATE FUNCTION cpnucleo_parents_projects() RETURNS trigger LANGUAGE plpgsql AS $body$
    BEGIN
        IF NOT NEW."Active" THEN RETURN NEW; END IF;
        IF TG_OP = 'INSERT' OR NOT OLD."Active" OR NEW."OrganizationId" IS DISTINCT FROM OLD."OrganizationId" THEN
            PERFORM 1 FROM "Organizations" WHERE "Id" = NEW."OrganizationId" AND "Active" FOR SHARE;
            IF NOT FOUND THEN
                RAISE EXCEPTION 'Projects.OrganizationId references a missing or removed Organizations row.'
                    USING ERRCODE = '23503', TABLE = 'Projects', COLUMN = 'OrganizationId';
            END IF;
        END IF;
        RETURN NEW;
    END;
    $body$;
    CREATE TRIGGER "Projects_ActiveParents" BEFORE INSERT OR UPDATE ON "Projects"
        FOR EACH ROW EXECUTE FUNCTION cpnucleo_parents_projects();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000100_RelationshipIntegrity') THEN
    CREATE FUNCTION cpnucleo_parents_assignments() RETURNS trigger LANGUAGE plpgsql AS $body$
    BEGIN
        IF NOT NEW."Active" THEN RETURN NEW; END IF;
        IF TG_OP = 'INSERT' OR NOT OLD."Active" OR NEW."ProjectId" IS DISTINCT FROM OLD."ProjectId" THEN
            PERFORM 1 FROM "Projects" WHERE "Id" = NEW."ProjectId" AND "Active" FOR SHARE;
            IF NOT FOUND THEN
                RAISE EXCEPTION 'Assignments.ProjectId references a missing or removed Projects row.'
                    USING ERRCODE = '23503', TABLE = 'Assignments', COLUMN = 'ProjectId';
            END IF;
        END IF;
        IF TG_OP = 'INSERT' OR NOT OLD."Active" OR NEW."WorkflowId" IS DISTINCT FROM OLD."WorkflowId" THEN
            PERFORM 1 FROM "Workflows" WHERE "Id" = NEW."WorkflowId" AND "Active" FOR SHARE;
            IF NOT FOUND THEN
                RAISE EXCEPTION 'Assignments.WorkflowId references a missing or removed Workflows row.'
                    USING ERRCODE = '23503', TABLE = 'Assignments', COLUMN = 'WorkflowId';
            END IF;
        END IF;
        IF TG_OP = 'INSERT' OR NOT OLD."Active" OR NEW."UserId" IS DISTINCT FROM OLD."UserId" THEN
            PERFORM 1 FROM "Users" WHERE "Id" = NEW."UserId" AND "Active" FOR SHARE;
            IF NOT FOUND THEN
                RAISE EXCEPTION 'Assignments.UserId references a missing or removed Users row.'
                    USING ERRCODE = '23503', TABLE = 'Assignments', COLUMN = 'UserId';
            END IF;
        END IF;
        IF TG_OP = 'INSERT' OR NOT OLD."Active" OR NEW."AssignmentTypeId" IS DISTINCT FROM OLD."AssignmentTypeId" THEN
            PERFORM 1 FROM "AssignmentTypes" WHERE "Id" = NEW."AssignmentTypeId" AND "Active" FOR SHARE;
            IF NOT FOUND THEN
                RAISE EXCEPTION 'Assignments.AssignmentTypeId references a missing or removed AssignmentTypes row.'
                    USING ERRCODE = '23503', TABLE = 'Assignments', COLUMN = 'AssignmentTypeId';
            END IF;
        END IF;
        RETURN NEW;
    END;
    $body$;
    CREATE TRIGGER "Assignments_ActiveParents" BEFORE INSERT OR UPDATE ON "Assignments"
        FOR EACH ROW EXECUTE FUNCTION cpnucleo_parents_assignments();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000100_RelationshipIntegrity') THEN
    CREATE FUNCTION cpnucleo_parents_appointments() RETURNS trigger LANGUAGE plpgsql AS $body$
    BEGIN
        IF NOT NEW."Active" THEN RETURN NEW; END IF;
        IF TG_OP = 'INSERT' OR NOT OLD."Active" OR NEW."AssignmentId" IS DISTINCT FROM OLD."AssignmentId" THEN
            PERFORM 1 FROM "Assignments" WHERE "Id" = NEW."AssignmentId" AND "Active" FOR SHARE;
            IF NOT FOUND THEN
                RAISE EXCEPTION 'Appointments.AssignmentId references a missing or removed Assignments row.'
                    USING ERRCODE = '23503', TABLE = 'Appointments', COLUMN = 'AssignmentId';
            END IF;
        END IF;
        IF TG_OP = 'INSERT' OR NOT OLD."Active" OR NEW."UserId" IS DISTINCT FROM OLD."UserId" THEN
            PERFORM 1 FROM "Users" WHERE "Id" = NEW."UserId" AND "Active" FOR SHARE;
            IF NOT FOUND THEN
                RAISE EXCEPTION 'Appointments.UserId references a missing or removed Users row.'
                    USING ERRCODE = '23503', TABLE = 'Appointments', COLUMN = 'UserId';
            END IF;
        END IF;
        RETURN NEW;
    END;
    $body$;
    CREATE TRIGGER "Appointments_ActiveParents" BEFORE INSERT OR UPDATE ON "Appointments"
        FOR EACH ROW EXECUTE FUNCTION cpnucleo_parents_appointments();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000100_RelationshipIntegrity') THEN
    CREATE FUNCTION cpnucleo_parents_assignmentimpediments() RETURNS trigger LANGUAGE plpgsql AS $body$
    BEGIN
        IF NOT NEW."Active" THEN RETURN NEW; END IF;
        IF TG_OP = 'INSERT' OR NOT OLD."Active" OR NEW."AssignmentId" IS DISTINCT FROM OLD."AssignmentId" THEN
            PERFORM 1 FROM "Assignments" WHERE "Id" = NEW."AssignmentId" AND "Active" FOR SHARE;
            IF NOT FOUND THEN
                RAISE EXCEPTION 'AssignmentImpediments.AssignmentId references a missing or removed Assignments row.'
                    USING ERRCODE = '23503', TABLE = 'AssignmentImpediments', COLUMN = 'AssignmentId';
            END IF;
        END IF;
        IF TG_OP = 'INSERT' OR NOT OLD."Active" OR NEW."ImpedimentId" IS DISTINCT FROM OLD."ImpedimentId" THEN
            PERFORM 1 FROM "Impediments" WHERE "Id" = NEW."ImpedimentId" AND "Active" FOR SHARE;
            IF NOT FOUND THEN
                RAISE EXCEPTION 'AssignmentImpediments.ImpedimentId references a missing or removed Impediments row.'
                    USING ERRCODE = '23503', TABLE = 'AssignmentImpediments', COLUMN = 'ImpedimentId';
            END IF;
        END IF;
        RETURN NEW;
    END;
    $body$;
    CREATE TRIGGER "AssignmentImpediments_ActiveParents" BEFORE INSERT OR UPDATE ON "AssignmentImpediments"
        FOR EACH ROW EXECUTE FUNCTION cpnucleo_parents_assignmentimpediments();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000100_RelationshipIntegrity') THEN
    CREATE FUNCTION cpnucleo_parents_userassignments() RETURNS trigger LANGUAGE plpgsql AS $body$
    BEGIN
        IF NOT NEW."Active" THEN RETURN NEW; END IF;
        IF TG_OP = 'INSERT' OR NOT OLD."Active" OR NEW."UserId" IS DISTINCT FROM OLD."UserId" THEN
            PERFORM 1 FROM "Users" WHERE "Id" = NEW."UserId" AND "Active" FOR SHARE;
            IF NOT FOUND THEN
                RAISE EXCEPTION 'UserAssignments.UserId references a missing or removed Users row.'
                    USING ERRCODE = '23503', TABLE = 'UserAssignments', COLUMN = 'UserId';
            END IF;
        END IF;
        IF TG_OP = 'INSERT' OR NOT OLD."Active" OR NEW."AssignmentId" IS DISTINCT FROM OLD."AssignmentId" THEN
            PERFORM 1 FROM "Assignments" WHERE "Id" = NEW."AssignmentId" AND "Active" FOR SHARE;
            IF NOT FOUND THEN
                RAISE EXCEPTION 'UserAssignments.AssignmentId references a missing or removed Assignments row.'
                    USING ERRCODE = '23503', TABLE = 'UserAssignments', COLUMN = 'AssignmentId';
            END IF;
        END IF;
        RETURN NEW;
    END;
    $body$;
    CREATE TRIGGER "UserAssignments_ActiveParents" BEFORE INSERT OR UPDATE ON "UserAssignments"
        FOR EACH ROW EXECUTE FUNCTION cpnucleo_parents_userassignments();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000100_RelationshipIntegrity') THEN
    CREATE FUNCTION cpnucleo_parents_userprojects() RETURNS trigger LANGUAGE plpgsql AS $body$
    BEGIN
        IF NOT NEW."Active" THEN RETURN NEW; END IF;
        IF TG_OP = 'INSERT' OR NOT OLD."Active" OR NEW."UserId" IS DISTINCT FROM OLD."UserId" THEN
            PERFORM 1 FROM "Users" WHERE "Id" = NEW."UserId" AND "Active" FOR SHARE;
            IF NOT FOUND THEN
                RAISE EXCEPTION 'UserProjects.UserId references a missing or removed Users row.'
                    USING ERRCODE = '23503', TABLE = 'UserProjects', COLUMN = 'UserId';
            END IF;
        END IF;
        IF TG_OP = 'INSERT' OR NOT OLD."Active" OR NEW."ProjectId" IS DISTINCT FROM OLD."ProjectId" THEN
            PERFORM 1 FROM "Projects" WHERE "Id" = NEW."ProjectId" AND "Active" FOR SHARE;
            IF NOT FOUND THEN
                RAISE EXCEPTION 'UserProjects.ProjectId references a missing or removed Projects row.'
                    USING ERRCODE = '23503', TABLE = 'UserProjects', COLUMN = 'ProjectId';
            END IF;
        END IF;
        RETURN NEW;
    END;
    $body$;
    CREATE TRIGGER "UserProjects_ActiveParents" BEFORE INSERT OR UPDATE ON "UserProjects"
        FOR EACH ROW EXECUTE FUNCTION cpnucleo_parents_userprojects();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000100_RelationshipIntegrity') THEN
    CREATE FUNCTION cpnucleo_dependents_organizations() RETURNS trigger LANGUAGE plpgsql AS $body$
    BEGIN
        IF OLD."Active" AND NOT NEW."Active" THEN
            IF EXISTS (SELECT 1 FROM "Projects" WHERE "OrganizationId" = OLD."Id" AND "Active") THEN
                RAISE EXCEPTION 'Organizations row % still has active Projects.', OLD."Id"
                    USING ERRCODE = '23001', TABLE = 'Projects';
            END IF;

        END IF;
        RETURN NEW;
    END;
    $body$;
    CREATE TRIGGER "Organizations_ActiveDependents" BEFORE UPDATE OF "Active" ON "Organizations"
        FOR EACH ROW EXECUTE FUNCTION cpnucleo_dependents_organizations();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000100_RelationshipIntegrity') THEN
    CREATE FUNCTION cpnucleo_dependents_projects() RETURNS trigger LANGUAGE plpgsql AS $body$
    BEGIN
        IF OLD."Active" AND NOT NEW."Active" THEN
            IF EXISTS (SELECT 1 FROM "Assignments" WHERE "ProjectId" = OLD."Id" AND "Active") THEN
                RAISE EXCEPTION 'Projects row % still has active Assignments.', OLD."Id"
                    USING ERRCODE = '23001', TABLE = 'Assignments';
            END IF;
            UPDATE "UserProjects" SET "Active" = false, "DeletedAt" = COALESCE(NEW."DeletedAt", now())
            WHERE "ProjectId" = OLD."Id" AND "Active";
        END IF;
        RETURN NEW;
    END;
    $body$;
    CREATE TRIGGER "Projects_ActiveDependents" BEFORE UPDATE OF "Active" ON "Projects"
        FOR EACH ROW EXECUTE FUNCTION cpnucleo_dependents_projects();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000100_RelationshipIntegrity') THEN
    CREATE FUNCTION cpnucleo_dependents_workflows() RETURNS trigger LANGUAGE plpgsql AS $body$
    BEGIN
        IF OLD."Active" AND NOT NEW."Active" THEN
            IF EXISTS (SELECT 1 FROM "Assignments" WHERE "WorkflowId" = OLD."Id" AND "Active") THEN
                RAISE EXCEPTION 'Workflows row % still has active Assignments.', OLD."Id"
                    USING ERRCODE = '23001', TABLE = 'Assignments';
            END IF;

        END IF;
        RETURN NEW;
    END;
    $body$;
    CREATE TRIGGER "Workflows_ActiveDependents" BEFORE UPDATE OF "Active" ON "Workflows"
        FOR EACH ROW EXECUTE FUNCTION cpnucleo_dependents_workflows();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000100_RelationshipIntegrity') THEN
    CREATE FUNCTION cpnucleo_dependents_users() RETURNS trigger LANGUAGE plpgsql AS $body$
    BEGIN
        IF OLD."Active" AND NOT NEW."Active" THEN
            IF EXISTS (SELECT 1 FROM "Assignments" WHERE "UserId" = OLD."Id" AND "Active") THEN
                RAISE EXCEPTION 'Users row % still has active Assignments.', OLD."Id"
                    USING ERRCODE = '23001', TABLE = 'Assignments';
            END IF;
            IF EXISTS (SELECT 1 FROM "Appointments" WHERE "UserId" = OLD."Id" AND "Active") THEN
                RAISE EXCEPTION 'Users row % still has active Appointments.', OLD."Id"
                    USING ERRCODE = '23001', TABLE = 'Appointments';
            END IF;
            UPDATE "UserAssignments" SET "Active" = false, "DeletedAt" = COALESCE(NEW."DeletedAt", now())
            WHERE "UserId" = OLD."Id" AND "Active";
            UPDATE "UserProjects" SET "Active" = false, "DeletedAt" = COALESCE(NEW."DeletedAt", now())
            WHERE "UserId" = OLD."Id" AND "Active";
        END IF;
        RETURN NEW;
    END;
    $body$;
    CREATE TRIGGER "Users_ActiveDependents" BEFORE UPDATE OF "Active" ON "Users"
        FOR EACH ROW EXECUTE FUNCTION cpnucleo_dependents_users();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000100_RelationshipIntegrity') THEN
    CREATE FUNCTION cpnucleo_dependents_assignmenttypes() RETURNS trigger LANGUAGE plpgsql AS $body$
    BEGIN
        IF OLD."Active" AND NOT NEW."Active" THEN
            IF EXISTS (SELECT 1 FROM "Assignments" WHERE "AssignmentTypeId" = OLD."Id" AND "Active") THEN
                RAISE EXCEPTION 'AssignmentTypes row % still has active Assignments.', OLD."Id"
                    USING ERRCODE = '23001', TABLE = 'Assignments';
            END IF;

        END IF;
        RETURN NEW;
    END;
    $body$;
    CREATE TRIGGER "AssignmentTypes_ActiveDependents" BEFORE UPDATE OF "Active" ON "AssignmentTypes"
        FOR EACH ROW EXECUTE FUNCTION cpnucleo_dependents_assignmenttypes();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000100_RelationshipIntegrity') THEN
    CREATE FUNCTION cpnucleo_dependents_assignments() RETURNS trigger LANGUAGE plpgsql AS $body$
    BEGIN
        IF OLD."Active" AND NOT NEW."Active" THEN
            IF EXISTS (SELECT 1 FROM "Appointments" WHERE "AssignmentId" = OLD."Id" AND "Active") THEN
                RAISE EXCEPTION 'Assignments row % still has active Appointments.', OLD."Id"
                    USING ERRCODE = '23001', TABLE = 'Appointments';
            END IF;
            IF EXISTS (SELECT 1 FROM "AssignmentImpediments" WHERE "AssignmentId" = OLD."Id" AND "Active") THEN
                RAISE EXCEPTION 'Assignments row % still has active AssignmentImpediments.', OLD."Id"
                    USING ERRCODE = '23001', TABLE = 'AssignmentImpediments';
            END IF;
            UPDATE "UserAssignments" SET "Active" = false, "DeletedAt" = COALESCE(NEW."DeletedAt", now())
            WHERE "AssignmentId" = OLD."Id" AND "Active";
        END IF;
        RETURN NEW;
    END;
    $body$;
    CREATE TRIGGER "Assignments_ActiveDependents" BEFORE UPDATE OF "Active" ON "Assignments"
        FOR EACH ROW EXECUTE FUNCTION cpnucleo_dependents_assignments();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000100_RelationshipIntegrity') THEN
    CREATE FUNCTION cpnucleo_dependents_impediments() RETURNS trigger LANGUAGE plpgsql AS $body$
    BEGIN
        IF OLD."Active" AND NOT NEW."Active" THEN
            IF EXISTS (SELECT 1 FROM "AssignmentImpediments" WHERE "ImpedimentId" = OLD."Id" AND "Active") THEN
                RAISE EXCEPTION 'Impediments row % still has active AssignmentImpediments.', OLD."Id"
                    USING ERRCODE = '23001', TABLE = 'AssignmentImpediments';
            END IF;

        END IF;
        RETURN NEW;
    END;
    $body$;
    CREATE TRIGGER "Impediments_ActiveDependents" BEFORE UPDATE OF "Active" ON "Impediments"
        FOR EACH ROW EXECUTE FUNCTION cpnucleo_dependents_impediments();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000100_RelationshipIntegrity') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261006000100_RelationshipIntegrity', '11.0.1');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE EXTENSION IF NOT EXISTS pg_trgm;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Organizations_Active_Id" ON "Organizations" ("Id") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Projects_Active_Id" ON "Projects" ("Id") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Workflows_Active_Id" ON "Workflows" ("Id") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_AssignmentTypes_Active_Id" ON "AssignmentTypes" ("Id") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Impediments_Active_Id" ON "Impediments" ("Id") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Users_Active_Id" ON "Users" ("Id") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Assignments_Active_Id" ON "Assignments" ("Id") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Appointments_Active_Id" ON "Appointments" ("Id") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_AssignmentImpediments_Active_Id" ON "AssignmentImpediments" ("Id") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_UserAssignments_Active_Id" ON "UserAssignments" ("Id") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_UserProjects_Active_Id" ON "UserProjects" ("Id") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Projects_OrganizationId_Active" ON "Projects" ("OrganizationId") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Assignments_ProjectId_Active" ON "Assignments" ("ProjectId") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Assignments_WorkflowId_Active" ON "Assignments" ("WorkflowId") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Assignments_UserId_Active" ON "Assignments" ("UserId") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Assignments_AssignmentTypeId_Active" ON "Assignments" ("AssignmentTypeId") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Appointments_AssignmentId_Active" ON "Appointments" ("AssignmentId") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Appointments_UserId_Active" ON "Appointments" ("UserId") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_AssignmentImpediments_AssignmentId_Active" ON "AssignmentImpediments" ("AssignmentId") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_AssignmentImpediments_ImpedimentId_Active" ON "AssignmentImpediments" ("ImpedimentId") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_UserAssignments_UserId_Active" ON "UserAssignments" ("UserId") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_UserAssignments_AssignmentId_Active" ON "UserAssignments" ("AssignmentId") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_UserProjects_UserId_Active" ON "UserProjects" ("UserId") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_UserProjects_ProjectId_Active" ON "UserProjects" ("ProjectId") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_UserProjects_Membership" ON "UserProjects" ("UserId", "ProjectId") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Organizations_Name_Trgm" ON "Organizations" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Organizations_Description_Trgm" ON "Organizations" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Projects_Name_Trgm" ON "Projects" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Workflows_Name_Trgm" ON "Workflows" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_AssignmentTypes_Name_Trgm" ON "AssignmentTypes" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Impediments_Name_Trgm" ON "Impediments" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Users_Name_Trgm" ON "Users" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Users_Login_Trgm" ON "Users" USING gin ("Login" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Assignments_Name_Trgm" ON "Assignments" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Assignments_Description_Trgm" ON "Assignments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_Appointments_Description_Trgm" ON "Appointments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    CREATE INDEX "IX_AssignmentImpediments_Description_Trgm" ON "AssignmentImpediments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261006000200_ListAndSearchIndexes') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261006000200_ListAndSearchIndexes', '11.0.1');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261007000100_IdentityServerStores') THEN
    CREATE TABLE "IdentityPersistedGrants" (
        "Key" varchar(200) PRIMARY KEY,
        "Type" varchar(50) NOT NULL,
        "SubjectId" varchar(200),
        "SessionId" varchar(100),
        "ClientId" varchar(200) NOT NULL,
        "Description" varchar(200),
        "CreationTime" timestamptz NOT NULL,
        "Expiration" timestamptz,
        "ConsumedTime" timestamptz,
        "Data" text NOT NULL
    );
    CREATE INDEX "IX_IdentityPersistedGrants_Subject_Session_Type" ON "IdentityPersistedGrants" ("SubjectId", "SessionId", "Type");
    CREATE INDEX "IX_IdentityPersistedGrants_Subject_Client_Type" ON "IdentityPersistedGrants" ("SubjectId", "ClientId", "Type");
    CREATE INDEX "IX_IdentityPersistedGrants_Expiration" ON "IdentityPersistedGrants" ("Expiration");

    CREATE TABLE "IdentitySessions" (
        "Id" varchar(100) PRIMARY KEY,
        "UserId" uuid NOT NULL,
        "StartedAt" timestamptz NOT NULL,
        "EndedAt" timestamptz
    );
    CREATE INDEX "IX_IdentitySessions_UserId" ON "IdentitySessions" ("UserId");

    CREATE TABLE "IdentitySigningKeys" (
        "Id" varchar(64) PRIMARY KEY,
        "Algorithm" varchar(16) NOT NULL,
        "ProtectedKey" bytea NOT NULL,
        "CreatedAt" timestamptz NOT NULL,
        "ActivatesAt" timestamptz NOT NULL,
        "RetiresAt" timestamptz NOT NULL
    );

    CREATE TABLE "IdentityDataProtectionKeys" (
        "Id" integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
        "FriendlyName" text,
        "Xml" text NOT NULL
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261007000100_IdentityServerStores') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261007000100_IdentityServerStores', '11.0.1');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261007000200_RelationshipRestore') THEN
    CREATE FUNCTION cpnucleo_restore_users() RETURNS trigger LANGUAGE plpgsql AS $body$
    BEGIN
        UPDATE "UserAssignments" c SET "Active" = true, "DeletedAt" = NULL
        WHERE c."UserId" = NEW."Id" AND NOT c."Active" AND c."DeletedAt" = OLD."DeletedAt"
            AND EXISTS (SELECT 1 FROM "Assignments" p WHERE p."Id" = c."AssignmentId" AND p."Active");
        UPDATE "UserProjects" c SET "Active" = true, "DeletedAt" = NULL
        WHERE c."UserId" = NEW."Id" AND NOT c."Active" AND c."DeletedAt" = OLD."DeletedAt"
            AND EXISTS (SELECT 1 FROM "Projects" p WHERE p."Id" = c."ProjectId" AND p."Active");
        RETURN NULL;
    END;
    $body$;
    CREATE TRIGGER "Users_RestoreLinks" AFTER UPDATE OF "Active" ON "Users"
        FOR EACH ROW WHEN (NOT OLD."Active" AND NEW."Active")
        EXECUTE FUNCTION cpnucleo_restore_users();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261007000200_RelationshipRestore') THEN
    CREATE FUNCTION cpnucleo_restore_assignments() RETURNS trigger LANGUAGE plpgsql AS $body$
    BEGIN
        UPDATE "UserAssignments" c SET "Active" = true, "DeletedAt" = NULL
        WHERE c."AssignmentId" = NEW."Id" AND NOT c."Active" AND c."DeletedAt" = OLD."DeletedAt"
            AND EXISTS (SELECT 1 FROM "Users" p WHERE p."Id" = c."UserId" AND p."Active");
        RETURN NULL;
    END;
    $body$;
    CREATE TRIGGER "Assignments_RestoreLinks" AFTER UPDATE OF "Active" ON "Assignments"
        FOR EACH ROW WHEN (NOT OLD."Active" AND NEW."Active")
        EXECUTE FUNCTION cpnucleo_restore_assignments();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261007000200_RelationshipRestore') THEN
    CREATE FUNCTION cpnucleo_restore_projects() RETURNS trigger LANGUAGE plpgsql AS $body$
    BEGIN
        UPDATE "UserProjects" c SET "Active" = true, "DeletedAt" = NULL
        WHERE c."ProjectId" = NEW."Id" AND NOT c."Active" AND c."DeletedAt" = OLD."DeletedAt"
            AND EXISTS (SELECT 1 FROM "Users" p WHERE p."Id" = c."UserId" AND p."Active");
        RETURN NULL;
    END;
    $body$;
    CREATE TRIGGER "Projects_RestoreLinks" AFTER UPDATE OF "Active" ON "Projects"
        FOR EACH ROW WHEN (NOT OLD."Active" AND NEW."Active")
        EXECUTE FUNCTION cpnucleo_restore_projects();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261007000200_RelationshipRestore') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261007000200_RelationshipRestore', '11.0.1');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    DROP INDEX "IX_Organizations_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    DROP INDEX "IX_Organizations_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    DROP INDEX "IX_Projects_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    DROP INDEX "IX_Workflows_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    DROP INDEX "IX_AssignmentTypes_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    DROP INDEX "IX_Impediments_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    DROP INDEX "IX_Users_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    DROP INDEX "IX_Users_Login_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    DROP INDEX "IX_Assignments_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    DROP INDEX "IX_Assignments_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    DROP INDEX "IX_Appointments_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    DROP INDEX "IX_AssignmentImpediments_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    -- Rewrites the Bogus-generated demo dataset into a coherent project workspace: industry companies,
    -- their products and initiatives, feature/bug/chore tasks with matching time entries and blocker
    -- notes, readable logins, and task schedules whose board column follows their dates.
    --
    -- Generated rows are recognised by their text: Bogus Hacker names ("monitor transmitting back-end",
    -- in any letter case and spacing, even with words appended), Hacker.Phrase and blank legacy
    -- descriptions, "learner-NNNNNN" logins, the one password hash the importer gives every fake user,
    -- and this script's own catalog names and sentence templates. Its own
    -- output is recomputed deterministically, so a newer version (or a run that sees more of the dataset)
    -- converges every generated row and a repeated run changes nothing. Rows people created, the demo
    -- account, Ids, relations, Active, DeletedAt, CreatedAt and UpdatedAt are never changed; board
    -- columns and assignment types keep any name that isn't generated. Schedules are only set for tasks
    -- that don't have one yet, and their column follows the active board columns in order.
    --
    -- One statement, so it is atomic with or without an explicit transaction. It runs at the end of
    -- FakeDataCsvImporter, through the DemoWorkspaceNames data migrations, as the legacy compose.yaml
    -- init script, and by hand through scripts/apply-demo-workspace-names.sh. Keep
    -- docker-entrypoint-initdb.d/004-demo-workspace-names.sql identical to this file.
    DO $demo_workspace_names$
    DECLARE
        hacker_name constant text := '^(alarm|application|array|bandwidth|bus|capacitor|card|circuit|driver|feed|firewall|hard drive|interface|matrix|microchip|monitor|panel|pixel|port|program|protocol|sensor|system|transmitter) (backing up|bypassing|calculating|compressing|connecting|copying|generating|hacking|indexing|navigating|overriding|parsing|programming|quantifying|synthesizing|transmitting) (1080p|auxiliary|back-end|bluetooth|cross-platform|digital|haptic|mobile|multi-byte|neural|online|open-source|optical|primary|redundant|solid state|virtual|wireless)( .+)?$';
        hacker_phrase constant text := '^(If we |We need to |Try to |You can''t |Use the |The |I''ll |[a-z]+ing (up )?the ).*!$';
        -- LIKE patterns for this script's own task descriptions (plain matching keeps the scan cheap).
        task_patterns constant text[] := ARRAY[
            'Deliver % in %. Done when it is covered by tests, reviewed and demoed to the product owner.',
            'Users of % report % in %. Reproduce it on staging, fix the root cause and add a regression test.',
            'Maintenance on % for %. No user-facing change expected; keep the build green.'];
        learner_login constant text := '^learner-[0-9]+$';
        demo_login constant text := 'demo@cpnucleo.local';
        shared_hash_minimum constant int := 50;
        stem_count constant int := 60;
        industry_count constant int := 14;
        systems_per_industry constant int := 12;
        initiative_count constant int := 32;
        verbs_per_role constant int := 12;
        features_per_project constant int := 40;
        workflow_names constant text[] := ARRAY['Backlog', 'To Do', 'In Progress', 'In Review', 'Testing', 'Done'];
        type_names constant text[] := ARRAY['Feature', 'Bug', 'Chore', 'Spike', 'Support', 'Research'];
        entry_patterns text[];
        note_patterns text[];
        blocked_column constant text := '(block|on hold|hold|waiting|imped|parked|stuck|bloque|aguard|espera)';
        done_column constant text := '(done|closed|complete|shipped|resolved|finished|released|deployed|conclu|feito|pronto|entregue)';
        flow_ids uuid[];
        flow_columns int;
        done_id uuid;
        done_name text;
        first_active int;
        realign boolean;
        overflow bigint;
        changed bigint;
        summary text := '';
        board text;
    BEGIN
        IF to_regclass('public."Assignments"') IS NULL OR to_regclass('public."Users"') IS NULL THEN
            RAISE NOTICE 'Demo workspace names skipped: the Cpnucleo schema does not exist.';
            RETURN;
        END IF;

        -- Catalogs: (kind, group, index, value, detail).
        CREATE TEMP TABLE demo_names_catalog (kind text, grp int, idx int, val text, detail text);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'stem', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Northwind', 'Blue Harbor', 'Cedar Ridge', 'Atlas', 'Lumen', 'Brightwave', 'Ironbridge', 'Silver Pine', 'Redwood', 'Clearpath',
            'Summit', 'Harborview', 'Oakline', 'Polaris', 'Riverstone', 'Greenfield', 'Skyline', 'Bluefin', 'Copperleaf', 'Evergreen',
            'Maple Street', 'Highland', 'Starling', 'Westgate', 'Granite Peak', 'Sunfield', 'Driftwood', 'Pinecrest', 'Meridian', 'Lakeshore',
            'Falcon', 'Horizon', 'Keystone', 'Larkspur', 'Moonstone', 'Nimbus', 'Orchard', 'Pioneer', 'Quarry Lane', 'Rosewood',
            'Sterling', 'Tidewater', 'Unity', 'Vantage', 'Willow Creek', 'Zenith', 'Amberly', 'Bayside', 'Crescent', 'Dovetail',
            'Elmstead', 'Foxglove', 'Goldcrest', 'Hollowbrook', 'Indigo', 'Juniper', 'Kestrel', 'Lighthouse', 'Mosaic', 'Northstar'
        ]) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'city', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Lisbon', 'Porto', 'São Paulo', 'Curitiba', 'Austin', 'Denver', 'Toronto', 'Dublin',
            'Berlin', 'Amsterdam', 'Madrid', 'Lyon', 'Kraków', 'Cape Town', 'Singapore', 'Sydney'
        ]) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val, detail) VALUES
            ('industry', 0, 0, 'Logistics', 'Freight and last-mile delivery operator'),
            ('industry', 0, 1, 'Health', 'Network of outpatient clinics'),
            ('industry', 0, 2, 'Bank', 'Regional retail bank'),
            ('industry', 0, 3, 'Retail', 'Omnichannel retail chain'),
            ('industry', 0, 4, 'Labs', 'Product design and software studio'),
            ('industry', 0, 5, 'Energy', 'Renewable energy provider'),
            ('industry', 0, 6, 'Insurance', 'Home and auto insurer'),
            ('industry', 0, 7, 'Media', 'Digital publishing group'),
            ('industry', 0, 8, 'Education', 'Online learning platform'),
            ('industry', 0, 9, 'Manufacturing', 'Industrial parts manufacturer'),
            ('industry', 0, 10, 'Travel', 'Travel booking agency'),
            ('industry', 0, 11, 'Foods', 'Food distribution company'),
            ('industry', 0, 12, 'Telecom', 'Broadband and mobile carrier'),
            ('industry', 0, 13, 'Software', 'B2B SaaS company');

        -- Products per industry (disjoint, so project names are unique across industries).
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'system', s.grp, u.ordinality - 1, u.val
        FROM (VALUES
            (0, ARRAY['Shipment Tracking', 'Route Planner', 'Warehouse Scanner App', 'Fleet Dashboard', 'Carrier Portal', 'Dock Scheduling', 'Freight Quotes', 'Customs Filing', 'Proof of Delivery', 'Returns Hub', 'Load Optimizer', 'Driver App']),
            (1, ARRAY['Patient Records', 'Appointment Scheduling', 'Telehealth', 'Lab Results', 'Prescription Refills', 'Patient Portal', 'Clinic Billing', 'Care Plans', 'Nurse Rostering', 'Insurance Verification', 'Vaccination Registry', 'Referral Management']),
            (2, ARRAY['Mobile Banking', 'Loan Origination', 'Card Management', 'Fraud Monitoring', 'Open Banking API', 'Branch Booking', 'KYC Onboarding', 'Statement Archive', 'Savings Goals', 'Wire Transfers', 'Credit Scoring', 'ATM Locator']),
            (3, ARRAY['Online Store', 'Checkout', 'Loyalty Program', 'Store Inventory', 'Click and Collect', 'Product Catalog', 'Gift Cards', 'Price Labels', 'Returns Portal', 'Customer Reviews', 'Promotions Engine', 'Point of Sale']),
            (4, ARRAY['Design System', 'Prototype Studio', 'Client Portal', 'Time Tracking', 'Asset Library', 'Feedback Board', 'Proposal Builder', 'Usability Lab', 'Component Docs', 'Sprint Reports', 'Brand Guidelines', 'Mockup Reviews']),
            (5, ARRAY['Smart Meter Portal', 'Outage Map', 'Solar Monitoring', 'Field Crew App', 'Grid Analytics', 'Tariff Calculator', 'EV Charging', 'Meter Reading', 'Energy Insights', 'Asset Maintenance', 'Demand Response', 'Billing Statements']),
            (6, ARRAY['Claims Processing', 'Policy Admin', 'Quote Engine', 'Agent Portal', 'Underwriting Rules', 'Renewals', 'Broker API', 'Customer Self-Service', 'Fraud Screening', 'Document Vault', 'Premium Billing', 'Roadside Assistance']),
            (7, ARRAY['Publishing CMS', 'Paywall', 'Newsletter', 'Video Player', 'Podcast Feed', 'Ad Manager', 'Comments', 'Editorial Calendar', 'Photo Archive', 'Live Blog', 'Recommendations', 'Audience Analytics']),
            (8, ARRAY['Course Catalog', 'Learning Portal', 'Gradebook', 'Enrollment', 'Virtual Classroom', 'Quiz Engine', 'Certificates', 'Tutor Matching', 'Student Records', 'Assignment Submissions', 'Discussion Forums', 'Attendance Tracker']),
            (9, ARRAY['Production Planning', 'Quality Control', 'Machine Monitoring', 'Supplier Portal', 'Bill of Materials', 'Maintenance Scheduler', 'Shop Floor App', 'Inventory Control', 'Safety Reporting', 'Batch Tracking', 'Shift Handover', 'Purchase Orders']),
            (10, ARRAY['Booking Engine', 'Itinerary App', 'Hotel Search', 'Flight Status', 'Loyalty Miles', 'Travel Insurance', 'Car Rental', 'Group Bookings', 'Visa Assistant', 'Trip Reviews', 'Fare Alerts', 'Concierge Chat']),
            (11, ARRAY['Order Management', 'Delivery Tracker', 'Menu Builder', 'Supplier Orders', 'Cold Chain Monitor', 'Recipe Costing', 'Wholesale Portal', 'Route Dispatch', 'Allergen Labels', 'Stock Forecast', 'Restaurant App', 'Invoice Matching']),
            (12, ARRAY['Customer Portal', 'Plan Selector', 'Network Status', 'SIM Activation', 'Billing Platform', 'Number Porting', 'Field Installation', 'Roaming', 'Usage Dashboard', 'Support Desk', 'Device Shop', 'Fiber Coverage Map']),
            (13, ARRAY['Admin Console', 'Subscription Billing', 'Public API', 'Developer Portal', 'Onboarding Flow', 'Usage Analytics', 'Single Sign-On', 'Audit Logging', 'Feature Flags', 'Status Page', 'Help Center', 'Integrations Hub'])
        ) AS s(grp, vals)
        CROSS JOIN LATERAL unnest(s.vals) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'initiative', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Redesign', 'Cloud Migration', 'v2 Launch', 'Modernization', 'Performance Overhaul', 'Accessibility Audit', 'MVP', 'Localization',
            'Security Hardening', 'Integration', 'Rollout', 'Refactor', 'Mobile Support', 'Self-Service', 'Automation', 'Data Cleanup',
            'Observability', 'Cost Reduction', 'Pilot', 'Replatform', 'Compliance Update', 'Onboarding Revamp', 'API Upgrade', 'Beta',
            'Offline Mode', 'Reliability Sprint', 'Analytics', 'Consolidation', 'Multi-Region', 'UX Polish', 'Go-Live', 'Phase 2'
        ]) WITH ORDINALITY AS u(val);

        -- Task subjects: 24 per industry (indexes 0-23) plus 16 shared ones (indexes 24-39).
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'feature', s.grp, u.ordinality - 1, u.val
        FROM (VALUES
            (0, ARRAY['shipment labels', 'delivery windows', 'route optimization', 'barcode scanning', 'proof-of-delivery photos', 'carrier rates', 'pallet tracking', 'customs forms', 'dock appointments', 'driver check-in', 'ETA notifications', 'returns intake', 'fuel reports', 'load manifests', 'geofence alerts', 'damage claims',
                 'cold storage alerts', 'delivery signatures', 'shipment splitting', 'warehouse slots', 'pickup requests', 'carrier scorecards', 'cross-dock transfers', 'delivery exceptions']),
            (1, ARRAY['appointment reminders', 'lab result sharing', 'consent forms', 'prescription renewals', 'visit summaries', 'insurance cards', 'triage questionnaire', 'provider calendar', 'patient messaging', 'allergy list', 'discharge notes', 'video visits', 'copay estimates', 'care team view', 'waitlist', 'referral letters',
                 'patient intake', 'vital signs chart', 'immunization records', 'medication list', 'clinic hours', 'telehealth waiting room', 'lab orders', 'visit invoices']),
            (2, ARRAY['card freeze', 'transfer limits', 'loan calculator', 'statement download', 'KYC document upload', 'savings goals', 'recurring transfers', 'spending insights', 'PIN reset', 'overdraft alerts', 'beneficiary list', 'cheque deposit', 'credit limit requests', 'travel notices', 'account nicknames', 'interest summary',
                 'direct debits', 'foreign exchange rates', 'joint accounts', 'mortgage applications', 'card disputes', 'standing orders', 'tax certificates', 'push payment alerts']),
            (3, ARRAY['coupon codes', 'wish lists', 'product reviews', 'size guide', 'gift card balance', 'store pickup', 'stock alerts', 'abandoned cart emails', 'price matching', 'bundle offers', 'loyalty points', 'receipt lookup', 'product comparison', 'back-in-stock alerts', 'shelf labels', 'order tracking',
                 'gift wrapping', 'delivery slots', 'store locator', 'product filters', 'flash sales', 'return labels', 'pickup lockers', 'price drop alerts']),
            (4, ARRAY['design tokens', 'component previews', 'client approvals', 'feedback pins', 'asset tagging', 'version history', 'proposal templates', 'usability notes', 'color contrast checks', 'icon set', 'handoff specs', 'sprint summary', 'Figma import', 'review comments', 'style guide pages', 'prototype links',
                 'moodboards', 'client invoices', 'project timelines', 'retainer hours', 'design QA checklist', 'user interview notes', 'animation specs', 'case study pages']),
            (5, ARRAY['meter readings', 'outage reports', 'solar yield charts', 'tariff comparison', 'EV charger booking', 'usage alerts', 'payment plans', 'crew dispatch', 'asset inspections', 'peak hour pricing', 'carbon savings', 'maintenance tickets', 'moving home flow', 'smart thermostat link', 'energy tips', 'budget billing',
                 'direct debit setup', 'meter exchange booking', 'feed-in tariffs', 'battery storage view', 'home energy audit', 'green energy certificates', 'outage compensation', 'tariff switching']),
            (6, ARRAY['claim photos', 'quote comparison', 'policy documents', 'renewal reminders', 'premium installments', 'accident reports', 'coverage summary', 'beneficiary changes', 'underwriting notes', 'broker commissions', 'roadside requests', 'no-claims bonus', 'deductible options', 'adjuster scheduling', 'risk questionnaire', 'proof of insurance',
                 'pet cover', 'home inventory', 'claim status tracker', 'policy cancellation', 'multi-car discount', 'windscreen claims', 'travel cover', 'payment reminders']),
            (7, ARRAY['article drafts', 'paywall meter', 'newsletter signup', 'video captions', 'podcast chapters', 'ad slots', 'comment moderation', 'editorial calendar', 'photo credits', 'live updates', 'related articles', 'reading time', 'author pages', 'breaking news alerts', 'subscription offers', 'content tags',
                 'push alerts', 'print edition', 'video playlists', 'reader polls', 'corrections log', 'embargo dates', 'syndication feed', 'podcast transcripts']),
            (8, ARRAY['course enrollment', 'quiz timer', 'certificate download', 'grade export', 'lesson bookmarks', 'discussion threads', 'assignment uploads', 'attendance check-in', 'tutor booking', 'progress tracker', 'video lessons', 'rubric scoring', 'class roster', 'deadline reminders', 'plagiarism check', 'learning paths',
                 'parent portal', 'exam timetable', 'course reviews', 'scholarship applications', 'lesson notes', 'peer review', 'office hours', 'transcript requests']),
            (9, ARRAY['work orders', 'defect reports', 'machine alerts', 'batch traceability', 'supplier quotes', 'BOM revisions', 'preventive maintenance', 'shift notes', 'safety incidents', 'spare parts', 'scrap tracking', 'line efficiency', 'purchase approvals', 'calibration logs', 'material requests', 'label printing',
                 'tool tracking', 'production schedule', 'downtime reasons', 'quality audits', 'inbound inspections', 'packing lists', 'energy usage', 'operator training']),
            (10, ARRAY['seat selection', 'fare alerts', 'itinerary sharing', 'hotel filters', 'flight status updates', 'miles balance', 'booking changes', 'travel insurance add-on', 'car rental extras', 'group invoices', 'visa checklist', 'trip reviews', 'boarding passes', 'baggage add-on', 'cancellation refunds', 'destination guides',
                 'price calendar', 'loyalty upgrades', 'check-in reminders', 'multi-city search', 'refund vouchers', 'hotel reviews', 'airport transfers', 'travel documents']),
            (11, ARRAY['menu items', 'delivery slots', 'allergen labels', 'recipe costs', 'supplier orders', 'temperature alerts', 'wholesale pricing', 'standing orders', 'substitutions', 'stock forecast', 'driver routes', 'invoice matching', 'expiry tracking', 'nutrition facts', 'order cut-off times', 'credit notes',
                 'pallet returns', 'price lists', 'batch recalls', 'delivery notes', 'customer catalogs', 'minimum order rules', 'supplier certificates', 'waste reports']),
            (12, ARRAY['plan upgrades', 'data usage alerts', 'SIM activation', 'number porting', 'roaming packs', 'bill breakdown', 'outage notices', 'installation booking', 'device financing', 'coverage checker', 'eSIM download', 'family plans', 'top-ups', 'contract renewal', 'speed test', 'router setup',
                 'SIM swap', 'international calling', 'parental controls', 'bill disputes', 'loyalty discounts', '5G upgrade', 'home moves', 'voicemail settings']),
            (13, ARRAY['API keys', 'webhooks', 'SSO login', 'audit trail', 'feature flags', 'usage limits', 'team invitations', 'role management', 'billing plans', 'rate limiting', 'status page', 'data export', 'onboarding checklist', 'integration marketplace', 'two-factor login', 'sandbox accounts',
                 'SCIM provisioning', 'usage invoices', 'API changelog', 'workspace settings', 'trial extensions', 'IP allowlist', 'export scheduling', 'notification preferences'])
        ) AS s(grp, vals)
        CROSS JOIN LATERAL unnest(s.vals) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'feature', -1, 23 + ordinality, val FROM unnest(ARRAY[
            'CSV export', 'password reset', 'email notifications', 'saved filters', 'bulk edit', 'dark mode', 'activity feed', 'dashboard widgets',
            'profile settings', 'search suggestions', 'file uploads', 'language picker', 'session timeout', 'accessibility labels', 'keyboard shortcuts', 'PDF reports'
        ]) WITH ORDINALITY AS u(val);

        -- Task wording per role: 0 feature, 1 bug (val = title defect, detail = report wording), 2 chore.
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'verb', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Add', 'Build', 'Implement', 'Design', 'Enable', 'Support', 'Introduce', 'Prototype', 'Ship', 'Extend', 'Improve', 'Redesign'
        ]) WITH ORDINALITY AS u(val);
        INSERT INTO demo_names_catalog (kind, grp, idx, val, detail) VALUES
            ('verb', 1, 0, 'crash', 'crashes'), ('verb', 1, 1, 'wrong totals', 'wrong totals'),
            ('verb', 1, 2, 'timeout', 'timeouts'), ('verb', 1, 3, 'broken layout', 'a broken layout'),
            ('verb', 1, 4, 'duplicate entries', 'duplicate entries'), ('verb', 1, 5, 'missing translations', 'missing translations'),
            ('verb', 1, 6, 'slow loading', 'slow loading'), ('verb', 1, 7, 'validation error', 'validation errors'),
            ('verb', 1, 8, 'broken link', 'broken links'), ('verb', 1, 9, 'race condition', 'intermittent failures'),
            ('verb', 1, 10, 'memory leak', 'growing memory use'), ('verb', 1, 11, 'wrong sorting', 'wrong sorting');
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'verb', 2, ordinality - 1, val FROM unnest(ARRAY[
            'Upgrade dependencies of', 'Add unit tests for', 'Refactor', 'Document', 'Add monitoring to', 'Clean up logs in',
            'Remove dead code from', 'Add CI checks for', 'Improve error handling in', 'Review permissions of', 'Add metrics to', 'Archive old data from'
        ]) WITH ORDINALITY AS u(val);

        -- Time-entry lines per role; %1$s is the defect, %2$s the subject.
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'entry', s.grp, u.ordinality - 1, u.val
        FROM (VALUES
            (0, ARRAY['Implemented the main flow for %2$s', 'Wrote unit tests for %2$s', 'Addressed review comments on %2$s', 'Paired on %2$s edge cases',
                      'Updated the API contract for %2$s', 'Demoed %2$s to the product owner', 'Refined the %2$s UI copy', 'Opened the pull request for %2$s']),
            (1, ARRAY['Reproduced the %1$s in %2$s on staging', 'Investigated logs and traces for the %1$s', 'Found the root cause of the %1$s in %2$s', 'Implemented the fix for the %1$s',
                      'Added a regression test for %2$s', 'Verified the %2$s fix in QA', 'Discussed the %1$s impact with support', 'Deployed the %2$s hotfix']),
            (2, ARRAY['Updated %2$s dependencies and ran the test suite', 'Cleaned up %2$s configuration', 'Reviewed CI failures in %2$s', 'Wrote documentation for %2$s',
                      'Removed unused code from %2$s', 'Tuned %2$s dashboards and alerts', 'Reviewed %2$s access rules', 'Planned follow-up work for %2$s'])
        ) AS s(grp, vals)
        CROSS JOIN LATERAL unnest(s.vals) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'blocker', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Waiting on design sign-off for %s', 'Waiting on security review of %s', 'Missing production access for %s', 'Unclear acceptance criteria for %s',
            'Third-party API outage affecting %s', 'Staging environment down for %s', 'Pending legal approval for %s', 'Flaky end-to-end tests in %s',
            'Blocked by upstream release of %s', 'Key reviewer unavailable for %s'
        ]) WITH ORDINALITY AS u(val);
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'area', 0, ordinality - 1, val FROM unnest(ARRAY[
            'payments', 'authentication', 'reporting', 'search', 'notifications', 'checkout',
            'onboarding', 'data import', 'the mobile release', 'the API gateway', 'billing', 'analytics'
        ]) WITH ORDINALITY AS u(val);
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'note', 0, ordinality - 1, val FROM unnest(ARRAY[
            '%s. Raised in stand-up; an owner is following up.', '%s. Escalated to the project lead.',
            '%s. Work continues on other tasks meanwhile.', '%s. Revisit at the next planning session.'
        ]) WITH ORDINALITY AS u(val);

        ANALYZE demo_names_catalog;

        -- LIKE patterns for this script's own time entries and blocker notes (the templates contain no % or _).
        SELECT array_agg(replace(replace(val, '%1$s', '%'), '%2$s', '%') || '.') INTO entry_patterns FROM demo_names_catalog WHERE kind = 'entry';
        SELECT array_agg(replace(val, '%s', '%')) INTO note_patterns FROM demo_names_catalog WHERE kind = 'note';

        -- Organizations: brand stem x industry, a bijection for up to 840 generated rows.
        CREATE TEMP TABLE demo_names_org (id uuid PRIMARY KEY, generated boolean, industry int, name text, description text);
        INSERT INTO demo_names_org (id, generated)
        SELECT o."Id", regexp_replace(lower(btrim(o."Name")), '\s+', ' ', 'g') ~ hacker_name OR EXISTS (
                   SELECT 1 FROM demo_names_catalog s JOIN demo_names_catalog i ON i.kind = 'industry'
                   WHERE s.kind = 'stem' AND o."Name" = s.val || ' ' || i.val AND o."Description" LIKE i.detail || ' based in %.')
        FROM "Organizations" o;
        SELECT count(*) INTO overflow FROM demo_names_org WHERE generated;
        IF overflow > stem_count * industry_count THEN
            RAISE EXCEPTION 'Demo workspace names: % generated organizations exceed the % available names.', overflow, stem_count * industry_count;
        END IF;
        UPDATE demo_names_org m
        SET industry = (g.n / stem_count + g.n % stem_count) % industry_count,
            name = s.val || ' ' || i.val,
            description = i.detail || ' based in ' || c.val || '.'
        FROM (SELECT id, row_number() OVER (ORDER BY id) - 1 AS n FROM demo_names_org WHERE generated) g
        JOIN demo_names_catalog s ON s.kind = 'stem' AND s.idx = g.n % stem_count
        JOIN demo_names_catalog i ON i.kind = 'industry' AND i.idx = (g.n / stem_count + g.n % stem_count) % industry_count
        JOIN demo_names_catalog c ON c.kind = 'city' AND c.idx = g.n % 16
        WHERE g.id = m.id;
        UPDATE demo_names_org SET industry = abs(hashtext(id::text)::bigint) % industry_count WHERE NOT generated;
        ANALYZE demo_names_org;

        UPDATE "Organizations" t SET "Name" = m.name, "Description" = m.description
        FROM demo_names_org m
        WHERE m.id = t."Id" AND m.generated AND (t."Name", t."Description") IS DISTINCT FROM (m.name, m.description);
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format('Organizations=%s', changed);

        -- Projects: an industry product x initiative, unique within and across industries (the stride 7
        -- is coprime with 32, so each product gets distinct initiatives).
        CREATE TEMP TABLE demo_names_project (id uuid PRIMARY KEY, generated boolean, industry int, name text);
        INSERT INTO demo_names_project (id, generated, industry, name)
        SELECT p."Id",
               regexp_replace(lower(btrim(p."Name")), '\s+', ' ', 'g') ~ hacker_name OR p."Name" IN (
                   SELECT s.val || ' ' || i.val FROM demo_names_catalog s JOIN demo_names_catalog i ON i.kind = 'initiative' WHERE s.kind = 'system'),
               o.industry, p."Name"
        FROM "Projects" p JOIN demo_names_org o ON o.id = p."OrganizationId";
        SELECT count(*) INTO overflow FROM (
            SELECT industry FROM demo_names_project WHERE generated GROUP BY industry HAVING count(*) > systems_per_industry * initiative_count) x;
        IF overflow > 0 THEN
            RAISE EXCEPTION 'Demo workspace names: generated projects exceed the % names available per industry.', systems_per_industry * initiative_count;
        END IF;
        UPDATE demo_names_project m SET name = s.val || ' ' || i.val
        FROM (SELECT id, industry, row_number() OVER (PARTITION BY industry ORDER BY id) - 1 AS j FROM demo_names_project WHERE generated) g
        JOIN demo_names_catalog s ON s.kind = 'system' AND s.grp = g.industry AND s.idx = g.j % systems_per_industry
        JOIN demo_names_catalog i ON i.kind = 'initiative'
            AND i.idx = ((g.j / systems_per_industry) * 7 + (g.j % systems_per_industry) * 5 + g.industry * 3) % initiative_count
        WHERE g.id = m.id;
        ANALYZE demo_names_project;

        UPDATE "Projects" t SET "Name" = m.name FROM demo_names_project m
        WHERE m.id = t."Id" AND m.generated AND t."Name" IS DISTINCT FROM m.name;
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Projects=%s', changed);

        -- Generated workflows become the board columns in their order (legacy datasets number them from
        -- 2062); columns with any other name are kept.
        WITH ranked AS (
            SELECT "Id", row_number() OVER (ORDER BY "Order", "Id")::int AS position
            FROM "Workflows" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name)
        UPDATE "Workflows" t
        SET "Name" = CASE WHEN ranked.position <= cardinality(workflow_names) THEN workflow_names[ranked.position] ELSE 'Stage ' || ranked.position END
        FROM ranked WHERE ranked."Id" = t."Id";
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Workflows=%s', changed);

        -- Generated assignment types become Feature, Bug and Chore. Every type's name picks the task
        -- wording: bug-like names get bug reports, chore-like names maintenance, the rest (Feature, Story,
        -- Task...) features.
        SELECT count(*) INTO overflow FROM "AssignmentTypes" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name;
        IF overflow > cardinality(type_names) THEN
            RAISE EXCEPTION 'Demo workspace names: % generated assignment types exceed the % available names.', overflow, cardinality(type_names);
        END IF;
        WITH named AS (
            SELECT "Id", type_names[row_number() OVER (ORDER BY "Id")::int] AS name
            FROM "AssignmentTypes" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name)
        UPDATE "AssignmentTypes" t SET "Name" = named.name FROM named WHERE named."Id" = t."Id";
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', AssignmentTypes=%s', changed);
        CREATE TEMP TABLE demo_names_type (id uuid PRIMARY KEY, name text, role int);
        INSERT INTO demo_names_type
        SELECT "Id", "Name", CASE
            WHEN "Name" ~* '(bug|defect|fix|incident|issue|problem|erro|falha|defeito)' THEN 1
            WHEN "Name" ~* '(chore|maint|tech|debt|ops|support|refactor|manuten|suporte)' THEN 2
            ELSE 0 END
        FROM "AssignmentTypes";

        -- Impediments: blocker x area.
        CREATE TEMP TABLE demo_names_impediment (id uuid PRIMARY KEY, name text);
        INSERT INTO demo_names_impediment
        SELECT x."Id", format(b.val, a.val)
        FROM (SELECT "Id", row_number() OVER (ORDER BY "Id") - 1 AS n FROM "Impediments"
              WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name OR "Name" IN (
                  SELECT format(b.val, a.val) FROM demo_names_catalog b JOIN demo_names_catalog a ON a.kind = 'area' WHERE b.kind = 'blocker')) x
        JOIN demo_names_catalog b ON b.kind = 'blocker' AND b.idx = x.n % 10
        JOIN demo_names_catalog a ON a.kind = 'area' AND a.idx = (x.n / 10 + x.n % 10) % 12;
        SELECT count(*) INTO overflow FROM "Impediments" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name OR "Name" IN (
            SELECT format(b.val, a.val) FROM demo_names_catalog b JOIN demo_names_catalog a ON a.kind = 'area' WHERE b.kind = 'blocker');
        IF overflow > 120 THEN
            RAISE EXCEPTION 'Demo workspace names: % generated impediments exceed the 120 available names.', overflow;
        END IF;
        UPDATE "Impediments" t SET "Name" = m.name FROM demo_names_impediment m
        WHERE m.id = t."Id" AND t."Name" IS DISTINCT FROM m.name;
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Impediments=%s', changed);

        -- Tasks: wording by role; the subject comes from the project's industry or the shared pool.
        -- The stride 7 is coprime with 40, so names are unique within a project and type for up to 480 tasks.
        CREATE TEMP TABLE demo_names_task (
            id uuid PRIMARY KEY, project_id uuid, role int, hours int, has_entries boolean, scheduled boolean, k int, shift int,
            subject text, defect text, name text, description text,
            cur_start timestamptz, cur_end timestamptz, start_date timestamptz, end_date timestamptz, workflow_id uuid);
        INSERT INTO demo_names_task (id, project_id, role, hours, cur_start, cur_end, has_entries, scheduled, k, shift)
        SELECT x."Id", x."ProjectId", ty.role, x."AmountHours", x."StartDate", x."EndDate",
               EXISTS (SELECT 1 FROM "Appointments" e WHERE e."AssignmentId" = x."Id"),
               (x."StartDate" AT TIME ZONE 'UTC')::time = '09:00' AND (x."EndDate" AT TIME ZONE 'UTC')::time = '17:00',
               row_number() OVER (PARTITION BY x."ProjectId", x."AssignmentTypeId" ORDER BY x."Id") - 1,
               abs(hashtext(x."ProjectId"::text)::bigint) % features_per_project
        FROM "Assignments" x JOIN demo_names_type ty ON ty.id = x."AssignmentTypeId"
        WHERE regexp_replace(lower(btrim(x."Name")), '\s+', ' ', 'g') ~ hacker_name OR x."Description" LIKE ANY (task_patterns);
        SELECT count(*) INTO overflow FROM demo_names_task WHERE k >= verbs_per_role * features_per_project;
        IF overflow > 0 THEN
            RAISE EXCEPTION 'Demo workspace names: % generated tasks exceed the % names available per project and type.', overflow, verbs_per_role * features_per_project;
        END IF;
        UPDATE demo_names_task t
        SET subject = f.val, defect = v.val,
            name = CASE t.role WHEN 1 THEN 'Fix ' || v.val || ' in ' || f.val ELSE v.val || ' ' || f.val END,
            description = CASE t.role
                WHEN 0 THEN format('Deliver %s in %s. Done when it is covered by tests, reviewed and demoed to the product owner.', f.val, p.name)
                WHEN 1 THEN format('Users of %s report %s in %s. Reproduce it on staging, fix the root cause and add a regression test.', p.name, v.detail, f.val)
                ELSE format('Maintenance on %s for %s. No user-facing change expected; keep the build green.', f.val, p.name) END
        FROM demo_names_project p, demo_names_catalog v, demo_names_catalog f
        WHERE p.id = t.project_id
          AND v.kind = 'verb' AND v.grp = t.role AND v.idx = t.k % verbs_per_role
          AND f.kind = 'feature'
          AND f.idx = ((t.k / verbs_per_role) * 7 + (t.k % verbs_per_role) * 3 + t.shift) % features_per_project
          AND f.grp = CASE WHEN ((t.k / verbs_per_role) * 7 + (t.k % verbs_per_role) * 3 + t.shift) % features_per_project < 24 THEN p.industry ELSE -1 END;
        ANALYZE demo_names_task;

        -- The board: active columns in order. Blocked-style columns (blocked, on hold, waiting...) are
        -- not a stage; the done column is the last one named like done (else the last stage), and the
        -- columns before it are the stages a task passes through.
        SELECT string_agg("Name", ' | ' ORDER BY "Order", "Id") INTO board FROM "Workflows" WHERE "Active";
        SELECT "Id", "Name" INTO done_id, done_name FROM "Workflows"
        WHERE "Active" AND "Name" !~* blocked_column
        ORDER BY ("Name" ~* done_column) DESC, "Order" DESC, "Id" DESC LIMIT 1;
        SELECT array_agg(w."Id" ORDER BY w."Order", w."Id") INTO flow_ids
        FROM "Workflows" w JOIN "Workflows" d ON d."Id" = done_id
        WHERE w."Active" AND w."Name" !~* blocked_column AND (w."Order", w."Id") < (d."Order", d."Id");
        flow_columns := COALESCE(cardinality(flow_ids), 0);
        -- Set only by the DemoWorkspaceBoard migration: re-place already scheduled generated tasks once.
        realign := COALESCE(current_setting('cpnucleo.demo_realign_board', true), '') = 'on';

        -- Schedules for generated tasks that have none yet. Tasks with time entries are spread over the
        -- past 270 days (the latest still in flight), the others from 60 days ago to 90 days ahead; each
        -- is sized by its hours and put in the column its dates imply: the first stages before it
        -- starts, the later ones while it runs, the done column once it ends.
        IF flow_columns >= 1 THEN
            first_active := CASE WHEN flow_columns >= 4 THEN 3 WHEN flow_columns >= 2 THEN 2 ELSE 1 END;
            WITH placed AS (
                SELECT id, hours,
                       date_trunc('day', now(), 'UTC') + interval '9 hours'
                           + CASE WHEN has_entries THEN -270 ELSE -60 END * interval '1 day'
                           + floor((row_number() OVER (PARTITION BY project_id, has_entries ORDER BY id) - 1)
                                   * CASE WHEN has_entries THEN 267.0 ELSE 150.0 END
                                   / count(*) OVER (PARTITION BY project_id, has_entries)) * interval '1 day' AS start_date
                FROM demo_names_task WHERE NOT scheduled)
            UPDATE demo_names_task t
            SET start_date = placed.start_date,
                end_date = placed.start_date + (greatest(ceil(placed.hours / 4.0), 1) - 1) * interval '1 day' + interval '8 hours'
            FROM placed WHERE placed.id = t.id;
            UPDATE demo_names_task SET workflow_id = CASE
                WHEN COALESCE(end_date, cur_end) < now() THEN done_id
                WHEN COALESCE(start_date, cur_start) > now() + interval '30 days' THEN flow_ids[1]
                WHEN COALESCE(start_date, cur_start) > now() THEN flow_ids[CASE WHEN flow_columns >= 4 THEN 2 ELSE 1 END]
                ELSE flow_ids[least(flow_columns, first_active + floor(
                         extract(epoch FROM now() - COALESCE(start_date, cur_start))
                         / extract(epoch FROM COALESCE(end_date, cur_end) - COALESCE(start_date, cur_start))
                         * (flow_columns - first_active + 1))::int)] END
            WHERE start_date IS NOT NULL OR (realign AND scheduled);
        ELSIF EXISTS (SELECT 1 FROM demo_names_task WHERE NOT scheduled) THEN
            RAISE NOTICE 'Demo workspace names: task schedules kept because the board has no stage before its done column.';
        END IF;

        UPDATE "Assignments" x
        SET "Name" = t.name, "Description" = t.description,
            "StartDate" = COALESCE(t.start_date, x."StartDate"),
            "EndDate" = COALESCE(t.end_date, x."EndDate"),
            "WorkflowId" = COALESCE(t.workflow_id, x."WorkflowId")
        FROM demo_names_task t
        WHERE t.id = x."Id"
          AND (x."Name", x."Description", x."StartDate", x."EndDate", x."WorkflowId") IS DISTINCT FROM
              (t.name, t.description, COALESCE(t.start_date, x."StartDate"), COALESCE(t.end_date, x."EndDate"),
               COALESCE(t.workflow_id, x."WorkflowId"));
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Assignments=%s', changed);

        -- Time entries: a work-log line matching the task; newly scheduled tasks also get their entries
        -- dated inside the worked window.
        CREATE TEMP TABLE demo_names_entry (id uuid PRIMARY KEY, description text, keep_date timestamptz);
        INSERT INTO demo_names_entry
        SELECT e.id, format(c.val, t.defect, t.subject) || '.',
               CASE WHEN t.start_date IS NULL THEN e.keep_date
                    WHEN least(t.end_date, now()) <= t.start_date THEN t.start_date
                    ELSE least(greatest(
                             date_trunc('day', t.start_date + (least(t.end_date, now()) - t.start_date) * ((e.q + 1)::float8 / (e.c + 1)), 'UTC')
                                 + (9 + abs(hashtext(e.id::text)::bigint) % 8) * interval '1 hour',
                             t.start_date), least(t.end_date, now())) END
        FROM (SELECT "Id" AS id, "AssignmentId" AS task_id, "KeepDate" AS keep_date,
                     row_number() OVER (PARTITION BY "AssignmentId" ORDER BY "Id") - 1 AS q,
                     count(*) OVER (PARTITION BY "AssignmentId") AS c
              FROM "Appointments"
              WHERE "Description" IS NULL OR btrim("Description") = '' OR "Description" ~ hacker_phrase OR "Description" LIKE ANY (entry_patterns)) e
        JOIN demo_names_task t ON t.id = e.task_id
        JOIN demo_names_catalog c ON c.kind = 'entry' AND c.grp = t.role AND c.idx = e.q % 8;
        ANALYZE demo_names_entry;

        UPDATE "Appointments" x SET "Description" = e.description, "KeepDate" = e.keep_date
        FROM demo_names_entry e
        WHERE e.id = x."Id" AND (x."Description", x."KeepDate") IS DISTINCT FROM (e.description, e.keep_date);
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Appointments=%s', changed);

        -- Blocker notes repeat the impediment with a follow-up.
        WITH noted AS (
            SELECT x."Id", format(c.val, i."Name") AS description
            FROM (SELECT "Id", "ImpedimentId", row_number() OVER (ORDER BY "Id") - 1 AS n
                  FROM "AssignmentImpediments"
                  WHERE "Description" IS NULL OR btrim("Description") = '' OR "Description" ~ hacker_phrase OR "Description" LIKE ANY (note_patterns)) x
            JOIN "Impediments" i ON i."Id" = x."ImpedimentId"
            JOIN demo_names_catalog c ON c.kind = 'note' AND c.idx = x.n % 4)
        UPDATE "AssignmentImpediments" t SET "Description" = noted.description
        FROM noted WHERE noted."Id" = t."Id" AND t."Description" IS DISTINCT FROM noted.description;
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', AssignmentImpediments=%s', changed);

        -- Logins: first.last at the domain of the user's first organization (reserved .example TLD), for
        -- generated users only: learner-NNNNNN logins or the password hash the importer shares among all
        -- its fake users (people's salted hashes are unique).
        CREATE TEMP TABLE demo_names_user (id uuid PRIMARY KEY, local_part text, domain text, login text);
        INSERT INTO demo_names_user (id, local_part, domain)
        SELECT u."Id",
               COALESCE(NULLIF(regexp_replace(btrim(regexp_replace(lower(u."Name"), '[^a-z ]', '', 'g')), ' +', '.', 'g'), ''), 'member'),
               COALESCE((SELECT NULLIF(btrim(regexp_replace(lower(o."Name"), '[^a-z0-9]+', '-', 'g'), '-'), '')
                         FROM "UserProjects" up
                         JOIN "Projects" p ON p."Id" = up."ProjectId"
                         JOIN "Organizations" o ON o."Id" = p."OrganizationId"
                         WHERE up."UserId" = u."Id"
                         ORDER BY up."Active" DESC, up."Id" LIMIT 1), 'cpnucleo') || '.example'
        FROM "Users" u
        WHERE lower(btrim(u."Login")) <> demo_login
          AND (u."Login" ~ learner_login OR (u."Password", u."Salt") IN (
                  SELECT "Password", "Salt" FROM "Users" GROUP BY "Password", "Salt" HAVING count(*) >= shared_hash_minimum));
        CREATE TEMP TABLE demo_names_taken (login text PRIMARY KEY);
        INSERT INTO demo_names_taken
        SELECT DISTINCT lower(btrim(u."Login")) FROM "Users" u
        WHERE NOT EXISTS (SELECT 1 FROM demo_names_user g WHERE g.id = u."Id");
        ANALYZE demo_names_user;
        ANALYZE demo_names_taken;
        UPDATE demo_names_user g
        SET login = CASE WHEN c.rn = 1 AND t.login IS NULL
                         THEN c.local_part || chr(64) || c.domain
                         ELSE c.local_part || '.' || substr(md5(c.id::text), 1, 6) || chr(64) || c.domain END
        FROM (SELECT id, local_part, domain, row_number() OVER (PARTITION BY local_part, domain ORDER BY id) AS rn FROM demo_names_user) c
        LEFT JOIN demo_names_taken t ON t.login = c.local_part || chr(64) || c.domain
        WHERE c.id = g.id;
        -- Two phases: the login trigger checks uniqueness row by row, so logins swapping between
        -- generated users first move to placeholders no one else can hold.
        UPDATE "Users" t SET "Login" = 'renaming-' || t."Id" FROM demo_names_user g
        WHERE g.id = t."Id" AND t."Login" IS DISTINCT FROM g.login;
        GET DIAGNOSTICS changed = ROW_COUNT;
        UPDATE "Users" t SET "Login" = g.login FROM demo_names_user g
        WHERE g.id = t."Id" AND t."Login" = 'renaming-' || t."Id";
        summary := summary || format(', Users=%s', changed);

        RAISE NOTICE 'Demo workspace names: board columns [%], done column [%], type wording [%]', COALESCE(board, ''), COALESCE(done_name, ''),
            COALESCE((SELECT string_agg(name || '=' || (ARRAY['feature', 'bug', 'chore'])[role + 1], ', ' ORDER BY name) FROM demo_names_type), '');
        DROP TABLE pg_temp.demo_names_catalog, pg_temp.demo_names_org, pg_temp.demo_names_project, pg_temp.demo_names_type,
            pg_temp.demo_names_impediment, pg_temp.demo_names_task, pg_temp.demo_names_entry, pg_temp.demo_names_user,
            pg_temp.demo_names_taken;
        RAISE NOTICE 'Demo workspace names: %', summary;
    END
    $demo_workspace_names$;

    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    CREATE INDEX "IX_Organizations_Name_Trgm" ON "Organizations" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    CREATE INDEX "IX_Organizations_Description_Trgm" ON "Organizations" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    CREATE INDEX "IX_Projects_Name_Trgm" ON "Projects" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    CREATE INDEX "IX_Workflows_Name_Trgm" ON "Workflows" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    CREATE INDEX "IX_AssignmentTypes_Name_Trgm" ON "AssignmentTypes" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    CREATE INDEX "IX_Impediments_Name_Trgm" ON "Impediments" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    CREATE INDEX "IX_Users_Name_Trgm" ON "Users" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    CREATE INDEX "IX_Users_Login_Trgm" ON "Users" USING gin ("Login" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    CREATE INDEX "IX_Assignments_Name_Trgm" ON "Assignments" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    CREATE INDEX "IX_Assignments_Description_Trgm" ON "Assignments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    CREATE INDEX "IX_Appointments_Description_Trgm" ON "Appointments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    CREATE INDEX "IX_AssignmentImpediments_Description_Trgm" ON "AssignmentImpediments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000100_DemoWorkspaceNames') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261008000100_DemoWorkspaceNames', '11.0.1');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    DROP INDEX "IX_Organizations_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    DROP INDEX "IX_Organizations_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    DROP INDEX "IX_Projects_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    DROP INDEX "IX_Workflows_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    DROP INDEX "IX_AssignmentTypes_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    DROP INDEX "IX_Impediments_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    DROP INDEX "IX_Users_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    DROP INDEX "IX_Users_Login_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    DROP INDEX "IX_Assignments_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    DROP INDEX "IX_Assignments_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    DROP INDEX "IX_Appointments_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    DROP INDEX "IX_AssignmentImpediments_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    -- Rewrites the Bogus-generated demo dataset into a coherent project workspace: industry companies,
    -- their products and initiatives, feature/bug/chore tasks with matching time entries and blocker
    -- notes, readable logins, and task schedules whose board column follows their dates.
    --
    -- Generated rows are recognised by their text: Bogus Hacker names ("monitor transmitting back-end",
    -- in any letter case and spacing, even with words appended), Hacker.Phrase and blank legacy
    -- descriptions, "learner-NNNNNN" logins, the one password hash the importer gives every fake user,
    -- and this script's own catalog names and sentence templates. Its own
    -- output is recomputed deterministically, so a newer version (or a run that sees more of the dataset)
    -- converges every generated row and a repeated run changes nothing. Rows people created, the demo
    -- account, Ids, relations, Active, DeletedAt, CreatedAt and UpdatedAt are never changed; board
    -- columns and assignment types keep any name that isn't generated. Schedules are only set for tasks
    -- that don't have one yet, and their column follows the active board columns in order.
    --
    -- One statement, so it is atomic with or without an explicit transaction. It runs at the end of
    -- FakeDataCsvImporter, through the DemoWorkspaceNames data migrations, as the legacy compose.yaml
    -- init script, and by hand through scripts/apply-demo-workspace-names.sh. Keep
    -- docker-entrypoint-initdb.d/004-demo-workspace-names.sql identical to this file.
    DO $demo_workspace_names$
    DECLARE
        hacker_name constant text := '^(alarm|application|array|bandwidth|bus|capacitor|card|circuit|driver|feed|firewall|hard drive|interface|matrix|microchip|monitor|panel|pixel|port|program|protocol|sensor|system|transmitter) (backing up|bypassing|calculating|compressing|connecting|copying|generating|hacking|indexing|navigating|overriding|parsing|programming|quantifying|synthesizing|transmitting) (1080p|auxiliary|back-end|bluetooth|cross-platform|digital|haptic|mobile|multi-byte|neural|online|open-source|optical|primary|redundant|solid state|virtual|wireless)( .+)?$';
        hacker_phrase constant text := '^(If we |We need to |Try to |You can''t |Use the |The |I''ll |[a-z]+ing (up )?the ).*!$';
        -- LIKE patterns for this script's own task descriptions (plain matching keeps the scan cheap).
        task_patterns constant text[] := ARRAY[
            'Deliver % in %. Done when it is covered by tests, reviewed and demoed to the product owner.',
            'Users of % report % in %. Reproduce it on staging, fix the root cause and add a regression test.',
            'Maintenance on % for %. No user-facing change expected; keep the build green.'];
        learner_login constant text := '^learner-[0-9]+$';
        demo_login constant text := 'demo@cpnucleo.local';
        shared_hash_minimum constant int := 50;
        stem_count constant int := 60;
        industry_count constant int := 14;
        systems_per_industry constant int := 12;
        initiative_count constant int := 32;
        verbs_per_role constant int := 12;
        features_per_project constant int := 40;
        workflow_names constant text[] := ARRAY['Backlog', 'To Do', 'In Progress', 'In Review', 'Testing', 'Done'];
        type_names constant text[] := ARRAY['Feature', 'Bug', 'Chore', 'Spike', 'Support', 'Research'];
        entry_patterns text[];
        note_patterns text[];
        blocked_column constant text := '(block|on hold|hold|waiting|imped|parked|stuck|bloque|aguard|espera)';
        done_column constant text := '(done|closed|complete|shipped|resolved|finished|released|deployed|conclu|feito|pronto|entregue)';
        flow_ids uuid[];
        flow_columns int;
        done_id uuid;
        done_name text;
        first_active int;
        realign boolean;
        overflow bigint;
        changed bigint;
        summary text := '';
        board text;
    BEGIN
        IF to_regclass('public."Assignments"') IS NULL OR to_regclass('public."Users"') IS NULL THEN
            RAISE NOTICE 'Demo workspace names skipped: the Cpnucleo schema does not exist.';
            RETURN;
        END IF;

        -- Catalogs: (kind, group, index, value, detail).
        CREATE TEMP TABLE demo_names_catalog (kind text, grp int, idx int, val text, detail text);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'stem', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Northwind', 'Blue Harbor', 'Cedar Ridge', 'Atlas', 'Lumen', 'Brightwave', 'Ironbridge', 'Silver Pine', 'Redwood', 'Clearpath',
            'Summit', 'Harborview', 'Oakline', 'Polaris', 'Riverstone', 'Greenfield', 'Skyline', 'Bluefin', 'Copperleaf', 'Evergreen',
            'Maple Street', 'Highland', 'Starling', 'Westgate', 'Granite Peak', 'Sunfield', 'Driftwood', 'Pinecrest', 'Meridian', 'Lakeshore',
            'Falcon', 'Horizon', 'Keystone', 'Larkspur', 'Moonstone', 'Nimbus', 'Orchard', 'Pioneer', 'Quarry Lane', 'Rosewood',
            'Sterling', 'Tidewater', 'Unity', 'Vantage', 'Willow Creek', 'Zenith', 'Amberly', 'Bayside', 'Crescent', 'Dovetail',
            'Elmstead', 'Foxglove', 'Goldcrest', 'Hollowbrook', 'Indigo', 'Juniper', 'Kestrel', 'Lighthouse', 'Mosaic', 'Northstar'
        ]) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'city', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Lisbon', 'Porto', 'São Paulo', 'Curitiba', 'Austin', 'Denver', 'Toronto', 'Dublin',
            'Berlin', 'Amsterdam', 'Madrid', 'Lyon', 'Kraków', 'Cape Town', 'Singapore', 'Sydney'
        ]) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val, detail) VALUES
            ('industry', 0, 0, 'Logistics', 'Freight and last-mile delivery operator'),
            ('industry', 0, 1, 'Health', 'Network of outpatient clinics'),
            ('industry', 0, 2, 'Bank', 'Regional retail bank'),
            ('industry', 0, 3, 'Retail', 'Omnichannel retail chain'),
            ('industry', 0, 4, 'Labs', 'Product design and software studio'),
            ('industry', 0, 5, 'Energy', 'Renewable energy provider'),
            ('industry', 0, 6, 'Insurance', 'Home and auto insurer'),
            ('industry', 0, 7, 'Media', 'Digital publishing group'),
            ('industry', 0, 8, 'Education', 'Online learning platform'),
            ('industry', 0, 9, 'Manufacturing', 'Industrial parts manufacturer'),
            ('industry', 0, 10, 'Travel', 'Travel booking agency'),
            ('industry', 0, 11, 'Foods', 'Food distribution company'),
            ('industry', 0, 12, 'Telecom', 'Broadband and mobile carrier'),
            ('industry', 0, 13, 'Software', 'B2B SaaS company');

        -- Products per industry (disjoint, so project names are unique across industries).
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'system', s.grp, u.ordinality - 1, u.val
        FROM (VALUES
            (0, ARRAY['Shipment Tracking', 'Route Planner', 'Warehouse Scanner App', 'Fleet Dashboard', 'Carrier Portal', 'Dock Scheduling', 'Freight Quotes', 'Customs Filing', 'Proof of Delivery', 'Returns Hub', 'Load Optimizer', 'Driver App']),
            (1, ARRAY['Patient Records', 'Appointment Scheduling', 'Telehealth', 'Lab Results', 'Prescription Refills', 'Patient Portal', 'Clinic Billing', 'Care Plans', 'Nurse Rostering', 'Insurance Verification', 'Vaccination Registry', 'Referral Management']),
            (2, ARRAY['Mobile Banking', 'Loan Origination', 'Card Management', 'Fraud Monitoring', 'Open Banking API', 'Branch Booking', 'KYC Onboarding', 'Statement Archive', 'Savings Goals', 'Wire Transfers', 'Credit Scoring', 'ATM Locator']),
            (3, ARRAY['Online Store', 'Checkout', 'Loyalty Program', 'Store Inventory', 'Click and Collect', 'Product Catalog', 'Gift Cards', 'Price Labels', 'Returns Portal', 'Customer Reviews', 'Promotions Engine', 'Point of Sale']),
            (4, ARRAY['Design System', 'Prototype Studio', 'Client Portal', 'Time Tracking', 'Asset Library', 'Feedback Board', 'Proposal Builder', 'Usability Lab', 'Component Docs', 'Sprint Reports', 'Brand Guidelines', 'Mockup Reviews']),
            (5, ARRAY['Smart Meter Portal', 'Outage Map', 'Solar Monitoring', 'Field Crew App', 'Grid Analytics', 'Tariff Calculator', 'EV Charging', 'Meter Reading', 'Energy Insights', 'Asset Maintenance', 'Demand Response', 'Billing Statements']),
            (6, ARRAY['Claims Processing', 'Policy Admin', 'Quote Engine', 'Agent Portal', 'Underwriting Rules', 'Renewals', 'Broker API', 'Customer Self-Service', 'Fraud Screening', 'Document Vault', 'Premium Billing', 'Roadside Assistance']),
            (7, ARRAY['Publishing CMS', 'Paywall', 'Newsletter', 'Video Player', 'Podcast Feed', 'Ad Manager', 'Comments', 'Editorial Calendar', 'Photo Archive', 'Live Blog', 'Recommendations', 'Audience Analytics']),
            (8, ARRAY['Course Catalog', 'Learning Portal', 'Gradebook', 'Enrollment', 'Virtual Classroom', 'Quiz Engine', 'Certificates', 'Tutor Matching', 'Student Records', 'Assignment Submissions', 'Discussion Forums', 'Attendance Tracker']),
            (9, ARRAY['Production Planning', 'Quality Control', 'Machine Monitoring', 'Supplier Portal', 'Bill of Materials', 'Maintenance Scheduler', 'Shop Floor App', 'Inventory Control', 'Safety Reporting', 'Batch Tracking', 'Shift Handover', 'Purchase Orders']),
            (10, ARRAY['Booking Engine', 'Itinerary App', 'Hotel Search', 'Flight Status', 'Loyalty Miles', 'Travel Insurance', 'Car Rental', 'Group Bookings', 'Visa Assistant', 'Trip Reviews', 'Fare Alerts', 'Concierge Chat']),
            (11, ARRAY['Order Management', 'Delivery Tracker', 'Menu Builder', 'Supplier Orders', 'Cold Chain Monitor', 'Recipe Costing', 'Wholesale Portal', 'Route Dispatch', 'Allergen Labels', 'Stock Forecast', 'Restaurant App', 'Invoice Matching']),
            (12, ARRAY['Customer Portal', 'Plan Selector', 'Network Status', 'SIM Activation', 'Billing Platform', 'Number Porting', 'Field Installation', 'Roaming', 'Usage Dashboard', 'Support Desk', 'Device Shop', 'Fiber Coverage Map']),
            (13, ARRAY['Admin Console', 'Subscription Billing', 'Public API', 'Developer Portal', 'Onboarding Flow', 'Usage Analytics', 'Single Sign-On', 'Audit Logging', 'Feature Flags', 'Status Page', 'Help Center', 'Integrations Hub'])
        ) AS s(grp, vals)
        CROSS JOIN LATERAL unnest(s.vals) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'initiative', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Redesign', 'Cloud Migration', 'v2 Launch', 'Modernization', 'Performance Overhaul', 'Accessibility Audit', 'MVP', 'Localization',
            'Security Hardening', 'Integration', 'Rollout', 'Refactor', 'Mobile Support', 'Self-Service', 'Automation', 'Data Cleanup',
            'Observability', 'Cost Reduction', 'Pilot', 'Replatform', 'Compliance Update', 'Onboarding Revamp', 'API Upgrade', 'Beta',
            'Offline Mode', 'Reliability Sprint', 'Analytics', 'Consolidation', 'Multi-Region', 'UX Polish', 'Go-Live', 'Phase 2'
        ]) WITH ORDINALITY AS u(val);

        -- Task subjects: 24 per industry (indexes 0-23) plus 16 shared ones (indexes 24-39).
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'feature', s.grp, u.ordinality - 1, u.val
        FROM (VALUES
            (0, ARRAY['shipment labels', 'delivery windows', 'route optimization', 'barcode scanning', 'proof-of-delivery photos', 'carrier rates', 'pallet tracking', 'customs forms', 'dock appointments', 'driver check-in', 'ETA notifications', 'returns intake', 'fuel reports', 'load manifests', 'geofence alerts', 'damage claims',
                 'cold storage alerts', 'delivery signatures', 'shipment splitting', 'warehouse slots', 'pickup requests', 'carrier scorecards', 'cross-dock transfers', 'delivery exceptions']),
            (1, ARRAY['appointment reminders', 'lab result sharing', 'consent forms', 'prescription renewals', 'visit summaries', 'insurance cards', 'triage questionnaire', 'provider calendar', 'patient messaging', 'allergy list', 'discharge notes', 'video visits', 'copay estimates', 'care team view', 'waitlist', 'referral letters',
                 'patient intake', 'vital signs chart', 'immunization records', 'medication list', 'clinic hours', 'telehealth waiting room', 'lab orders', 'visit invoices']),
            (2, ARRAY['card freeze', 'transfer limits', 'loan calculator', 'statement download', 'KYC document upload', 'savings goals', 'recurring transfers', 'spending insights', 'PIN reset', 'overdraft alerts', 'beneficiary list', 'cheque deposit', 'credit limit requests', 'travel notices', 'account nicknames', 'interest summary',
                 'direct debits', 'foreign exchange rates', 'joint accounts', 'mortgage applications', 'card disputes', 'standing orders', 'tax certificates', 'push payment alerts']),
            (3, ARRAY['coupon codes', 'wish lists', 'product reviews', 'size guide', 'gift card balance', 'store pickup', 'stock alerts', 'abandoned cart emails', 'price matching', 'bundle offers', 'loyalty points', 'receipt lookup', 'product comparison', 'back-in-stock alerts', 'shelf labels', 'order tracking',
                 'gift wrapping', 'delivery slots', 'store locator', 'product filters', 'flash sales', 'return labels', 'pickup lockers', 'price drop alerts']),
            (4, ARRAY['design tokens', 'component previews', 'client approvals', 'feedback pins', 'asset tagging', 'version history', 'proposal templates', 'usability notes', 'color contrast checks', 'icon set', 'handoff specs', 'sprint summary', 'Figma import', 'review comments', 'style guide pages', 'prototype links',
                 'moodboards', 'client invoices', 'project timelines', 'retainer hours', 'design QA checklist', 'user interview notes', 'animation specs', 'case study pages']),
            (5, ARRAY['meter readings', 'outage reports', 'solar yield charts', 'tariff comparison', 'EV charger booking', 'usage alerts', 'payment plans', 'crew dispatch', 'asset inspections', 'peak hour pricing', 'carbon savings', 'maintenance tickets', 'moving home flow', 'smart thermostat link', 'energy tips', 'budget billing',
                 'direct debit setup', 'meter exchange booking', 'feed-in tariffs', 'battery storage view', 'home energy audit', 'green energy certificates', 'outage compensation', 'tariff switching']),
            (6, ARRAY['claim photos', 'quote comparison', 'policy documents', 'renewal reminders', 'premium installments', 'accident reports', 'coverage summary', 'beneficiary changes', 'underwriting notes', 'broker commissions', 'roadside requests', 'no-claims bonus', 'deductible options', 'adjuster scheduling', 'risk questionnaire', 'proof of insurance',
                 'pet cover', 'home inventory', 'claim status tracker', 'policy cancellation', 'multi-car discount', 'windscreen claims', 'travel cover', 'payment reminders']),
            (7, ARRAY['article drafts', 'paywall meter', 'newsletter signup', 'video captions', 'podcast chapters', 'ad slots', 'comment moderation', 'editorial calendar', 'photo credits', 'live updates', 'related articles', 'reading time', 'author pages', 'breaking news alerts', 'subscription offers', 'content tags',
                 'push alerts', 'print edition', 'video playlists', 'reader polls', 'corrections log', 'embargo dates', 'syndication feed', 'podcast transcripts']),
            (8, ARRAY['course enrollment', 'quiz timer', 'certificate download', 'grade export', 'lesson bookmarks', 'discussion threads', 'assignment uploads', 'attendance check-in', 'tutor booking', 'progress tracker', 'video lessons', 'rubric scoring', 'class roster', 'deadline reminders', 'plagiarism check', 'learning paths',
                 'parent portal', 'exam timetable', 'course reviews', 'scholarship applications', 'lesson notes', 'peer review', 'office hours', 'transcript requests']),
            (9, ARRAY['work orders', 'defect reports', 'machine alerts', 'batch traceability', 'supplier quotes', 'BOM revisions', 'preventive maintenance', 'shift notes', 'safety incidents', 'spare parts', 'scrap tracking', 'line efficiency', 'purchase approvals', 'calibration logs', 'material requests', 'label printing',
                 'tool tracking', 'production schedule', 'downtime reasons', 'quality audits', 'inbound inspections', 'packing lists', 'energy usage', 'operator training']),
            (10, ARRAY['seat selection', 'fare alerts', 'itinerary sharing', 'hotel filters', 'flight status updates', 'miles balance', 'booking changes', 'travel insurance add-on', 'car rental extras', 'group invoices', 'visa checklist', 'trip reviews', 'boarding passes', 'baggage add-on', 'cancellation refunds', 'destination guides',
                 'price calendar', 'loyalty upgrades', 'check-in reminders', 'multi-city search', 'refund vouchers', 'hotel reviews', 'airport transfers', 'travel documents']),
            (11, ARRAY['menu items', 'delivery slots', 'allergen labels', 'recipe costs', 'supplier orders', 'temperature alerts', 'wholesale pricing', 'standing orders', 'substitutions', 'stock forecast', 'driver routes', 'invoice matching', 'expiry tracking', 'nutrition facts', 'order cut-off times', 'credit notes',
                 'pallet returns', 'price lists', 'batch recalls', 'delivery notes', 'customer catalogs', 'minimum order rules', 'supplier certificates', 'waste reports']),
            (12, ARRAY['plan upgrades', 'data usage alerts', 'SIM activation', 'number porting', 'roaming packs', 'bill breakdown', 'outage notices', 'installation booking', 'device financing', 'coverage checker', 'eSIM download', 'family plans', 'top-ups', 'contract renewal', 'speed test', 'router setup',
                 'SIM swap', 'international calling', 'parental controls', 'bill disputes', 'loyalty discounts', '5G upgrade', 'home moves', 'voicemail settings']),
            (13, ARRAY['API keys', 'webhooks', 'SSO login', 'audit trail', 'feature flags', 'usage limits', 'team invitations', 'role management', 'billing plans', 'rate limiting', 'status page', 'data export', 'onboarding checklist', 'integration marketplace', 'two-factor login', 'sandbox accounts',
                 'SCIM provisioning', 'usage invoices', 'API changelog', 'workspace settings', 'trial extensions', 'IP allowlist', 'export scheduling', 'notification preferences'])
        ) AS s(grp, vals)
        CROSS JOIN LATERAL unnest(s.vals) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'feature', -1, 23 + ordinality, val FROM unnest(ARRAY[
            'CSV export', 'password reset', 'email notifications', 'saved filters', 'bulk edit', 'dark mode', 'activity feed', 'dashboard widgets',
            'profile settings', 'search suggestions', 'file uploads', 'language picker', 'session timeout', 'accessibility labels', 'keyboard shortcuts', 'PDF reports'
        ]) WITH ORDINALITY AS u(val);

        -- Task wording per role: 0 feature, 1 bug (val = title defect, detail = report wording), 2 chore.
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'verb', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Add', 'Build', 'Implement', 'Design', 'Enable', 'Support', 'Introduce', 'Prototype', 'Ship', 'Extend', 'Improve', 'Redesign'
        ]) WITH ORDINALITY AS u(val);
        INSERT INTO demo_names_catalog (kind, grp, idx, val, detail) VALUES
            ('verb', 1, 0, 'crash', 'crashes'), ('verb', 1, 1, 'wrong totals', 'wrong totals'),
            ('verb', 1, 2, 'timeout', 'timeouts'), ('verb', 1, 3, 'broken layout', 'a broken layout'),
            ('verb', 1, 4, 'duplicate entries', 'duplicate entries'), ('verb', 1, 5, 'missing translations', 'missing translations'),
            ('verb', 1, 6, 'slow loading', 'slow loading'), ('verb', 1, 7, 'validation error', 'validation errors'),
            ('verb', 1, 8, 'broken link', 'broken links'), ('verb', 1, 9, 'race condition', 'intermittent failures'),
            ('verb', 1, 10, 'memory leak', 'growing memory use'), ('verb', 1, 11, 'wrong sorting', 'wrong sorting');
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'verb', 2, ordinality - 1, val FROM unnest(ARRAY[
            'Upgrade dependencies of', 'Add unit tests for', 'Refactor', 'Document', 'Add monitoring to', 'Clean up logs in',
            'Remove dead code from', 'Add CI checks for', 'Improve error handling in', 'Review permissions of', 'Add metrics to', 'Archive old data from'
        ]) WITH ORDINALITY AS u(val);

        -- Time-entry lines per role; %1$s is the defect, %2$s the subject.
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'entry', s.grp, u.ordinality - 1, u.val
        FROM (VALUES
            (0, ARRAY['Implemented the main flow for %2$s', 'Wrote unit tests for %2$s', 'Addressed review comments on %2$s', 'Paired on %2$s edge cases',
                      'Updated the API contract for %2$s', 'Demoed %2$s to the product owner', 'Refined the %2$s UI copy', 'Opened the pull request for %2$s']),
            (1, ARRAY['Reproduced the %1$s in %2$s on staging', 'Investigated logs and traces for the %1$s', 'Found the root cause of the %1$s in %2$s', 'Implemented the fix for the %1$s',
                      'Added a regression test for %2$s', 'Verified the %2$s fix in QA', 'Discussed the %1$s impact with support', 'Deployed the %2$s hotfix']),
            (2, ARRAY['Updated %2$s dependencies and ran the test suite', 'Cleaned up %2$s configuration', 'Reviewed CI failures in %2$s', 'Wrote documentation for %2$s',
                      'Removed unused code from %2$s', 'Tuned %2$s dashboards and alerts', 'Reviewed %2$s access rules', 'Planned follow-up work for %2$s'])
        ) AS s(grp, vals)
        CROSS JOIN LATERAL unnest(s.vals) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'blocker', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Waiting on design sign-off for %s', 'Waiting on security review of %s', 'Missing production access for %s', 'Unclear acceptance criteria for %s',
            'Third-party API outage affecting %s', 'Staging environment down for %s', 'Pending legal approval for %s', 'Flaky end-to-end tests in %s',
            'Blocked by upstream release of %s', 'Key reviewer unavailable for %s'
        ]) WITH ORDINALITY AS u(val);
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'area', 0, ordinality - 1, val FROM unnest(ARRAY[
            'payments', 'authentication', 'reporting', 'search', 'notifications', 'checkout',
            'onboarding', 'data import', 'the mobile release', 'the API gateway', 'billing', 'analytics'
        ]) WITH ORDINALITY AS u(val);
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'note', 0, ordinality - 1, val FROM unnest(ARRAY[
            '%s. Raised in stand-up; an owner is following up.', '%s. Escalated to the project lead.',
            '%s. Work continues on other tasks meanwhile.', '%s. Revisit at the next planning session.'
        ]) WITH ORDINALITY AS u(val);

        ANALYZE demo_names_catalog;

        -- LIKE patterns for this script's own time entries and blocker notes (the templates contain no % or _).
        SELECT array_agg(replace(replace(val, '%1$s', '%'), '%2$s', '%') || '.') INTO entry_patterns FROM demo_names_catalog WHERE kind = 'entry';
        SELECT array_agg(replace(val, '%s', '%')) INTO note_patterns FROM demo_names_catalog WHERE kind = 'note';

        -- Organizations: brand stem x industry, a bijection for up to 840 generated rows.
        CREATE TEMP TABLE demo_names_org (id uuid PRIMARY KEY, generated boolean, industry int, name text, description text);
        INSERT INTO demo_names_org (id, generated)
        SELECT o."Id", regexp_replace(lower(btrim(o."Name")), '\s+', ' ', 'g') ~ hacker_name OR EXISTS (
                   SELECT 1 FROM demo_names_catalog s JOIN demo_names_catalog i ON i.kind = 'industry'
                   WHERE s.kind = 'stem' AND o."Name" = s.val || ' ' || i.val AND o."Description" LIKE i.detail || ' based in %.')
        FROM "Organizations" o;
        SELECT count(*) INTO overflow FROM demo_names_org WHERE generated;
        IF overflow > stem_count * industry_count THEN
            RAISE EXCEPTION 'Demo workspace names: % generated organizations exceed the % available names.', overflow, stem_count * industry_count;
        END IF;
        UPDATE demo_names_org m
        SET industry = (g.n / stem_count + g.n % stem_count) % industry_count,
            name = s.val || ' ' || i.val,
            description = i.detail || ' based in ' || c.val || '.'
        FROM (SELECT id, row_number() OVER (ORDER BY id) - 1 AS n FROM demo_names_org WHERE generated) g
        JOIN demo_names_catalog s ON s.kind = 'stem' AND s.idx = g.n % stem_count
        JOIN demo_names_catalog i ON i.kind = 'industry' AND i.idx = (g.n / stem_count + g.n % stem_count) % industry_count
        JOIN demo_names_catalog c ON c.kind = 'city' AND c.idx = g.n % 16
        WHERE g.id = m.id;
        UPDATE demo_names_org SET industry = abs(hashtext(id::text)::bigint) % industry_count WHERE NOT generated;
        ANALYZE demo_names_org;

        UPDATE "Organizations" t SET "Name" = m.name, "Description" = m.description
        FROM demo_names_org m
        WHERE m.id = t."Id" AND m.generated AND (t."Name", t."Description") IS DISTINCT FROM (m.name, m.description);
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format('Organizations=%s', changed);

        -- Projects: an industry product x initiative, unique within and across industries (the stride 7
        -- is coprime with 32, so each product gets distinct initiatives).
        CREATE TEMP TABLE demo_names_project (id uuid PRIMARY KEY, generated boolean, industry int, name text);
        INSERT INTO demo_names_project (id, generated, industry, name)
        SELECT p."Id",
               regexp_replace(lower(btrim(p."Name")), '\s+', ' ', 'g') ~ hacker_name OR p."Name" IN (
                   SELECT s.val || ' ' || i.val FROM demo_names_catalog s JOIN demo_names_catalog i ON i.kind = 'initiative' WHERE s.kind = 'system'),
               o.industry, p."Name"
        FROM "Projects" p JOIN demo_names_org o ON o.id = p."OrganizationId";
        SELECT count(*) INTO overflow FROM (
            SELECT industry FROM demo_names_project WHERE generated GROUP BY industry HAVING count(*) > systems_per_industry * initiative_count) x;
        IF overflow > 0 THEN
            RAISE EXCEPTION 'Demo workspace names: generated projects exceed the % names available per industry.', systems_per_industry * initiative_count;
        END IF;
        UPDATE demo_names_project m SET name = s.val || ' ' || i.val
        FROM (SELECT id, industry, row_number() OVER (PARTITION BY industry ORDER BY id) - 1 AS j FROM demo_names_project WHERE generated) g
        JOIN demo_names_catalog s ON s.kind = 'system' AND s.grp = g.industry AND s.idx = g.j % systems_per_industry
        JOIN demo_names_catalog i ON i.kind = 'initiative'
            AND i.idx = ((g.j / systems_per_industry) * 7 + (g.j % systems_per_industry) * 5 + g.industry * 3) % initiative_count
        WHERE g.id = m.id;
        ANALYZE demo_names_project;

        UPDATE "Projects" t SET "Name" = m.name FROM demo_names_project m
        WHERE m.id = t."Id" AND m.generated AND t."Name" IS DISTINCT FROM m.name;
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Projects=%s', changed);

        -- Generated workflows become the board columns in their order (legacy datasets number them from
        -- 2062); columns with any other name are kept.
        WITH ranked AS (
            SELECT "Id", row_number() OVER (ORDER BY "Order", "Id")::int AS position
            FROM "Workflows" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name)
        UPDATE "Workflows" t
        SET "Name" = CASE WHEN ranked.position <= cardinality(workflow_names) THEN workflow_names[ranked.position] ELSE 'Stage ' || ranked.position END
        FROM ranked WHERE ranked."Id" = t."Id";
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Workflows=%s', changed);

        -- Generated assignment types become Feature, Bug and Chore. Every type's name picks the task
        -- wording: bug-like names get bug reports, chore-like names maintenance, the rest (Feature, Story,
        -- Task...) features.
        SELECT count(*) INTO overflow FROM "AssignmentTypes" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name;
        IF overflow > cardinality(type_names) THEN
            RAISE EXCEPTION 'Demo workspace names: % generated assignment types exceed the % available names.', overflow, cardinality(type_names);
        END IF;
        WITH named AS (
            SELECT "Id", type_names[row_number() OVER (ORDER BY "Id")::int] AS name
            FROM "AssignmentTypes" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name)
        UPDATE "AssignmentTypes" t SET "Name" = named.name FROM named WHERE named."Id" = t."Id";
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', AssignmentTypes=%s', changed);
        CREATE TEMP TABLE demo_names_type (id uuid PRIMARY KEY, name text, role int);
        INSERT INTO demo_names_type
        SELECT "Id", "Name", CASE
            WHEN "Name" ~* '(bug|defect|fix|incident|issue|problem|erro|falha|defeito)' THEN 1
            WHEN "Name" ~* '(chore|maint|tech|debt|ops|support|refactor|manuten|suporte)' THEN 2
            ELSE 0 END
        FROM "AssignmentTypes";

        -- Impediments: blocker x area.
        CREATE TEMP TABLE demo_names_impediment (id uuid PRIMARY KEY, name text);
        INSERT INTO demo_names_impediment
        SELECT x."Id", format(b.val, a.val)
        FROM (SELECT "Id", row_number() OVER (ORDER BY "Id") - 1 AS n FROM "Impediments"
              WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name OR "Name" IN (
                  SELECT format(b.val, a.val) FROM demo_names_catalog b JOIN demo_names_catalog a ON a.kind = 'area' WHERE b.kind = 'blocker')) x
        JOIN demo_names_catalog b ON b.kind = 'blocker' AND b.idx = x.n % 10
        JOIN demo_names_catalog a ON a.kind = 'area' AND a.idx = (x.n / 10 + x.n % 10) % 12;
        SELECT count(*) INTO overflow FROM "Impediments" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name OR "Name" IN (
            SELECT format(b.val, a.val) FROM demo_names_catalog b JOIN demo_names_catalog a ON a.kind = 'area' WHERE b.kind = 'blocker');
        IF overflow > 120 THEN
            RAISE EXCEPTION 'Demo workspace names: % generated impediments exceed the 120 available names.', overflow;
        END IF;
        UPDATE "Impediments" t SET "Name" = m.name FROM demo_names_impediment m
        WHERE m.id = t."Id" AND t."Name" IS DISTINCT FROM m.name;
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Impediments=%s', changed);

        -- Tasks: wording by role; the subject comes from the project's industry or the shared pool.
        -- The stride 7 is coprime with 40, so names are unique within a project and type for up to 480 tasks.
        CREATE TEMP TABLE demo_names_task (
            id uuid PRIMARY KEY, project_id uuid, role int, hours int, has_entries boolean, scheduled boolean, k int, shift int,
            subject text, defect text, name text, description text,
            cur_start timestamptz, cur_end timestamptz, start_date timestamptz, end_date timestamptz, workflow_id uuid);
        INSERT INTO demo_names_task (id, project_id, role, hours, cur_start, cur_end, has_entries, scheduled, k, shift)
        SELECT x."Id", x."ProjectId", ty.role, x."AmountHours", x."StartDate", x."EndDate",
               EXISTS (SELECT 1 FROM "Appointments" e WHERE e."AssignmentId" = x."Id"),
               (x."StartDate" AT TIME ZONE 'UTC')::time = '09:00' AND (x."EndDate" AT TIME ZONE 'UTC')::time = '17:00',
               row_number() OVER (PARTITION BY x."ProjectId", x."AssignmentTypeId" ORDER BY x."Id") - 1,
               abs(hashtext(x."ProjectId"::text)::bigint) % features_per_project
        FROM "Assignments" x JOIN demo_names_type ty ON ty.id = x."AssignmentTypeId"
        WHERE regexp_replace(lower(btrim(x."Name")), '\s+', ' ', 'g') ~ hacker_name OR x."Description" LIKE ANY (task_patterns);
        SELECT count(*) INTO overflow FROM demo_names_task WHERE k >= verbs_per_role * features_per_project;
        IF overflow > 0 THEN
            RAISE EXCEPTION 'Demo workspace names: % generated tasks exceed the % names available per project and type.', overflow, verbs_per_role * features_per_project;
        END IF;
        UPDATE demo_names_task t
        SET subject = f.val, defect = v.val,
            name = CASE t.role WHEN 1 THEN 'Fix ' || v.val || ' in ' || f.val ELSE v.val || ' ' || f.val END,
            description = CASE t.role
                WHEN 0 THEN format('Deliver %s in %s. Done when it is covered by tests, reviewed and demoed to the product owner.', f.val, p.name)
                WHEN 1 THEN format('Users of %s report %s in %s. Reproduce it on staging, fix the root cause and add a regression test.', p.name, v.detail, f.val)
                ELSE format('Maintenance on %s for %s. No user-facing change expected; keep the build green.', f.val, p.name) END
        FROM demo_names_project p, demo_names_catalog v, demo_names_catalog f
        WHERE p.id = t.project_id
          AND v.kind = 'verb' AND v.grp = t.role AND v.idx = t.k % verbs_per_role
          AND f.kind = 'feature'
          AND f.idx = ((t.k / verbs_per_role) * 7 + (t.k % verbs_per_role) * 3 + t.shift) % features_per_project
          AND f.grp = CASE WHEN ((t.k / verbs_per_role) * 7 + (t.k % verbs_per_role) * 3 + t.shift) % features_per_project < 24 THEN p.industry ELSE -1 END;
        ANALYZE demo_names_task;

        -- The board: active columns in order. Blocked-style columns (blocked, on hold, waiting...) are
        -- not a stage; the done column is the last one named like done (else the last stage), and the
        -- columns before it are the stages a task passes through.
        SELECT string_agg("Name", ' | ' ORDER BY "Order", "Id") INTO board FROM "Workflows" WHERE "Active";
        SELECT "Id", "Name" INTO done_id, done_name FROM "Workflows"
        WHERE "Active" AND "Name" !~* blocked_column
        ORDER BY ("Name" ~* done_column) DESC, "Order" DESC, "Id" DESC LIMIT 1;
        SELECT array_agg(w."Id" ORDER BY w."Order", w."Id") INTO flow_ids
        FROM "Workflows" w JOIN "Workflows" d ON d."Id" = done_id
        WHERE w."Active" AND w."Name" !~* blocked_column AND (w."Order", w."Id") < (d."Order", d."Id");
        flow_columns := COALESCE(cardinality(flow_ids), 0);
        -- Set only by the DemoWorkspaceBoard migration: re-place already scheduled generated tasks once.
        realign := COALESCE(current_setting('cpnucleo.demo_realign_board', true), '') = 'on';

        -- Schedules for generated tasks that have none yet. Tasks with time entries are spread over the
        -- past 270 days (the latest still in flight), the others from 60 days ago to 90 days ahead; each
        -- is sized by its hours and put in the column its dates imply: the first stages before it
        -- starts, the later ones while it runs, the done column once it ends.
        IF flow_columns >= 1 THEN
            first_active := CASE WHEN flow_columns >= 4 THEN 3 WHEN flow_columns >= 2 THEN 2 ELSE 1 END;
            WITH placed AS (
                SELECT id, hours,
                       date_trunc('day', now(), 'UTC') + interval '9 hours'
                           + CASE WHEN has_entries THEN -270 ELSE -60 END * interval '1 day'
                           + floor((row_number() OVER (PARTITION BY project_id, has_entries ORDER BY id) - 1)
                                   * CASE WHEN has_entries THEN 267.0 ELSE 150.0 END
                                   / count(*) OVER (PARTITION BY project_id, has_entries)) * interval '1 day' AS start_date
                FROM demo_names_task WHERE NOT scheduled)
            UPDATE demo_names_task t
            SET start_date = placed.start_date,
                end_date = placed.start_date + (greatest(ceil(placed.hours / 4.0), 1) - 1) * interval '1 day' + interval '8 hours'
            FROM placed WHERE placed.id = t.id;
            UPDATE demo_names_task SET workflow_id = CASE
                WHEN COALESCE(end_date, cur_end) < now() THEN done_id
                WHEN COALESCE(start_date, cur_start) > now() + interval '30 days' THEN flow_ids[1]
                WHEN COALESCE(start_date, cur_start) > now() THEN flow_ids[CASE WHEN flow_columns >= 4 THEN 2 ELSE 1 END]
                ELSE flow_ids[least(flow_columns, first_active + floor(
                         extract(epoch FROM now() - COALESCE(start_date, cur_start))
                         / extract(epoch FROM COALESCE(end_date, cur_end) - COALESCE(start_date, cur_start))
                         * (flow_columns - first_active + 1))::int)] END
            WHERE start_date IS NOT NULL OR (realign AND scheduled);
        ELSIF EXISTS (SELECT 1 FROM demo_names_task WHERE NOT scheduled) THEN
            RAISE NOTICE 'Demo workspace names: task schedules kept because the board has no stage before its done column.';
        END IF;

        UPDATE "Assignments" x
        SET "Name" = t.name, "Description" = t.description,
            "StartDate" = COALESCE(t.start_date, x."StartDate"),
            "EndDate" = COALESCE(t.end_date, x."EndDate"),
            "WorkflowId" = COALESCE(t.workflow_id, x."WorkflowId")
        FROM demo_names_task t
        WHERE t.id = x."Id"
          AND (x."Name", x."Description", x."StartDate", x."EndDate", x."WorkflowId") IS DISTINCT FROM
              (t.name, t.description, COALESCE(t.start_date, x."StartDate"), COALESCE(t.end_date, x."EndDate"),
               COALESCE(t.workflow_id, x."WorkflowId"));
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Assignments=%s', changed);

        -- Time entries: a work-log line matching the task; newly scheduled tasks also get their entries
        -- dated inside the worked window.
        CREATE TEMP TABLE demo_names_entry (id uuid PRIMARY KEY, description text, keep_date timestamptz);
        INSERT INTO demo_names_entry
        SELECT e.id, format(c.val, t.defect, t.subject) || '.',
               CASE WHEN t.start_date IS NULL THEN e.keep_date
                    WHEN least(t.end_date, now()) <= t.start_date THEN t.start_date
                    ELSE least(greatest(
                             date_trunc('day', t.start_date + (least(t.end_date, now()) - t.start_date) * ((e.q + 1)::float8 / (e.c + 1)), 'UTC')
                                 + (9 + abs(hashtext(e.id::text)::bigint) % 8) * interval '1 hour',
                             t.start_date), least(t.end_date, now())) END
        FROM (SELECT "Id" AS id, "AssignmentId" AS task_id, "KeepDate" AS keep_date,
                     row_number() OVER (PARTITION BY "AssignmentId" ORDER BY "Id") - 1 AS q,
                     count(*) OVER (PARTITION BY "AssignmentId") AS c
              FROM "Appointments"
              WHERE "Description" IS NULL OR btrim("Description") = '' OR "Description" ~ hacker_phrase OR "Description" LIKE ANY (entry_patterns)) e
        JOIN demo_names_task t ON t.id = e.task_id
        JOIN demo_names_catalog c ON c.kind = 'entry' AND c.grp = t.role AND c.idx = e.q % 8;
        ANALYZE demo_names_entry;

        UPDATE "Appointments" x SET "Description" = e.description, "KeepDate" = e.keep_date
        FROM demo_names_entry e
        WHERE e.id = x."Id" AND (x."Description", x."KeepDate") IS DISTINCT FROM (e.description, e.keep_date);
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Appointments=%s', changed);

        -- Blocker notes repeat the impediment with a follow-up.
        WITH noted AS (
            SELECT x."Id", format(c.val, i."Name") AS description
            FROM (SELECT "Id", "ImpedimentId", row_number() OVER (ORDER BY "Id") - 1 AS n
                  FROM "AssignmentImpediments"
                  WHERE "Description" IS NULL OR btrim("Description") = '' OR "Description" ~ hacker_phrase OR "Description" LIKE ANY (note_patterns)) x
            JOIN "Impediments" i ON i."Id" = x."ImpedimentId"
            JOIN demo_names_catalog c ON c.kind = 'note' AND c.idx = x.n % 4)
        UPDATE "AssignmentImpediments" t SET "Description" = noted.description
        FROM noted WHERE noted."Id" = t."Id" AND t."Description" IS DISTINCT FROM noted.description;
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', AssignmentImpediments=%s', changed);

        -- Logins: first.last at the domain of the user's first organization (reserved .example TLD), for
        -- generated users only: learner-NNNNNN logins or the password hash the importer shares among all
        -- its fake users (people's salted hashes are unique).
        CREATE TEMP TABLE demo_names_user (id uuid PRIMARY KEY, local_part text, domain text, login text);
        INSERT INTO demo_names_user (id, local_part, domain)
        SELECT u."Id",
               COALESCE(NULLIF(regexp_replace(btrim(regexp_replace(lower(u."Name"), '[^a-z ]', '', 'g')), ' +', '.', 'g'), ''), 'member'),
               COALESCE((SELECT NULLIF(btrim(regexp_replace(lower(o."Name"), '[^a-z0-9]+', '-', 'g'), '-'), '')
                         FROM "UserProjects" up
                         JOIN "Projects" p ON p."Id" = up."ProjectId"
                         JOIN "Organizations" o ON o."Id" = p."OrganizationId"
                         WHERE up."UserId" = u."Id"
                         ORDER BY up."Active" DESC, up."Id" LIMIT 1), 'cpnucleo') || '.example'
        FROM "Users" u
        WHERE lower(btrim(u."Login")) <> demo_login
          AND (u."Login" ~ learner_login OR (u."Password", u."Salt") IN (
                  SELECT "Password", "Salt" FROM "Users" GROUP BY "Password", "Salt" HAVING count(*) >= shared_hash_minimum));
        CREATE TEMP TABLE demo_names_taken (login text PRIMARY KEY);
        INSERT INTO demo_names_taken
        SELECT DISTINCT lower(btrim(u."Login")) FROM "Users" u
        WHERE NOT EXISTS (SELECT 1 FROM demo_names_user g WHERE g.id = u."Id");
        ANALYZE demo_names_user;
        ANALYZE demo_names_taken;
        UPDATE demo_names_user g
        SET login = CASE WHEN c.rn = 1 AND t.login IS NULL
                         THEN c.local_part || chr(64) || c.domain
                         ELSE c.local_part || '.' || substr(md5(c.id::text), 1, 6) || chr(64) || c.domain END
        FROM (SELECT id, local_part, domain, row_number() OVER (PARTITION BY local_part, domain ORDER BY id) AS rn FROM demo_names_user) c
        LEFT JOIN demo_names_taken t ON t.login = c.local_part || chr(64) || c.domain
        WHERE c.id = g.id;
        -- Two phases: the login trigger checks uniqueness row by row, so logins swapping between
        -- generated users first move to placeholders no one else can hold.
        UPDATE "Users" t SET "Login" = 'renaming-' || t."Id" FROM demo_names_user g
        WHERE g.id = t."Id" AND t."Login" IS DISTINCT FROM g.login;
        GET DIAGNOSTICS changed = ROW_COUNT;
        UPDATE "Users" t SET "Login" = g.login FROM demo_names_user g
        WHERE g.id = t."Id" AND t."Login" = 'renaming-' || t."Id";
        summary := summary || format(', Users=%s', changed);

        RAISE NOTICE 'Demo workspace names: board columns [%], done column [%], type wording [%]', COALESCE(board, ''), COALESCE(done_name, ''),
            COALESCE((SELECT string_agg(name || '=' || (ARRAY['feature', 'bug', 'chore'])[role + 1], ', ' ORDER BY name) FROM demo_names_type), '');
        DROP TABLE pg_temp.demo_names_catalog, pg_temp.demo_names_org, pg_temp.demo_names_project, pg_temp.demo_names_type,
            pg_temp.demo_names_impediment, pg_temp.demo_names_task, pg_temp.demo_names_entry, pg_temp.demo_names_user,
            pg_temp.demo_names_taken;
        RAISE NOTICE 'Demo workspace names: %', summary;
    END
    $demo_workspace_names$;

    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    CREATE INDEX "IX_Organizations_Name_Trgm" ON "Organizations" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    CREATE INDEX "IX_Organizations_Description_Trgm" ON "Organizations" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    CREATE INDEX "IX_Projects_Name_Trgm" ON "Projects" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    CREATE INDEX "IX_Workflows_Name_Trgm" ON "Workflows" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    CREATE INDEX "IX_AssignmentTypes_Name_Trgm" ON "AssignmentTypes" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    CREATE INDEX "IX_Impediments_Name_Trgm" ON "Impediments" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    CREATE INDEX "IX_Users_Name_Trgm" ON "Users" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    CREATE INDEX "IX_Users_Login_Trgm" ON "Users" USING gin ("Login" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    CREATE INDEX "IX_Assignments_Name_Trgm" ON "Assignments" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    CREATE INDEX "IX_Assignments_Description_Trgm" ON "Assignments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    CREATE INDEX "IX_Appointments_Description_Trgm" ON "Appointments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    CREATE INDEX "IX_AssignmentImpediments_Description_Trgm" ON "AssignmentImpediments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261008000200_DemoWorkspaceConvergence') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261008000200_DemoWorkspaceConvergence', '11.0.1');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    SET LOCAL cpnucleo.demo_realign_board = 'on';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    DROP INDEX "IX_Organizations_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    DROP INDEX "IX_Organizations_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    DROP INDEX "IX_Projects_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    DROP INDEX "IX_Workflows_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    DROP INDEX "IX_AssignmentTypes_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    DROP INDEX "IX_Impediments_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    DROP INDEX "IX_Users_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    DROP INDEX "IX_Users_Login_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    DROP INDEX "IX_Assignments_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    DROP INDEX "IX_Assignments_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    DROP INDEX "IX_Appointments_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    DROP INDEX "IX_AssignmentImpediments_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    -- Rewrites the Bogus-generated demo dataset into a coherent project workspace: industry companies,
    -- their products and initiatives, feature/bug/chore tasks with matching time entries and blocker
    -- notes, readable logins, and task schedules whose board column follows their dates.
    --
    -- Generated rows are recognised by their text: Bogus Hacker names ("monitor transmitting back-end",
    -- in any letter case and spacing, even with words appended), Hacker.Phrase and blank legacy
    -- descriptions, "learner-NNNNNN" logins, the one password hash the importer gives every fake user,
    -- and this script's own catalog names and sentence templates. Its own
    -- output is recomputed deterministically, so a newer version (or a run that sees more of the dataset)
    -- converges every generated row and a repeated run changes nothing. Rows people created, the demo
    -- account, Ids, relations, Active, DeletedAt, CreatedAt and UpdatedAt are never changed; board
    -- columns and assignment types keep any name that isn't generated. Schedules are only set for tasks
    -- that don't have one yet, and their column follows the active board columns in order.
    --
    -- One statement, so it is atomic with or without an explicit transaction. It runs at the end of
    -- FakeDataCsvImporter, through the DemoWorkspaceNames data migrations, as the legacy compose.yaml
    -- init script, and by hand through scripts/apply-demo-workspace-names.sh. Keep
    -- docker-entrypoint-initdb.d/004-demo-workspace-names.sql identical to this file.
    DO $demo_workspace_names$
    DECLARE
        hacker_name constant text := '^(alarm|application|array|bandwidth|bus|capacitor|card|circuit|driver|feed|firewall|hard drive|interface|matrix|microchip|monitor|panel|pixel|port|program|protocol|sensor|system|transmitter) (backing up|bypassing|calculating|compressing|connecting|copying|generating|hacking|indexing|navigating|overriding|parsing|programming|quantifying|synthesizing|transmitting) (1080p|auxiliary|back-end|bluetooth|cross-platform|digital|haptic|mobile|multi-byte|neural|online|open-source|optical|primary|redundant|solid state|virtual|wireless)( .+)?$';
        hacker_phrase constant text := '^(If we |We need to |Try to |You can''t |Use the |The |I''ll |[a-z]+ing (up )?the ).*!$';
        -- LIKE patterns for this script's own task descriptions (plain matching keeps the scan cheap).
        task_patterns constant text[] := ARRAY[
            'Deliver % in %. Done when it is covered by tests, reviewed and demoed to the product owner.',
            'Users of % report % in %. Reproduce it on staging, fix the root cause and add a regression test.',
            'Maintenance on % for %. No user-facing change expected; keep the build green.'];
        learner_login constant text := '^learner-[0-9]+$';
        demo_login constant text := 'demo@cpnucleo.local';
        shared_hash_minimum constant int := 50;
        stem_count constant int := 60;
        industry_count constant int := 14;
        systems_per_industry constant int := 12;
        initiative_count constant int := 32;
        verbs_per_role constant int := 12;
        features_per_project constant int := 40;
        workflow_names constant text[] := ARRAY['Backlog', 'To Do', 'In Progress', 'In Review', 'Testing', 'Done'];
        type_names constant text[] := ARRAY['Feature', 'Bug', 'Chore', 'Spike', 'Support', 'Research'];
        entry_patterns text[];
        note_patterns text[];
        blocked_column constant text := '(block|on hold|hold|waiting|imped|parked|stuck|bloque|aguard|espera)';
        done_column constant text := '(done|closed|complete|shipped|resolved|finished|released|deployed|conclu|feito|pronto|entregue)';
        flow_ids uuid[];
        flow_columns int;
        done_id uuid;
        done_name text;
        first_active int;
        realign boolean;
        overflow bigint;
        changed bigint;
        summary text := '';
        board text;
    BEGIN
        IF to_regclass('public."Assignments"') IS NULL OR to_regclass('public."Users"') IS NULL THEN
            RAISE NOTICE 'Demo workspace names skipped: the Cpnucleo schema does not exist.';
            RETURN;
        END IF;

        -- Catalogs: (kind, group, index, value, detail).
        CREATE TEMP TABLE demo_names_catalog (kind text, grp int, idx int, val text, detail text);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'stem', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Northwind', 'Blue Harbor', 'Cedar Ridge', 'Atlas', 'Lumen', 'Brightwave', 'Ironbridge', 'Silver Pine', 'Redwood', 'Clearpath',
            'Summit', 'Harborview', 'Oakline', 'Polaris', 'Riverstone', 'Greenfield', 'Skyline', 'Bluefin', 'Copperleaf', 'Evergreen',
            'Maple Street', 'Highland', 'Starling', 'Westgate', 'Granite Peak', 'Sunfield', 'Driftwood', 'Pinecrest', 'Meridian', 'Lakeshore',
            'Falcon', 'Horizon', 'Keystone', 'Larkspur', 'Moonstone', 'Nimbus', 'Orchard', 'Pioneer', 'Quarry Lane', 'Rosewood',
            'Sterling', 'Tidewater', 'Unity', 'Vantage', 'Willow Creek', 'Zenith', 'Amberly', 'Bayside', 'Crescent', 'Dovetail',
            'Elmstead', 'Foxglove', 'Goldcrest', 'Hollowbrook', 'Indigo', 'Juniper', 'Kestrel', 'Lighthouse', 'Mosaic', 'Northstar'
        ]) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'city', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Lisbon', 'Porto', 'São Paulo', 'Curitiba', 'Austin', 'Denver', 'Toronto', 'Dublin',
            'Berlin', 'Amsterdam', 'Madrid', 'Lyon', 'Kraków', 'Cape Town', 'Singapore', 'Sydney'
        ]) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val, detail) VALUES
            ('industry', 0, 0, 'Logistics', 'Freight and last-mile delivery operator'),
            ('industry', 0, 1, 'Health', 'Network of outpatient clinics'),
            ('industry', 0, 2, 'Bank', 'Regional retail bank'),
            ('industry', 0, 3, 'Retail', 'Omnichannel retail chain'),
            ('industry', 0, 4, 'Labs', 'Product design and software studio'),
            ('industry', 0, 5, 'Energy', 'Renewable energy provider'),
            ('industry', 0, 6, 'Insurance', 'Home and auto insurer'),
            ('industry', 0, 7, 'Media', 'Digital publishing group'),
            ('industry', 0, 8, 'Education', 'Online learning platform'),
            ('industry', 0, 9, 'Manufacturing', 'Industrial parts manufacturer'),
            ('industry', 0, 10, 'Travel', 'Travel booking agency'),
            ('industry', 0, 11, 'Foods', 'Food distribution company'),
            ('industry', 0, 12, 'Telecom', 'Broadband and mobile carrier'),
            ('industry', 0, 13, 'Software', 'B2B SaaS company');

        -- Products per industry (disjoint, so project names are unique across industries).
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'system', s.grp, u.ordinality - 1, u.val
        FROM (VALUES
            (0, ARRAY['Shipment Tracking', 'Route Planner', 'Warehouse Scanner App', 'Fleet Dashboard', 'Carrier Portal', 'Dock Scheduling', 'Freight Quotes', 'Customs Filing', 'Proof of Delivery', 'Returns Hub', 'Load Optimizer', 'Driver App']),
            (1, ARRAY['Patient Records', 'Appointment Scheduling', 'Telehealth', 'Lab Results', 'Prescription Refills', 'Patient Portal', 'Clinic Billing', 'Care Plans', 'Nurse Rostering', 'Insurance Verification', 'Vaccination Registry', 'Referral Management']),
            (2, ARRAY['Mobile Banking', 'Loan Origination', 'Card Management', 'Fraud Monitoring', 'Open Banking API', 'Branch Booking', 'KYC Onboarding', 'Statement Archive', 'Savings Goals', 'Wire Transfers', 'Credit Scoring', 'ATM Locator']),
            (3, ARRAY['Online Store', 'Checkout', 'Loyalty Program', 'Store Inventory', 'Click and Collect', 'Product Catalog', 'Gift Cards', 'Price Labels', 'Returns Portal', 'Customer Reviews', 'Promotions Engine', 'Point of Sale']),
            (4, ARRAY['Design System', 'Prototype Studio', 'Client Portal', 'Time Tracking', 'Asset Library', 'Feedback Board', 'Proposal Builder', 'Usability Lab', 'Component Docs', 'Sprint Reports', 'Brand Guidelines', 'Mockup Reviews']),
            (5, ARRAY['Smart Meter Portal', 'Outage Map', 'Solar Monitoring', 'Field Crew App', 'Grid Analytics', 'Tariff Calculator', 'EV Charging', 'Meter Reading', 'Energy Insights', 'Asset Maintenance', 'Demand Response', 'Billing Statements']),
            (6, ARRAY['Claims Processing', 'Policy Admin', 'Quote Engine', 'Agent Portal', 'Underwriting Rules', 'Renewals', 'Broker API', 'Customer Self-Service', 'Fraud Screening', 'Document Vault', 'Premium Billing', 'Roadside Assistance']),
            (7, ARRAY['Publishing CMS', 'Paywall', 'Newsletter', 'Video Player', 'Podcast Feed', 'Ad Manager', 'Comments', 'Editorial Calendar', 'Photo Archive', 'Live Blog', 'Recommendations', 'Audience Analytics']),
            (8, ARRAY['Course Catalog', 'Learning Portal', 'Gradebook', 'Enrollment', 'Virtual Classroom', 'Quiz Engine', 'Certificates', 'Tutor Matching', 'Student Records', 'Assignment Submissions', 'Discussion Forums', 'Attendance Tracker']),
            (9, ARRAY['Production Planning', 'Quality Control', 'Machine Monitoring', 'Supplier Portal', 'Bill of Materials', 'Maintenance Scheduler', 'Shop Floor App', 'Inventory Control', 'Safety Reporting', 'Batch Tracking', 'Shift Handover', 'Purchase Orders']),
            (10, ARRAY['Booking Engine', 'Itinerary App', 'Hotel Search', 'Flight Status', 'Loyalty Miles', 'Travel Insurance', 'Car Rental', 'Group Bookings', 'Visa Assistant', 'Trip Reviews', 'Fare Alerts', 'Concierge Chat']),
            (11, ARRAY['Order Management', 'Delivery Tracker', 'Menu Builder', 'Supplier Orders', 'Cold Chain Monitor', 'Recipe Costing', 'Wholesale Portal', 'Route Dispatch', 'Allergen Labels', 'Stock Forecast', 'Restaurant App', 'Invoice Matching']),
            (12, ARRAY['Customer Portal', 'Plan Selector', 'Network Status', 'SIM Activation', 'Billing Platform', 'Number Porting', 'Field Installation', 'Roaming', 'Usage Dashboard', 'Support Desk', 'Device Shop', 'Fiber Coverage Map']),
            (13, ARRAY['Admin Console', 'Subscription Billing', 'Public API', 'Developer Portal', 'Onboarding Flow', 'Usage Analytics', 'Single Sign-On', 'Audit Logging', 'Feature Flags', 'Status Page', 'Help Center', 'Integrations Hub'])
        ) AS s(grp, vals)
        CROSS JOIN LATERAL unnest(s.vals) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'initiative', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Redesign', 'Cloud Migration', 'v2 Launch', 'Modernization', 'Performance Overhaul', 'Accessibility Audit', 'MVP', 'Localization',
            'Security Hardening', 'Integration', 'Rollout', 'Refactor', 'Mobile Support', 'Self-Service', 'Automation', 'Data Cleanup',
            'Observability', 'Cost Reduction', 'Pilot', 'Replatform', 'Compliance Update', 'Onboarding Revamp', 'API Upgrade', 'Beta',
            'Offline Mode', 'Reliability Sprint', 'Analytics', 'Consolidation', 'Multi-Region', 'UX Polish', 'Go-Live', 'Phase 2'
        ]) WITH ORDINALITY AS u(val);

        -- Task subjects: 24 per industry (indexes 0-23) plus 16 shared ones (indexes 24-39).
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'feature', s.grp, u.ordinality - 1, u.val
        FROM (VALUES
            (0, ARRAY['shipment labels', 'delivery windows', 'route optimization', 'barcode scanning', 'proof-of-delivery photos', 'carrier rates', 'pallet tracking', 'customs forms', 'dock appointments', 'driver check-in', 'ETA notifications', 'returns intake', 'fuel reports', 'load manifests', 'geofence alerts', 'damage claims',
                 'cold storage alerts', 'delivery signatures', 'shipment splitting', 'warehouse slots', 'pickup requests', 'carrier scorecards', 'cross-dock transfers', 'delivery exceptions']),
            (1, ARRAY['appointment reminders', 'lab result sharing', 'consent forms', 'prescription renewals', 'visit summaries', 'insurance cards', 'triage questionnaire', 'provider calendar', 'patient messaging', 'allergy list', 'discharge notes', 'video visits', 'copay estimates', 'care team view', 'waitlist', 'referral letters',
                 'patient intake', 'vital signs chart', 'immunization records', 'medication list', 'clinic hours', 'telehealth waiting room', 'lab orders', 'visit invoices']),
            (2, ARRAY['card freeze', 'transfer limits', 'loan calculator', 'statement download', 'KYC document upload', 'savings goals', 'recurring transfers', 'spending insights', 'PIN reset', 'overdraft alerts', 'beneficiary list', 'cheque deposit', 'credit limit requests', 'travel notices', 'account nicknames', 'interest summary',
                 'direct debits', 'foreign exchange rates', 'joint accounts', 'mortgage applications', 'card disputes', 'standing orders', 'tax certificates', 'push payment alerts']),
            (3, ARRAY['coupon codes', 'wish lists', 'product reviews', 'size guide', 'gift card balance', 'store pickup', 'stock alerts', 'abandoned cart emails', 'price matching', 'bundle offers', 'loyalty points', 'receipt lookup', 'product comparison', 'back-in-stock alerts', 'shelf labels', 'order tracking',
                 'gift wrapping', 'delivery slots', 'store locator', 'product filters', 'flash sales', 'return labels', 'pickup lockers', 'price drop alerts']),
            (4, ARRAY['design tokens', 'component previews', 'client approvals', 'feedback pins', 'asset tagging', 'version history', 'proposal templates', 'usability notes', 'color contrast checks', 'icon set', 'handoff specs', 'sprint summary', 'Figma import', 'review comments', 'style guide pages', 'prototype links',
                 'moodboards', 'client invoices', 'project timelines', 'retainer hours', 'design QA checklist', 'user interview notes', 'animation specs', 'case study pages']),
            (5, ARRAY['meter readings', 'outage reports', 'solar yield charts', 'tariff comparison', 'EV charger booking', 'usage alerts', 'payment plans', 'crew dispatch', 'asset inspections', 'peak hour pricing', 'carbon savings', 'maintenance tickets', 'moving home flow', 'smart thermostat link', 'energy tips', 'budget billing',
                 'direct debit setup', 'meter exchange booking', 'feed-in tariffs', 'battery storage view', 'home energy audit', 'green energy certificates', 'outage compensation', 'tariff switching']),
            (6, ARRAY['claim photos', 'quote comparison', 'policy documents', 'renewal reminders', 'premium installments', 'accident reports', 'coverage summary', 'beneficiary changes', 'underwriting notes', 'broker commissions', 'roadside requests', 'no-claims bonus', 'deductible options', 'adjuster scheduling', 'risk questionnaire', 'proof of insurance',
                 'pet cover', 'home inventory', 'claim status tracker', 'policy cancellation', 'multi-car discount', 'windscreen claims', 'travel cover', 'payment reminders']),
            (7, ARRAY['article drafts', 'paywall meter', 'newsletter signup', 'video captions', 'podcast chapters', 'ad slots', 'comment moderation', 'editorial calendar', 'photo credits', 'live updates', 'related articles', 'reading time', 'author pages', 'breaking news alerts', 'subscription offers', 'content tags',
                 'push alerts', 'print edition', 'video playlists', 'reader polls', 'corrections log', 'embargo dates', 'syndication feed', 'podcast transcripts']),
            (8, ARRAY['course enrollment', 'quiz timer', 'certificate download', 'grade export', 'lesson bookmarks', 'discussion threads', 'assignment uploads', 'attendance check-in', 'tutor booking', 'progress tracker', 'video lessons', 'rubric scoring', 'class roster', 'deadline reminders', 'plagiarism check', 'learning paths',
                 'parent portal', 'exam timetable', 'course reviews', 'scholarship applications', 'lesson notes', 'peer review', 'office hours', 'transcript requests']),
            (9, ARRAY['work orders', 'defect reports', 'machine alerts', 'batch traceability', 'supplier quotes', 'BOM revisions', 'preventive maintenance', 'shift notes', 'safety incidents', 'spare parts', 'scrap tracking', 'line efficiency', 'purchase approvals', 'calibration logs', 'material requests', 'label printing',
                 'tool tracking', 'production schedule', 'downtime reasons', 'quality audits', 'inbound inspections', 'packing lists', 'energy usage', 'operator training']),
            (10, ARRAY['seat selection', 'fare alerts', 'itinerary sharing', 'hotel filters', 'flight status updates', 'miles balance', 'booking changes', 'travel insurance add-on', 'car rental extras', 'group invoices', 'visa checklist', 'trip reviews', 'boarding passes', 'baggage add-on', 'cancellation refunds', 'destination guides',
                 'price calendar', 'loyalty upgrades', 'check-in reminders', 'multi-city search', 'refund vouchers', 'hotel reviews', 'airport transfers', 'travel documents']),
            (11, ARRAY['menu items', 'delivery slots', 'allergen labels', 'recipe costs', 'supplier orders', 'temperature alerts', 'wholesale pricing', 'standing orders', 'substitutions', 'stock forecast', 'driver routes', 'invoice matching', 'expiry tracking', 'nutrition facts', 'order cut-off times', 'credit notes',
                 'pallet returns', 'price lists', 'batch recalls', 'delivery notes', 'customer catalogs', 'minimum order rules', 'supplier certificates', 'waste reports']),
            (12, ARRAY['plan upgrades', 'data usage alerts', 'SIM activation', 'number porting', 'roaming packs', 'bill breakdown', 'outage notices', 'installation booking', 'device financing', 'coverage checker', 'eSIM download', 'family plans', 'top-ups', 'contract renewal', 'speed test', 'router setup',
                 'SIM swap', 'international calling', 'parental controls', 'bill disputes', 'loyalty discounts', '5G upgrade', 'home moves', 'voicemail settings']),
            (13, ARRAY['API keys', 'webhooks', 'SSO login', 'audit trail', 'feature flags', 'usage limits', 'team invitations', 'role management', 'billing plans', 'rate limiting', 'status page', 'data export', 'onboarding checklist', 'integration marketplace', 'two-factor login', 'sandbox accounts',
                 'SCIM provisioning', 'usage invoices', 'API changelog', 'workspace settings', 'trial extensions', 'IP allowlist', 'export scheduling', 'notification preferences'])
        ) AS s(grp, vals)
        CROSS JOIN LATERAL unnest(s.vals) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'feature', -1, 23 + ordinality, val FROM unnest(ARRAY[
            'CSV export', 'password reset', 'email notifications', 'saved filters', 'bulk edit', 'dark mode', 'activity feed', 'dashboard widgets',
            'profile settings', 'search suggestions', 'file uploads', 'language picker', 'session timeout', 'accessibility labels', 'keyboard shortcuts', 'PDF reports'
        ]) WITH ORDINALITY AS u(val);

        -- Task wording per role: 0 feature, 1 bug (val = title defect, detail = report wording), 2 chore.
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'verb', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Add', 'Build', 'Implement', 'Design', 'Enable', 'Support', 'Introduce', 'Prototype', 'Ship', 'Extend', 'Improve', 'Redesign'
        ]) WITH ORDINALITY AS u(val);
        INSERT INTO demo_names_catalog (kind, grp, idx, val, detail) VALUES
            ('verb', 1, 0, 'crash', 'crashes'), ('verb', 1, 1, 'wrong totals', 'wrong totals'),
            ('verb', 1, 2, 'timeout', 'timeouts'), ('verb', 1, 3, 'broken layout', 'a broken layout'),
            ('verb', 1, 4, 'duplicate entries', 'duplicate entries'), ('verb', 1, 5, 'missing translations', 'missing translations'),
            ('verb', 1, 6, 'slow loading', 'slow loading'), ('verb', 1, 7, 'validation error', 'validation errors'),
            ('verb', 1, 8, 'broken link', 'broken links'), ('verb', 1, 9, 'race condition', 'intermittent failures'),
            ('verb', 1, 10, 'memory leak', 'growing memory use'), ('verb', 1, 11, 'wrong sorting', 'wrong sorting');
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'verb', 2, ordinality - 1, val FROM unnest(ARRAY[
            'Upgrade dependencies of', 'Add unit tests for', 'Refactor', 'Document', 'Add monitoring to', 'Clean up logs in',
            'Remove dead code from', 'Add CI checks for', 'Improve error handling in', 'Review permissions of', 'Add metrics to', 'Archive old data from'
        ]) WITH ORDINALITY AS u(val);

        -- Time-entry lines per role; %1$s is the defect, %2$s the subject.
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'entry', s.grp, u.ordinality - 1, u.val
        FROM (VALUES
            (0, ARRAY['Implemented the main flow for %2$s', 'Wrote unit tests for %2$s', 'Addressed review comments on %2$s', 'Paired on %2$s edge cases',
                      'Updated the API contract for %2$s', 'Demoed %2$s to the product owner', 'Refined the %2$s UI copy', 'Opened the pull request for %2$s']),
            (1, ARRAY['Reproduced the %1$s in %2$s on staging', 'Investigated logs and traces for the %1$s', 'Found the root cause of the %1$s in %2$s', 'Implemented the fix for the %1$s',
                      'Added a regression test for %2$s', 'Verified the %2$s fix in QA', 'Discussed the %1$s impact with support', 'Deployed the %2$s hotfix']),
            (2, ARRAY['Updated %2$s dependencies and ran the test suite', 'Cleaned up %2$s configuration', 'Reviewed CI failures in %2$s', 'Wrote documentation for %2$s',
                      'Removed unused code from %2$s', 'Tuned %2$s dashboards and alerts', 'Reviewed %2$s access rules', 'Planned follow-up work for %2$s'])
        ) AS s(grp, vals)
        CROSS JOIN LATERAL unnest(s.vals) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'blocker', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Waiting on design sign-off for %s', 'Waiting on security review of %s', 'Missing production access for %s', 'Unclear acceptance criteria for %s',
            'Third-party API outage affecting %s', 'Staging environment down for %s', 'Pending legal approval for %s', 'Flaky end-to-end tests in %s',
            'Blocked by upstream release of %s', 'Key reviewer unavailable for %s'
        ]) WITH ORDINALITY AS u(val);
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'area', 0, ordinality - 1, val FROM unnest(ARRAY[
            'payments', 'authentication', 'reporting', 'search', 'notifications', 'checkout',
            'onboarding', 'data import', 'the mobile release', 'the API gateway', 'billing', 'analytics'
        ]) WITH ORDINALITY AS u(val);
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'note', 0, ordinality - 1, val FROM unnest(ARRAY[
            '%s. Raised in stand-up; an owner is following up.', '%s. Escalated to the project lead.',
            '%s. Work continues on other tasks meanwhile.', '%s. Revisit at the next planning session.'
        ]) WITH ORDINALITY AS u(val);

        ANALYZE demo_names_catalog;

        -- LIKE patterns for this script's own time entries and blocker notes (the templates contain no % or _).
        SELECT array_agg(replace(replace(val, '%1$s', '%'), '%2$s', '%') || '.') INTO entry_patterns FROM demo_names_catalog WHERE kind = 'entry';
        SELECT array_agg(replace(val, '%s', '%')) INTO note_patterns FROM demo_names_catalog WHERE kind = 'note';

        -- Organizations: brand stem x industry, a bijection for up to 840 generated rows.
        CREATE TEMP TABLE demo_names_org (id uuid PRIMARY KEY, generated boolean, industry int, name text, description text);
        INSERT INTO demo_names_org (id, generated)
        SELECT o."Id", regexp_replace(lower(btrim(o."Name")), '\s+', ' ', 'g') ~ hacker_name OR EXISTS (
                   SELECT 1 FROM demo_names_catalog s JOIN demo_names_catalog i ON i.kind = 'industry'
                   WHERE s.kind = 'stem' AND o."Name" = s.val || ' ' || i.val AND o."Description" LIKE i.detail || ' based in %.')
        FROM "Organizations" o;
        SELECT count(*) INTO overflow FROM demo_names_org WHERE generated;
        IF overflow > stem_count * industry_count THEN
            RAISE EXCEPTION 'Demo workspace names: % generated organizations exceed the % available names.', overflow, stem_count * industry_count;
        END IF;
        UPDATE demo_names_org m
        SET industry = (g.n / stem_count + g.n % stem_count) % industry_count,
            name = s.val || ' ' || i.val,
            description = i.detail || ' based in ' || c.val || '.'
        FROM (SELECT id, row_number() OVER (ORDER BY id) - 1 AS n FROM demo_names_org WHERE generated) g
        JOIN demo_names_catalog s ON s.kind = 'stem' AND s.idx = g.n % stem_count
        JOIN demo_names_catalog i ON i.kind = 'industry' AND i.idx = (g.n / stem_count + g.n % stem_count) % industry_count
        JOIN demo_names_catalog c ON c.kind = 'city' AND c.idx = g.n % 16
        WHERE g.id = m.id;
        UPDATE demo_names_org SET industry = abs(hashtext(id::text)::bigint) % industry_count WHERE NOT generated;
        ANALYZE demo_names_org;

        UPDATE "Organizations" t SET "Name" = m.name, "Description" = m.description
        FROM demo_names_org m
        WHERE m.id = t."Id" AND m.generated AND (t."Name", t."Description") IS DISTINCT FROM (m.name, m.description);
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format('Organizations=%s', changed);

        -- Projects: an industry product x initiative, unique within and across industries (the stride 7
        -- is coprime with 32, so each product gets distinct initiatives).
        CREATE TEMP TABLE demo_names_project (id uuid PRIMARY KEY, generated boolean, industry int, name text);
        INSERT INTO demo_names_project (id, generated, industry, name)
        SELECT p."Id",
               regexp_replace(lower(btrim(p."Name")), '\s+', ' ', 'g') ~ hacker_name OR p."Name" IN (
                   SELECT s.val || ' ' || i.val FROM demo_names_catalog s JOIN demo_names_catalog i ON i.kind = 'initiative' WHERE s.kind = 'system'),
               o.industry, p."Name"
        FROM "Projects" p JOIN demo_names_org o ON o.id = p."OrganizationId";
        SELECT count(*) INTO overflow FROM (
            SELECT industry FROM demo_names_project WHERE generated GROUP BY industry HAVING count(*) > systems_per_industry * initiative_count) x;
        IF overflow > 0 THEN
            RAISE EXCEPTION 'Demo workspace names: generated projects exceed the % names available per industry.', systems_per_industry * initiative_count;
        END IF;
        UPDATE demo_names_project m SET name = s.val || ' ' || i.val
        FROM (SELECT id, industry, row_number() OVER (PARTITION BY industry ORDER BY id) - 1 AS j FROM demo_names_project WHERE generated) g
        JOIN demo_names_catalog s ON s.kind = 'system' AND s.grp = g.industry AND s.idx = g.j % systems_per_industry
        JOIN demo_names_catalog i ON i.kind = 'initiative'
            AND i.idx = ((g.j / systems_per_industry) * 7 + (g.j % systems_per_industry) * 5 + g.industry * 3) % initiative_count
        WHERE g.id = m.id;
        ANALYZE demo_names_project;

        UPDATE "Projects" t SET "Name" = m.name FROM demo_names_project m
        WHERE m.id = t."Id" AND m.generated AND t."Name" IS DISTINCT FROM m.name;
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Projects=%s', changed);

        -- Generated workflows become the board columns in their order (legacy datasets number them from
        -- 2062); columns with any other name are kept.
        WITH ranked AS (
            SELECT "Id", row_number() OVER (ORDER BY "Order", "Id")::int AS position
            FROM "Workflows" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name)
        UPDATE "Workflows" t
        SET "Name" = CASE WHEN ranked.position <= cardinality(workflow_names) THEN workflow_names[ranked.position] ELSE 'Stage ' || ranked.position END
        FROM ranked WHERE ranked."Id" = t."Id";
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Workflows=%s', changed);

        -- Generated assignment types become Feature, Bug and Chore. Every type's name picks the task
        -- wording: bug-like names get bug reports, chore-like names maintenance, the rest (Feature, Story,
        -- Task...) features.
        SELECT count(*) INTO overflow FROM "AssignmentTypes" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name;
        IF overflow > cardinality(type_names) THEN
            RAISE EXCEPTION 'Demo workspace names: % generated assignment types exceed the % available names.', overflow, cardinality(type_names);
        END IF;
        WITH named AS (
            SELECT "Id", type_names[row_number() OVER (ORDER BY "Id")::int] AS name
            FROM "AssignmentTypes" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name)
        UPDATE "AssignmentTypes" t SET "Name" = named.name FROM named WHERE named."Id" = t."Id";
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', AssignmentTypes=%s', changed);
        CREATE TEMP TABLE demo_names_type (id uuid PRIMARY KEY, name text, role int);
        INSERT INTO demo_names_type
        SELECT "Id", "Name", CASE
            WHEN "Name" ~* '(bug|defect|fix|incident|issue|problem|erro|falha|defeito)' THEN 1
            WHEN "Name" ~* '(chore|maint|tech|debt|ops|support|refactor|manuten|suporte)' THEN 2
            ELSE 0 END
        FROM "AssignmentTypes";

        -- Impediments: blocker x area.
        CREATE TEMP TABLE demo_names_impediment (id uuid PRIMARY KEY, name text);
        INSERT INTO demo_names_impediment
        SELECT x."Id", format(b.val, a.val)
        FROM (SELECT "Id", row_number() OVER (ORDER BY "Id") - 1 AS n FROM "Impediments"
              WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name OR "Name" IN (
                  SELECT format(b.val, a.val) FROM demo_names_catalog b JOIN demo_names_catalog a ON a.kind = 'area' WHERE b.kind = 'blocker')) x
        JOIN demo_names_catalog b ON b.kind = 'blocker' AND b.idx = x.n % 10
        JOIN demo_names_catalog a ON a.kind = 'area' AND a.idx = (x.n / 10 + x.n % 10) % 12;
        SELECT count(*) INTO overflow FROM "Impediments" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name OR "Name" IN (
            SELECT format(b.val, a.val) FROM demo_names_catalog b JOIN demo_names_catalog a ON a.kind = 'area' WHERE b.kind = 'blocker');
        IF overflow > 120 THEN
            RAISE EXCEPTION 'Demo workspace names: % generated impediments exceed the 120 available names.', overflow;
        END IF;
        UPDATE "Impediments" t SET "Name" = m.name FROM demo_names_impediment m
        WHERE m.id = t."Id" AND t."Name" IS DISTINCT FROM m.name;
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Impediments=%s', changed);

        -- Tasks: wording by role; the subject comes from the project's industry or the shared pool.
        -- The stride 7 is coprime with 40, so names are unique within a project and type for up to 480 tasks.
        CREATE TEMP TABLE demo_names_task (
            id uuid PRIMARY KEY, project_id uuid, role int, hours int, has_entries boolean, scheduled boolean, k int, shift int,
            subject text, defect text, name text, description text,
            cur_start timestamptz, cur_end timestamptz, start_date timestamptz, end_date timestamptz, workflow_id uuid);
        INSERT INTO demo_names_task (id, project_id, role, hours, cur_start, cur_end, has_entries, scheduled, k, shift)
        SELECT x."Id", x."ProjectId", ty.role, x."AmountHours", x."StartDate", x."EndDate",
               EXISTS (SELECT 1 FROM "Appointments" e WHERE e."AssignmentId" = x."Id"),
               (x."StartDate" AT TIME ZONE 'UTC')::time = '09:00' AND (x."EndDate" AT TIME ZONE 'UTC')::time = '17:00',
               row_number() OVER (PARTITION BY x."ProjectId", x."AssignmentTypeId" ORDER BY x."Id") - 1,
               abs(hashtext(x."ProjectId"::text)::bigint) % features_per_project
        FROM "Assignments" x JOIN demo_names_type ty ON ty.id = x."AssignmentTypeId"
        WHERE regexp_replace(lower(btrim(x."Name")), '\s+', ' ', 'g') ~ hacker_name OR x."Description" LIKE ANY (task_patterns);
        SELECT count(*) INTO overflow FROM demo_names_task WHERE k >= verbs_per_role * features_per_project;
        IF overflow > 0 THEN
            RAISE EXCEPTION 'Demo workspace names: % generated tasks exceed the % names available per project and type.', overflow, verbs_per_role * features_per_project;
        END IF;
        UPDATE demo_names_task t
        SET subject = f.val, defect = v.val,
            name = CASE t.role WHEN 1 THEN 'Fix ' || v.val || ' in ' || f.val ELSE v.val || ' ' || f.val END,
            description = CASE t.role
                WHEN 0 THEN format('Deliver %s in %s. Done when it is covered by tests, reviewed and demoed to the product owner.', f.val, p.name)
                WHEN 1 THEN format('Users of %s report %s in %s. Reproduce it on staging, fix the root cause and add a regression test.', p.name, v.detail, f.val)
                ELSE format('Maintenance on %s for %s. No user-facing change expected; keep the build green.', f.val, p.name) END
        FROM demo_names_project p, demo_names_catalog v, demo_names_catalog f
        WHERE p.id = t.project_id
          AND v.kind = 'verb' AND v.grp = t.role AND v.idx = t.k % verbs_per_role
          AND f.kind = 'feature'
          AND f.idx = ((t.k / verbs_per_role) * 7 + (t.k % verbs_per_role) * 3 + t.shift) % features_per_project
          AND f.grp = CASE WHEN ((t.k / verbs_per_role) * 7 + (t.k % verbs_per_role) * 3 + t.shift) % features_per_project < 24 THEN p.industry ELSE -1 END;
        ANALYZE demo_names_task;

        -- The board: active columns in order. Blocked-style columns (blocked, on hold, waiting...) are
        -- not a stage; the done column is the last one named like done (else the last stage), and the
        -- columns before it are the stages a task passes through.
        SELECT string_agg("Name", ' | ' ORDER BY "Order", "Id") INTO board FROM "Workflows" WHERE "Active";
        SELECT "Id", "Name" INTO done_id, done_name FROM "Workflows"
        WHERE "Active" AND "Name" !~* blocked_column
        ORDER BY ("Name" ~* done_column) DESC, "Order" DESC, "Id" DESC LIMIT 1;
        SELECT array_agg(w."Id" ORDER BY w."Order", w."Id") INTO flow_ids
        FROM "Workflows" w JOIN "Workflows" d ON d."Id" = done_id
        WHERE w."Active" AND w."Name" !~* blocked_column AND (w."Order", w."Id") < (d."Order", d."Id");
        flow_columns := COALESCE(cardinality(flow_ids), 0);
        -- Set only by the DemoWorkspaceBoard migration: re-place already scheduled generated tasks once.
        realign := COALESCE(current_setting('cpnucleo.demo_realign_board', true), '') = 'on';

        -- Schedules for generated tasks that have none yet. Tasks with time entries are spread over the
        -- past 270 days (the latest still in flight), the others from 60 days ago to 90 days ahead; each
        -- is sized by its hours and put in the column its dates imply: the first stages before it
        -- starts, the later ones while it runs, the done column once it ends.
        IF flow_columns >= 1 THEN
            first_active := CASE WHEN flow_columns >= 4 THEN 3 WHEN flow_columns >= 2 THEN 2 ELSE 1 END;
            WITH placed AS (
                SELECT id, hours,
                       date_trunc('day', now(), 'UTC') + interval '9 hours'
                           + CASE WHEN has_entries THEN -270 ELSE -60 END * interval '1 day'
                           + floor((row_number() OVER (PARTITION BY project_id, has_entries ORDER BY id) - 1)
                                   * CASE WHEN has_entries THEN 267.0 ELSE 150.0 END
                                   / count(*) OVER (PARTITION BY project_id, has_entries)) * interval '1 day' AS start_date
                FROM demo_names_task WHERE NOT scheduled)
            UPDATE demo_names_task t
            SET start_date = placed.start_date,
                end_date = placed.start_date + (greatest(ceil(placed.hours / 4.0), 1) - 1) * interval '1 day' + interval '8 hours'
            FROM placed WHERE placed.id = t.id;
            UPDATE demo_names_task SET workflow_id = CASE
                WHEN COALESCE(end_date, cur_end) < now() THEN done_id
                WHEN COALESCE(start_date, cur_start) > now() + interval '30 days' THEN flow_ids[1]
                WHEN COALESCE(start_date, cur_start) > now() THEN flow_ids[CASE WHEN flow_columns >= 4 THEN 2 ELSE 1 END]
                ELSE flow_ids[least(flow_columns, first_active + floor(
                         extract(epoch FROM now() - COALESCE(start_date, cur_start))
                         / extract(epoch FROM COALESCE(end_date, cur_end) - COALESCE(start_date, cur_start))
                         * (flow_columns - first_active + 1))::int)] END
            WHERE start_date IS NOT NULL OR (realign AND scheduled);
        ELSIF EXISTS (SELECT 1 FROM demo_names_task WHERE NOT scheduled) THEN
            RAISE NOTICE 'Demo workspace names: task schedules kept because the board has no stage before its done column.';
        END IF;

        UPDATE "Assignments" x
        SET "Name" = t.name, "Description" = t.description,
            "StartDate" = COALESCE(t.start_date, x."StartDate"),
            "EndDate" = COALESCE(t.end_date, x."EndDate"),
            "WorkflowId" = COALESCE(t.workflow_id, x."WorkflowId")
        FROM demo_names_task t
        WHERE t.id = x."Id"
          AND (x."Name", x."Description", x."StartDate", x."EndDate", x."WorkflowId") IS DISTINCT FROM
              (t.name, t.description, COALESCE(t.start_date, x."StartDate"), COALESCE(t.end_date, x."EndDate"),
               COALESCE(t.workflow_id, x."WorkflowId"));
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Assignments=%s', changed);

        -- Time entries: a work-log line matching the task; newly scheduled tasks also get their entries
        -- dated inside the worked window.
        CREATE TEMP TABLE demo_names_entry (id uuid PRIMARY KEY, description text, keep_date timestamptz);
        INSERT INTO demo_names_entry
        SELECT e.id, format(c.val, t.defect, t.subject) || '.',
               CASE WHEN t.start_date IS NULL THEN e.keep_date
                    WHEN least(t.end_date, now()) <= t.start_date THEN t.start_date
                    ELSE least(greatest(
                             date_trunc('day', t.start_date + (least(t.end_date, now()) - t.start_date) * ((e.q + 1)::float8 / (e.c + 1)), 'UTC')
                                 + (9 + abs(hashtext(e.id::text)::bigint) % 8) * interval '1 hour',
                             t.start_date), least(t.end_date, now())) END
        FROM (SELECT "Id" AS id, "AssignmentId" AS task_id, "KeepDate" AS keep_date,
                     row_number() OVER (PARTITION BY "AssignmentId" ORDER BY "Id") - 1 AS q,
                     count(*) OVER (PARTITION BY "AssignmentId") AS c
              FROM "Appointments"
              WHERE "Description" IS NULL OR btrim("Description") = '' OR "Description" ~ hacker_phrase OR "Description" LIKE ANY (entry_patterns)) e
        JOIN demo_names_task t ON t.id = e.task_id
        JOIN demo_names_catalog c ON c.kind = 'entry' AND c.grp = t.role AND c.idx = e.q % 8;
        ANALYZE demo_names_entry;

        UPDATE "Appointments" x SET "Description" = e.description, "KeepDate" = e.keep_date
        FROM demo_names_entry e
        WHERE e.id = x."Id" AND (x."Description", x."KeepDate") IS DISTINCT FROM (e.description, e.keep_date);
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Appointments=%s', changed);

        -- Blocker notes repeat the impediment with a follow-up.
        WITH noted AS (
            SELECT x."Id", format(c.val, i."Name") AS description
            FROM (SELECT "Id", "ImpedimentId", row_number() OVER (ORDER BY "Id") - 1 AS n
                  FROM "AssignmentImpediments"
                  WHERE "Description" IS NULL OR btrim("Description") = '' OR "Description" ~ hacker_phrase OR "Description" LIKE ANY (note_patterns)) x
            JOIN "Impediments" i ON i."Id" = x."ImpedimentId"
            JOIN demo_names_catalog c ON c.kind = 'note' AND c.idx = x.n % 4)
        UPDATE "AssignmentImpediments" t SET "Description" = noted.description
        FROM noted WHERE noted."Id" = t."Id" AND t."Description" IS DISTINCT FROM noted.description;
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', AssignmentImpediments=%s', changed);

        -- Logins: first.last at the domain of the user's first organization (reserved .example TLD), for
        -- generated users only: learner-NNNNNN logins or the password hash the importer shares among all
        -- its fake users (people's salted hashes are unique).
        CREATE TEMP TABLE demo_names_user (id uuid PRIMARY KEY, local_part text, domain text, login text);
        INSERT INTO demo_names_user (id, local_part, domain)
        SELECT u."Id",
               COALESCE(NULLIF(regexp_replace(btrim(regexp_replace(lower(u."Name"), '[^a-z ]', '', 'g')), ' +', '.', 'g'), ''), 'member'),
               COALESCE((SELECT NULLIF(btrim(regexp_replace(lower(o."Name"), '[^a-z0-9]+', '-', 'g'), '-'), '')
                         FROM "UserProjects" up
                         JOIN "Projects" p ON p."Id" = up."ProjectId"
                         JOIN "Organizations" o ON o."Id" = p."OrganizationId"
                         WHERE up."UserId" = u."Id"
                         ORDER BY up."Active" DESC, up."Id" LIMIT 1), 'cpnucleo') || '.example'
        FROM "Users" u
        WHERE lower(btrim(u."Login")) <> demo_login
          AND (u."Login" ~ learner_login OR (u."Password", u."Salt") IN (
                  SELECT "Password", "Salt" FROM "Users" GROUP BY "Password", "Salt" HAVING count(*) >= shared_hash_minimum));
        CREATE TEMP TABLE demo_names_taken (login text PRIMARY KEY);
        INSERT INTO demo_names_taken
        SELECT DISTINCT lower(btrim(u."Login")) FROM "Users" u
        WHERE NOT EXISTS (SELECT 1 FROM demo_names_user g WHERE g.id = u."Id");
        ANALYZE demo_names_user;
        ANALYZE demo_names_taken;
        UPDATE demo_names_user g
        SET login = CASE WHEN c.rn = 1 AND t.login IS NULL
                         THEN c.local_part || chr(64) || c.domain
                         ELSE c.local_part || '.' || substr(md5(c.id::text), 1, 6) || chr(64) || c.domain END
        FROM (SELECT id, local_part, domain, row_number() OVER (PARTITION BY local_part, domain ORDER BY id) AS rn FROM demo_names_user) c
        LEFT JOIN demo_names_taken t ON t.login = c.local_part || chr(64) || c.domain
        WHERE c.id = g.id;
        -- Two phases: the login trigger checks uniqueness row by row, so logins swapping between
        -- generated users first move to placeholders no one else can hold.
        UPDATE "Users" t SET "Login" = 'renaming-' || t."Id" FROM demo_names_user g
        WHERE g.id = t."Id" AND t."Login" IS DISTINCT FROM g.login;
        GET DIAGNOSTICS changed = ROW_COUNT;
        UPDATE "Users" t SET "Login" = g.login FROM demo_names_user g
        WHERE g.id = t."Id" AND t."Login" = 'renaming-' || t."Id";
        summary := summary || format(', Users=%s', changed);

        RAISE NOTICE 'Demo workspace names: board columns [%], done column [%], type wording [%]', COALESCE(board, ''), COALESCE(done_name, ''),
            COALESCE((SELECT string_agg(name || '=' || (ARRAY['feature', 'bug', 'chore'])[role + 1], ', ' ORDER BY name) FROM demo_names_type), '');
        DROP TABLE pg_temp.demo_names_catalog, pg_temp.demo_names_org, pg_temp.demo_names_project, pg_temp.demo_names_type,
            pg_temp.demo_names_impediment, pg_temp.demo_names_task, pg_temp.demo_names_entry, pg_temp.demo_names_user,
            pg_temp.demo_names_taken;
        RAISE NOTICE 'Demo workspace names: %', summary;
    END
    $demo_workspace_names$;

    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    CREATE INDEX "IX_Organizations_Name_Trgm" ON "Organizations" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    CREATE INDEX "IX_Organizations_Description_Trgm" ON "Organizations" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    CREATE INDEX "IX_Projects_Name_Trgm" ON "Projects" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    CREATE INDEX "IX_Workflows_Name_Trgm" ON "Workflows" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    CREATE INDEX "IX_AssignmentTypes_Name_Trgm" ON "AssignmentTypes" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    CREATE INDEX "IX_Impediments_Name_Trgm" ON "Impediments" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    CREATE INDEX "IX_Users_Name_Trgm" ON "Users" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    CREATE INDEX "IX_Users_Login_Trgm" ON "Users" USING gin ("Login" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    CREATE INDEX "IX_Assignments_Name_Trgm" ON "Assignments" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    CREATE INDEX "IX_Assignments_Description_Trgm" ON "Assignments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    CREATE INDEX "IX_Appointments_Description_Trgm" ON "Appointments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    CREATE INDEX "IX_AssignmentImpediments_Description_Trgm" ON "AssignmentImpediments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    SET LOCAL cpnucleo.demo_realign_board = 'off';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000100_DemoWorkspaceBoard') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261009000100_DemoWorkspaceBoard', '11.0.1');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    DROP INDEX "IX_Organizations_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    DROP INDEX "IX_Organizations_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    DROP INDEX "IX_Projects_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    DROP INDEX "IX_Workflows_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    DROP INDEX "IX_AssignmentTypes_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    DROP INDEX "IX_Impediments_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    DROP INDEX "IX_Users_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    DROP INDEX "IX_Users_Login_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    DROP INDEX "IX_Assignments_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    DROP INDEX "IX_Assignments_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    DROP INDEX "IX_Appointments_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    DROP INDEX "IX_AssignmentImpediments_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    -- Rewrites the Bogus-generated demo dataset into a coherent project workspace: industry companies,
    -- their products and initiatives, feature/bug/chore tasks with matching time entries and blocker
    -- notes, readable logins, and task schedules whose board column follows their dates.
    --
    -- Generated rows are recognised by their text: Bogus Hacker names ("monitor transmitting back-end",
    -- in any letter case and spacing, even with words appended), Hacker.Phrase and blank legacy
    -- descriptions, "learner-NNNNNN" logins, the one password hash the importer gives every fake user,
    -- and this script's own catalog names and sentence templates. Its own
    -- output is recomputed deterministically, so a newer version (or a run that sees more of the dataset)
    -- converges every generated row and a repeated run changes nothing. Rows people created, the demo
    -- account, Ids, relations, Active, DeletedAt, CreatedAt and UpdatedAt are never changed; board
    -- columns and assignment types keep any name that isn't generated. Schedules are only set for tasks
    -- that don't have one yet, and their column follows the active board columns in order.
    --
    -- One statement, so it is atomic with or without an explicit transaction. It runs at the end of
    -- FakeDataCsvImporter, through the DemoWorkspaceNames data migrations, as the legacy compose.yaml
    -- init script, and by hand through scripts/apply-demo-workspace-names.sh. Keep
    -- docker-entrypoint-initdb.d/004-demo-workspace-names.sql identical to this file.
    DO $demo_workspace_names$
    DECLARE
        hacker_name constant text := '^(alarm|application|array|bandwidth|bus|capacitor|card|circuit|driver|feed|firewall|hard drive|interface|matrix|microchip|monitor|panel|pixel|port|program|protocol|sensor|system|transmitter) (backing up|bypassing|calculating|compressing|connecting|copying|generating|hacking|indexing|navigating|overriding|parsing|programming|quantifying|synthesizing|transmitting) (1080p|auxiliary|back-end|bluetooth|cross-platform|digital|haptic|mobile|multi-byte|neural|online|open-source|optical|primary|redundant|solid state|virtual|wireless)( .+)?$';
        hacker_phrase constant text := '^(If we |We need to |Try to |You can''t |Use the |The |I''ll |[a-z]+ing (up )?the ).*!$';
        -- LIKE patterns for this script's own task descriptions (plain matching keeps the scan cheap).
        task_patterns constant text[] := ARRAY[
            'Deliver % in %. Done when it is covered by tests, reviewed and demoed to the product owner.',
            'Users of % report % in %. Reproduce it on staging, fix the root cause and add a regression test.',
            'Maintenance on % for %. No user-facing change expected; keep the build green.'];
        learner_login constant text := '^learner-[0-9]+$';
        demo_login constant text := 'demo@cpnucleo.local';
        shared_hash_minimum constant int := 50;
        stem_count constant int := 60;
        industry_count constant int := 14;
        systems_per_industry constant int := 12;
        initiative_count constant int := 32;
        verbs_per_role constant int := 12;
        features_per_project constant int := 40;
        workflow_names constant text[] := ARRAY['Backlog', 'To Do', 'In Progress', 'In Review', 'Testing', 'Done'];
        type_names constant text[] := ARRAY['Feature', 'Bug', 'Chore', 'Spike', 'Support', 'Research'];
        entry_patterns text[];
        note_patterns text[];
        blocked_column constant text := '(block|on hold|hold|waiting|imped|parked|stuck|bloque|aguard|espera)';
        done_column constant text := '(done|closed|complete|shipped|resolved|finished|released|deployed|conclu|feito|pronto|entregue)';
        flow_ids uuid[];
        flow_columns int;
        done_id uuid;
        done_name text;
        first_active int;
        realign boolean;
        overflow bigint;
        changed bigint;
        summary text := '';
        board text;
    BEGIN
        IF to_regclass('public."Assignments"') IS NULL OR to_regclass('public."Users"') IS NULL THEN
            RAISE NOTICE 'Demo workspace names skipped: the Cpnucleo schema does not exist.';
            RETURN;
        END IF;

        -- Catalogs: (kind, group, index, value, detail).
        CREATE TEMP TABLE demo_names_catalog (kind text, grp int, idx int, val text, detail text);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'stem', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Northwind', 'Blue Harbor', 'Cedar Ridge', 'Atlas', 'Lumen', 'Brightwave', 'Ironbridge', 'Silver Pine', 'Redwood', 'Clearpath',
            'Summit', 'Harborview', 'Oakline', 'Polaris', 'Riverstone', 'Greenfield', 'Skyline', 'Bluefin', 'Copperleaf', 'Evergreen',
            'Maple Street', 'Highland', 'Starling', 'Westgate', 'Granite Peak', 'Sunfield', 'Driftwood', 'Pinecrest', 'Meridian', 'Lakeshore',
            'Falcon', 'Horizon', 'Keystone', 'Larkspur', 'Moonstone', 'Nimbus', 'Orchard', 'Pioneer', 'Quarry Lane', 'Rosewood',
            'Sterling', 'Tidewater', 'Unity', 'Vantage', 'Willow Creek', 'Zenith', 'Amberly', 'Bayside', 'Crescent', 'Dovetail',
            'Elmstead', 'Foxglove', 'Goldcrest', 'Hollowbrook', 'Indigo', 'Juniper', 'Kestrel', 'Lighthouse', 'Mosaic', 'Northstar'
        ]) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'city', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Lisbon', 'Porto', 'São Paulo', 'Curitiba', 'Austin', 'Denver', 'Toronto', 'Dublin',
            'Berlin', 'Amsterdam', 'Madrid', 'Lyon', 'Kraków', 'Cape Town', 'Singapore', 'Sydney'
        ]) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val, detail) VALUES
            ('industry', 0, 0, 'Logistics', 'Freight and last-mile delivery operator'),
            ('industry', 0, 1, 'Health', 'Network of outpatient clinics'),
            ('industry', 0, 2, 'Bank', 'Regional retail bank'),
            ('industry', 0, 3, 'Retail', 'Omnichannel retail chain'),
            ('industry', 0, 4, 'Labs', 'Product design and software studio'),
            ('industry', 0, 5, 'Energy', 'Renewable energy provider'),
            ('industry', 0, 6, 'Insurance', 'Home and auto insurer'),
            ('industry', 0, 7, 'Media', 'Digital publishing group'),
            ('industry', 0, 8, 'Education', 'Online learning platform'),
            ('industry', 0, 9, 'Manufacturing', 'Industrial parts manufacturer'),
            ('industry', 0, 10, 'Travel', 'Travel booking agency'),
            ('industry', 0, 11, 'Foods', 'Food distribution company'),
            ('industry', 0, 12, 'Telecom', 'Broadband and mobile carrier'),
            ('industry', 0, 13, 'Software', 'B2B SaaS company');

        -- Products per industry (disjoint, so project names are unique across industries).
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'system', s.grp, u.ordinality - 1, u.val
        FROM (VALUES
            (0, ARRAY['Shipment Tracking', 'Route Planner', 'Warehouse Scanner App', 'Fleet Dashboard', 'Carrier Portal', 'Dock Scheduling', 'Freight Quotes', 'Customs Filing', 'Proof of Delivery', 'Returns Hub', 'Load Optimizer', 'Driver App']),
            (1, ARRAY['Patient Records', 'Appointment Scheduling', 'Telehealth', 'Lab Results', 'Prescription Refills', 'Patient Portal', 'Clinic Billing', 'Care Plans', 'Nurse Rostering', 'Insurance Verification', 'Vaccination Registry', 'Referral Management']),
            (2, ARRAY['Mobile Banking', 'Loan Origination', 'Card Management', 'Fraud Monitoring', 'Open Banking API', 'Branch Booking', 'KYC Onboarding', 'Statement Archive', 'Savings Goals', 'Wire Transfers', 'Credit Scoring', 'ATM Locator']),
            (3, ARRAY['Online Store', 'Checkout', 'Loyalty Program', 'Store Inventory', 'Click and Collect', 'Product Catalog', 'Gift Cards', 'Price Labels', 'Returns Portal', 'Customer Reviews', 'Promotions Engine', 'Point of Sale']),
            (4, ARRAY['Design System', 'Prototype Studio', 'Client Portal', 'Time Tracking', 'Asset Library', 'Feedback Board', 'Proposal Builder', 'Usability Lab', 'Component Docs', 'Sprint Reports', 'Brand Guidelines', 'Mockup Reviews']),
            (5, ARRAY['Smart Meter Portal', 'Outage Map', 'Solar Monitoring', 'Field Crew App', 'Grid Analytics', 'Tariff Calculator', 'EV Charging', 'Meter Reading', 'Energy Insights', 'Asset Maintenance', 'Demand Response', 'Billing Statements']),
            (6, ARRAY['Claims Processing', 'Policy Admin', 'Quote Engine', 'Agent Portal', 'Underwriting Rules', 'Renewals', 'Broker API', 'Customer Self-Service', 'Fraud Screening', 'Document Vault', 'Premium Billing', 'Roadside Assistance']),
            (7, ARRAY['Publishing CMS', 'Paywall', 'Newsletter', 'Video Player', 'Podcast Feed', 'Ad Manager', 'Comments', 'Editorial Calendar', 'Photo Archive', 'Live Blog', 'Recommendations', 'Audience Analytics']),
            (8, ARRAY['Course Catalog', 'Learning Portal', 'Gradebook', 'Enrollment', 'Virtual Classroom', 'Quiz Engine', 'Certificates', 'Tutor Matching', 'Student Records', 'Assignment Submissions', 'Discussion Forums', 'Attendance Tracker']),
            (9, ARRAY['Production Planning', 'Quality Control', 'Machine Monitoring', 'Supplier Portal', 'Bill of Materials', 'Maintenance Scheduler', 'Shop Floor App', 'Inventory Control', 'Safety Reporting', 'Batch Tracking', 'Shift Handover', 'Purchase Orders']),
            (10, ARRAY['Booking Engine', 'Itinerary App', 'Hotel Search', 'Flight Status', 'Loyalty Miles', 'Travel Insurance', 'Car Rental', 'Group Bookings', 'Visa Assistant', 'Trip Reviews', 'Fare Alerts', 'Concierge Chat']),
            (11, ARRAY['Order Management', 'Delivery Tracker', 'Menu Builder', 'Supplier Orders', 'Cold Chain Monitor', 'Recipe Costing', 'Wholesale Portal', 'Route Dispatch', 'Allergen Labels', 'Stock Forecast', 'Restaurant App', 'Invoice Matching']),
            (12, ARRAY['Customer Portal', 'Plan Selector', 'Network Status', 'SIM Activation', 'Billing Platform', 'Number Porting', 'Field Installation', 'Roaming', 'Usage Dashboard', 'Support Desk', 'Device Shop', 'Fiber Coverage Map']),
            (13, ARRAY['Admin Console', 'Subscription Billing', 'Public API', 'Developer Portal', 'Onboarding Flow', 'Usage Analytics', 'Single Sign-On', 'Audit Logging', 'Feature Flags', 'Status Page', 'Help Center', 'Integrations Hub'])
        ) AS s(grp, vals)
        CROSS JOIN LATERAL unnest(s.vals) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'initiative', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Redesign', 'Cloud Migration', 'v2 Launch', 'Modernization', 'Performance Overhaul', 'Accessibility Audit', 'MVP', 'Localization',
            'Security Hardening', 'Integration', 'Rollout', 'Refactor', 'Mobile Support', 'Self-Service', 'Automation', 'Data Cleanup',
            'Observability', 'Cost Reduction', 'Pilot', 'Replatform', 'Compliance Update', 'Onboarding Revamp', 'API Upgrade', 'Beta',
            'Offline Mode', 'Reliability Sprint', 'Analytics', 'Consolidation', 'Multi-Region', 'UX Polish', 'Go-Live', 'Phase 2'
        ]) WITH ORDINALITY AS u(val);

        -- Task subjects: 24 per industry (indexes 0-23) plus 16 shared ones (indexes 24-39).
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'feature', s.grp, u.ordinality - 1, u.val
        FROM (VALUES
            (0, ARRAY['shipment labels', 'delivery windows', 'route optimization', 'barcode scanning', 'proof-of-delivery photos', 'carrier rates', 'pallet tracking', 'customs forms', 'dock appointments', 'driver check-in', 'ETA notifications', 'returns intake', 'fuel reports', 'load manifests', 'geofence alerts', 'damage claims',
                 'cold storage alerts', 'delivery signatures', 'shipment splitting', 'warehouse slots', 'pickup requests', 'carrier scorecards', 'cross-dock transfers', 'delivery exceptions']),
            (1, ARRAY['appointment reminders', 'lab result sharing', 'consent forms', 'prescription renewals', 'visit summaries', 'insurance cards', 'triage questionnaire', 'provider calendar', 'patient messaging', 'allergy list', 'discharge notes', 'video visits', 'copay estimates', 'care team view', 'waitlist', 'referral letters',
                 'patient intake', 'vital signs chart', 'immunization records', 'medication list', 'clinic hours', 'telehealth waiting room', 'lab orders', 'visit invoices']),
            (2, ARRAY['card freeze', 'transfer limits', 'loan calculator', 'statement download', 'KYC document upload', 'savings goals', 'recurring transfers', 'spending insights', 'PIN reset', 'overdraft alerts', 'beneficiary list', 'cheque deposit', 'credit limit requests', 'travel notices', 'account nicknames', 'interest summary',
                 'direct debits', 'foreign exchange rates', 'joint accounts', 'mortgage applications', 'card disputes', 'standing orders', 'tax certificates', 'push payment alerts']),
            (3, ARRAY['coupon codes', 'wish lists', 'product reviews', 'size guide', 'gift card balance', 'store pickup', 'stock alerts', 'abandoned cart emails', 'price matching', 'bundle offers', 'loyalty points', 'receipt lookup', 'product comparison', 'back-in-stock alerts', 'shelf labels', 'order tracking',
                 'gift wrapping', 'delivery slots', 'store locator', 'product filters', 'flash sales', 'return labels', 'pickup lockers', 'price drop alerts']),
            (4, ARRAY['design tokens', 'component previews', 'client approvals', 'feedback pins', 'asset tagging', 'version history', 'proposal templates', 'usability notes', 'color contrast checks', 'icon set', 'handoff specs', 'sprint summary', 'Figma import', 'review comments', 'style guide pages', 'prototype links',
                 'moodboards', 'client invoices', 'project timelines', 'retainer hours', 'design QA checklist', 'user interview notes', 'animation specs', 'case study pages']),
            (5, ARRAY['meter readings', 'outage reports', 'solar yield charts', 'tariff comparison', 'EV charger booking', 'usage alerts', 'payment plans', 'crew dispatch', 'asset inspections', 'peak hour pricing', 'carbon savings', 'maintenance tickets', 'moving home flow', 'smart thermostat link', 'energy tips', 'budget billing',
                 'direct debit setup', 'meter exchange booking', 'feed-in tariffs', 'battery storage view', 'home energy audit', 'green energy certificates', 'outage compensation', 'tariff switching']),
            (6, ARRAY['claim photos', 'quote comparison', 'policy documents', 'renewal reminders', 'premium installments', 'accident reports', 'coverage summary', 'beneficiary changes', 'underwriting notes', 'broker commissions', 'roadside requests', 'no-claims bonus', 'deductible options', 'adjuster scheduling', 'risk questionnaire', 'proof of insurance',
                 'pet cover', 'home inventory', 'claim status tracker', 'policy cancellation', 'multi-car discount', 'windscreen claims', 'travel cover', 'payment reminders']),
            (7, ARRAY['article drafts', 'paywall meter', 'newsletter signup', 'video captions', 'podcast chapters', 'ad slots', 'comment moderation', 'editorial calendar', 'photo credits', 'live updates', 'related articles', 'reading time', 'author pages', 'breaking news alerts', 'subscription offers', 'content tags',
                 'push alerts', 'print edition', 'video playlists', 'reader polls', 'corrections log', 'embargo dates', 'syndication feed', 'podcast transcripts']),
            (8, ARRAY['course enrollment', 'quiz timer', 'certificate download', 'grade export', 'lesson bookmarks', 'discussion threads', 'assignment uploads', 'attendance check-in', 'tutor booking', 'progress tracker', 'video lessons', 'rubric scoring', 'class roster', 'deadline reminders', 'plagiarism check', 'learning paths',
                 'parent portal', 'exam timetable', 'course reviews', 'scholarship applications', 'lesson notes', 'peer review', 'office hours', 'transcript requests']),
            (9, ARRAY['work orders', 'defect reports', 'machine alerts', 'batch traceability', 'supplier quotes', 'BOM revisions', 'preventive maintenance', 'shift notes', 'safety incidents', 'spare parts', 'scrap tracking', 'line efficiency', 'purchase approvals', 'calibration logs', 'material requests', 'label printing',
                 'tool tracking', 'production schedule', 'downtime reasons', 'quality audits', 'inbound inspections', 'packing lists', 'energy usage', 'operator training']),
            (10, ARRAY['seat selection', 'fare alerts', 'itinerary sharing', 'hotel filters', 'flight status updates', 'miles balance', 'booking changes', 'travel insurance add-on', 'car rental extras', 'group invoices', 'visa checklist', 'trip reviews', 'boarding passes', 'baggage add-on', 'cancellation refunds', 'destination guides',
                 'price calendar', 'loyalty upgrades', 'check-in reminders', 'multi-city search', 'refund vouchers', 'hotel reviews', 'airport transfers', 'travel documents']),
            (11, ARRAY['menu items', 'delivery slots', 'allergen labels', 'recipe costs', 'supplier orders', 'temperature alerts', 'wholesale pricing', 'standing orders', 'substitutions', 'stock forecast', 'driver routes', 'invoice matching', 'expiry tracking', 'nutrition facts', 'order cut-off times', 'credit notes',
                 'pallet returns', 'price lists', 'batch recalls', 'delivery notes', 'customer catalogs', 'minimum order rules', 'supplier certificates', 'waste reports']),
            (12, ARRAY['plan upgrades', 'data usage alerts', 'SIM activation', 'number porting', 'roaming packs', 'bill breakdown', 'outage notices', 'installation booking', 'device financing', 'coverage checker', 'eSIM download', 'family plans', 'top-ups', 'contract renewal', 'speed test', 'router setup',
                 'SIM swap', 'international calling', 'parental controls', 'bill disputes', 'loyalty discounts', '5G upgrade', 'home moves', 'voicemail settings']),
            (13, ARRAY['API keys', 'webhooks', 'SSO login', 'audit trail', 'feature flags', 'usage limits', 'team invitations', 'role management', 'billing plans', 'rate limiting', 'status page', 'data export', 'onboarding checklist', 'integration marketplace', 'two-factor login', 'sandbox accounts',
                 'SCIM provisioning', 'usage invoices', 'API changelog', 'workspace settings', 'trial extensions', 'IP allowlist', 'export scheduling', 'notification preferences'])
        ) AS s(grp, vals)
        CROSS JOIN LATERAL unnest(s.vals) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'feature', -1, 23 + ordinality, val FROM unnest(ARRAY[
            'CSV export', 'password reset', 'email notifications', 'saved filters', 'bulk edit', 'dark mode', 'activity feed', 'dashboard widgets',
            'profile settings', 'search suggestions', 'file uploads', 'language picker', 'session timeout', 'accessibility labels', 'keyboard shortcuts', 'PDF reports'
        ]) WITH ORDINALITY AS u(val);

        -- Task wording per role: 0 feature, 1 bug (val = title defect, detail = report wording), 2 chore.
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'verb', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Add', 'Build', 'Implement', 'Design', 'Enable', 'Support', 'Introduce', 'Prototype', 'Ship', 'Extend', 'Improve', 'Redesign'
        ]) WITH ORDINALITY AS u(val);
        INSERT INTO demo_names_catalog (kind, grp, idx, val, detail) VALUES
            ('verb', 1, 0, 'crash', 'crashes'), ('verb', 1, 1, 'wrong totals', 'wrong totals'),
            ('verb', 1, 2, 'timeout', 'timeouts'), ('verb', 1, 3, 'broken layout', 'a broken layout'),
            ('verb', 1, 4, 'duplicate entries', 'duplicate entries'), ('verb', 1, 5, 'missing translations', 'missing translations'),
            ('verb', 1, 6, 'slow loading', 'slow loading'), ('verb', 1, 7, 'validation error', 'validation errors'),
            ('verb', 1, 8, 'broken link', 'broken links'), ('verb', 1, 9, 'race condition', 'intermittent failures'),
            ('verb', 1, 10, 'memory leak', 'growing memory use'), ('verb', 1, 11, 'wrong sorting', 'wrong sorting');
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'verb', 2, ordinality - 1, val FROM unnest(ARRAY[
            'Upgrade dependencies of', 'Add unit tests for', 'Refactor', 'Document', 'Add monitoring to', 'Clean up logs in',
            'Remove dead code from', 'Add CI checks for', 'Improve error handling in', 'Review permissions of', 'Add metrics to', 'Archive old data from'
        ]) WITH ORDINALITY AS u(val);

        -- Time-entry lines per role; %1$s is the defect, %2$s the subject.
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'entry', s.grp, u.ordinality - 1, u.val
        FROM (VALUES
            (0, ARRAY['Implemented the main flow for %2$s', 'Wrote unit tests for %2$s', 'Addressed review comments on %2$s', 'Paired on %2$s edge cases',
                      'Updated the API contract for %2$s', 'Demoed %2$s to the product owner', 'Refined the %2$s UI copy', 'Opened the pull request for %2$s']),
            (1, ARRAY['Reproduced the %1$s in %2$s on staging', 'Investigated logs and traces for the %1$s', 'Found the root cause of the %1$s in %2$s', 'Implemented the fix for the %1$s',
                      'Added a regression test for %2$s', 'Verified the %2$s fix in QA', 'Discussed the %1$s impact with support', 'Deployed the %2$s hotfix']),
            (2, ARRAY['Updated %2$s dependencies and ran the test suite', 'Cleaned up %2$s configuration', 'Reviewed CI failures in %2$s', 'Wrote documentation for %2$s',
                      'Removed unused code from %2$s', 'Tuned %2$s dashboards and alerts', 'Reviewed %2$s access rules', 'Planned follow-up work for %2$s'])
        ) AS s(grp, vals)
        CROSS JOIN LATERAL unnest(s.vals) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'blocker', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Waiting on design sign-off for %s', 'Waiting on security review of %s', 'Missing production access for %s', 'Unclear acceptance criteria for %s',
            'Third-party API outage affecting %s', 'Staging environment down for %s', 'Pending legal approval for %s', 'Flaky end-to-end tests in %s',
            'Blocked by upstream release of %s', 'Key reviewer unavailable for %s'
        ]) WITH ORDINALITY AS u(val);
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'area', 0, ordinality - 1, val FROM unnest(ARRAY[
            'payments', 'authentication', 'reporting', 'search', 'notifications', 'checkout',
            'onboarding', 'data import', 'the mobile release', 'the API gateway', 'billing', 'analytics'
        ]) WITH ORDINALITY AS u(val);
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'note', 0, ordinality - 1, val FROM unnest(ARRAY[
            '%s. Raised in stand-up; an owner is following up.', '%s. Escalated to the project lead.',
            '%s. Work continues on other tasks meanwhile.', '%s. Revisit at the next planning session.'
        ]) WITH ORDINALITY AS u(val);

        ANALYZE demo_names_catalog;

        -- LIKE patterns for this script's own time entries and blocker notes (the templates contain no % or _).
        SELECT array_agg(replace(replace(val, '%1$s', '%'), '%2$s', '%') || '.') INTO entry_patterns FROM demo_names_catalog WHERE kind = 'entry';
        SELECT array_agg(replace(val, '%s', '%')) INTO note_patterns FROM demo_names_catalog WHERE kind = 'note';

        -- Organizations: brand stem x industry, a bijection for up to 840 generated rows.
        CREATE TEMP TABLE demo_names_org (id uuid PRIMARY KEY, generated boolean, industry int, name text, description text);
        INSERT INTO demo_names_org (id, generated)
        SELECT o."Id", regexp_replace(lower(btrim(o."Name")), '\s+', ' ', 'g') ~ hacker_name OR EXISTS (
                   SELECT 1 FROM demo_names_catalog s JOIN demo_names_catalog i ON i.kind = 'industry'
                   WHERE s.kind = 'stem' AND o."Name" = s.val || ' ' || i.val AND o."Description" LIKE i.detail || ' based in %.')
        FROM "Organizations" o;
        SELECT count(*) INTO overflow FROM demo_names_org WHERE generated;
        IF overflow > stem_count * industry_count THEN
            RAISE EXCEPTION 'Demo workspace names: % generated organizations exceed the % available names.', overflow, stem_count * industry_count;
        END IF;
        UPDATE demo_names_org m
        SET industry = (g.n / stem_count + g.n % stem_count) % industry_count,
            name = s.val || ' ' || i.val,
            description = i.detail || ' based in ' || c.val || '.'
        FROM (SELECT id, row_number() OVER (ORDER BY id) - 1 AS n FROM demo_names_org WHERE generated) g
        JOIN demo_names_catalog s ON s.kind = 'stem' AND s.idx = g.n % stem_count
        JOIN demo_names_catalog i ON i.kind = 'industry' AND i.idx = (g.n / stem_count + g.n % stem_count) % industry_count
        JOIN demo_names_catalog c ON c.kind = 'city' AND c.idx = g.n % 16
        WHERE g.id = m.id;
        UPDATE demo_names_org SET industry = abs(hashtext(id::text)::bigint) % industry_count WHERE NOT generated;
        ANALYZE demo_names_org;

        UPDATE "Organizations" t SET "Name" = m.name, "Description" = m.description
        FROM demo_names_org m
        WHERE m.id = t."Id" AND m.generated AND (t."Name", t."Description") IS DISTINCT FROM (m.name, m.description);
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format('Organizations=%s', changed);

        -- Projects: an industry product x initiative, unique within and across industries (the stride 7
        -- is coprime with 32, so each product gets distinct initiatives).
        CREATE TEMP TABLE demo_names_project (id uuid PRIMARY KEY, generated boolean, industry int, name text);
        INSERT INTO demo_names_project (id, generated, industry, name)
        SELECT p."Id",
               regexp_replace(lower(btrim(p."Name")), '\s+', ' ', 'g') ~ hacker_name OR p."Name" IN (
                   SELECT s.val || ' ' || i.val FROM demo_names_catalog s JOIN demo_names_catalog i ON i.kind = 'initiative' WHERE s.kind = 'system'),
               o.industry, p."Name"
        FROM "Projects" p JOIN demo_names_org o ON o.id = p."OrganizationId";
        SELECT count(*) INTO overflow FROM (
            SELECT industry FROM demo_names_project WHERE generated GROUP BY industry HAVING count(*) > systems_per_industry * initiative_count) x;
        IF overflow > 0 THEN
            RAISE EXCEPTION 'Demo workspace names: generated projects exceed the % names available per industry.', systems_per_industry * initiative_count;
        END IF;
        UPDATE demo_names_project m SET name = s.val || ' ' || i.val
        FROM (SELECT id, industry, row_number() OVER (PARTITION BY industry ORDER BY id) - 1 AS j FROM demo_names_project WHERE generated) g
        JOIN demo_names_catalog s ON s.kind = 'system' AND s.grp = g.industry AND s.idx = g.j % systems_per_industry
        JOIN demo_names_catalog i ON i.kind = 'initiative'
            AND i.idx = ((g.j / systems_per_industry) * 7 + (g.j % systems_per_industry) * 5 + g.industry * 3) % initiative_count
        WHERE g.id = m.id;
        ANALYZE demo_names_project;

        UPDATE "Projects" t SET "Name" = m.name FROM demo_names_project m
        WHERE m.id = t."Id" AND m.generated AND t."Name" IS DISTINCT FROM m.name;
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Projects=%s', changed);

        -- Generated workflows become the board columns in their order (legacy datasets number them from
        -- 2062); columns with any other name are kept.
        WITH ranked AS (
            SELECT "Id", row_number() OVER (ORDER BY "Order", "Id")::int AS position
            FROM "Workflows" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name)
        UPDATE "Workflows" t
        SET "Name" = CASE WHEN ranked.position <= cardinality(workflow_names) THEN workflow_names[ranked.position] ELSE 'Stage ' || ranked.position END
        FROM ranked WHERE ranked."Id" = t."Id";
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Workflows=%s', changed);

        -- Generated assignment types become Feature, Bug and Chore. Every type's name picks the task
        -- wording: bug-like names get bug reports, chore-like names maintenance, the rest (Feature, Story,
        -- Task...) features.
        SELECT count(*) INTO overflow FROM "AssignmentTypes" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name;
        IF overflow > cardinality(type_names) THEN
            RAISE EXCEPTION 'Demo workspace names: % generated assignment types exceed the % available names.', overflow, cardinality(type_names);
        END IF;
        WITH named AS (
            SELECT "Id", type_names[row_number() OVER (ORDER BY "Id")::int] AS name
            FROM "AssignmentTypes" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name)
        UPDATE "AssignmentTypes" t SET "Name" = named.name FROM named WHERE named."Id" = t."Id";
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', AssignmentTypes=%s', changed);
        CREATE TEMP TABLE demo_names_type (id uuid PRIMARY KEY, name text, role int);
        INSERT INTO demo_names_type
        SELECT "Id", "Name", CASE
            WHEN "Name" ~* '(bug|defect|fix|incident|issue|problem|erro|falha|defeito)' THEN 1
            WHEN "Name" ~* '(chore|maint|tech|debt|ops|support|refactor|manuten|suporte)' THEN 2
            ELSE 0 END
        FROM "AssignmentTypes";

        -- Impediments: blocker x area.
        CREATE TEMP TABLE demo_names_impediment (id uuid PRIMARY KEY, name text);
        INSERT INTO demo_names_impediment
        SELECT x."Id", format(b.val, a.val)
        FROM (SELECT "Id", row_number() OVER (ORDER BY "Id") - 1 AS n FROM "Impediments"
              WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name OR "Name" IN (
                  SELECT format(b.val, a.val) FROM demo_names_catalog b JOIN demo_names_catalog a ON a.kind = 'area' WHERE b.kind = 'blocker')) x
        JOIN demo_names_catalog b ON b.kind = 'blocker' AND b.idx = x.n % 10
        JOIN demo_names_catalog a ON a.kind = 'area' AND a.idx = (x.n / 10 + x.n % 10) % 12;
        SELECT count(*) INTO overflow FROM "Impediments" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name OR "Name" IN (
            SELECT format(b.val, a.val) FROM demo_names_catalog b JOIN demo_names_catalog a ON a.kind = 'area' WHERE b.kind = 'blocker');
        IF overflow > 120 THEN
            RAISE EXCEPTION 'Demo workspace names: % generated impediments exceed the 120 available names.', overflow;
        END IF;
        UPDATE "Impediments" t SET "Name" = m.name FROM demo_names_impediment m
        WHERE m.id = t."Id" AND t."Name" IS DISTINCT FROM m.name;
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Impediments=%s', changed);

        -- Tasks: wording by role; the subject comes from the project's industry or the shared pool.
        -- The stride 7 is coprime with 40, so names are unique within a project and type for up to 480 tasks.
        CREATE TEMP TABLE demo_names_task (
            id uuid PRIMARY KEY, project_id uuid, role int, hours int, has_entries boolean, scheduled boolean, k int, shift int,
            subject text, defect text, name text, description text,
            cur_start timestamptz, cur_end timestamptz, start_date timestamptz, end_date timestamptz, workflow_id uuid);
        INSERT INTO demo_names_task (id, project_id, role, hours, cur_start, cur_end, has_entries, scheduled, k, shift)
        SELECT x."Id", x."ProjectId", ty.role, x."AmountHours", x."StartDate", x."EndDate",
               EXISTS (SELECT 1 FROM "Appointments" e WHERE e."AssignmentId" = x."Id"),
               (x."StartDate" AT TIME ZONE 'UTC')::time = '09:00' AND (x."EndDate" AT TIME ZONE 'UTC')::time = '17:00',
               row_number() OVER (PARTITION BY x."ProjectId", x."AssignmentTypeId" ORDER BY x."Id") - 1,
               abs(hashtext(x."ProjectId"::text)::bigint) % features_per_project
        FROM "Assignments" x JOIN demo_names_type ty ON ty.id = x."AssignmentTypeId"
        WHERE regexp_replace(lower(btrim(x."Name")), '\s+', ' ', 'g') ~ hacker_name OR x."Description" LIKE ANY (task_patterns);
        SELECT count(*) INTO overflow FROM demo_names_task WHERE k >= verbs_per_role * features_per_project;
        IF overflow > 0 THEN
            RAISE EXCEPTION 'Demo workspace names: % generated tasks exceed the % names available per project and type.', overflow, verbs_per_role * features_per_project;
        END IF;
        UPDATE demo_names_task t
        SET subject = f.val, defect = v.val,
            name = CASE t.role WHEN 1 THEN 'Fix ' || v.val || ' in ' || f.val ELSE v.val || ' ' || f.val END,
            description = CASE t.role
                WHEN 0 THEN format('Deliver %s in %s. Done when it is covered by tests, reviewed and demoed to the product owner.', f.val, p.name)
                WHEN 1 THEN format('Users of %s report %s in %s. Reproduce it on staging, fix the root cause and add a regression test.', p.name, v.detail, f.val)
                ELSE format('Maintenance on %s for %s. No user-facing change expected; keep the build green.', f.val, p.name) END
        FROM demo_names_project p, demo_names_catalog v, demo_names_catalog f
        WHERE p.id = t.project_id
          AND v.kind = 'verb' AND v.grp = t.role AND v.idx = t.k % verbs_per_role
          AND f.kind = 'feature'
          AND f.idx = ((t.k / verbs_per_role) * 7 + (t.k % verbs_per_role) * 3 + t.shift) % features_per_project
          AND f.grp = CASE WHEN ((t.k / verbs_per_role) * 7 + (t.k % verbs_per_role) * 3 + t.shift) % features_per_project < 24 THEN p.industry ELSE -1 END;
        ANALYZE demo_names_task;

        -- The board: active columns in order. Blocked-style columns (blocked, on hold, waiting...) are
        -- not a stage; the done column is the last one named like done (else the last stage), and the
        -- columns before it are the stages a task passes through.
        SELECT string_agg("Name", ' | ' ORDER BY "Order", "Id") INTO board FROM "Workflows" WHERE "Active";
        SELECT "Id", "Name" INTO done_id, done_name FROM "Workflows"
        WHERE "Active" AND "Name" !~* blocked_column
        ORDER BY ("Name" ~* done_column) DESC, "Order" DESC, "Id" DESC LIMIT 1;
        SELECT array_agg(w."Id" ORDER BY w."Order", w."Id") INTO flow_ids
        FROM "Workflows" w JOIN "Workflows" d ON d."Id" = done_id
        WHERE w."Active" AND w."Name" !~* blocked_column AND (w."Order", w."Id") < (d."Order", d."Id");
        flow_columns := COALESCE(cardinality(flow_ids), 0);
        -- Set only by the DemoWorkspaceBoard migration: re-place already scheduled generated tasks once.
        realign := COALESCE(current_setting('cpnucleo.demo_realign_board', true), '') = 'on';

        -- Schedules for generated tasks that have none yet. Tasks with time entries are spread over the
        -- past 270 days (the latest still in flight), the others from 60 days ago to 90 days ahead; each
        -- is sized by its hours and put in the column its dates imply: the first stages before it
        -- starts, the later ones while it runs, the done column once it ends.
        IF flow_columns >= 1 THEN
            first_active := CASE WHEN flow_columns >= 4 THEN 3 WHEN flow_columns >= 2 THEN 2 ELSE 1 END;
            WITH placed AS (
                SELECT id, hours,
                       date_trunc('day', now(), 'UTC') + interval '9 hours'
                           + CASE WHEN has_entries THEN -270 ELSE -60 END * interval '1 day'
                           + floor((row_number() OVER (PARTITION BY project_id, has_entries ORDER BY id) - 1)
                                   * CASE WHEN has_entries THEN 267.0 ELSE 150.0 END
                                   / count(*) OVER (PARTITION BY project_id, has_entries)) * interval '1 day' AS start_date
                FROM demo_names_task WHERE NOT scheduled)
            UPDATE demo_names_task t
            SET start_date = placed.start_date,
                end_date = placed.start_date + (greatest(ceil(placed.hours / 4.0), 1) - 1) * interval '1 day' + interval '8 hours'
            FROM placed WHERE placed.id = t.id;
            UPDATE demo_names_task SET workflow_id = CASE
                WHEN COALESCE(end_date, cur_end) < now() THEN done_id
                WHEN COALESCE(start_date, cur_start) > now() + interval '30 days' THEN flow_ids[1]
                WHEN COALESCE(start_date, cur_start) > now() THEN flow_ids[CASE WHEN flow_columns >= 4 THEN 2 ELSE 1 END]
                ELSE flow_ids[least(flow_columns, first_active + floor(
                         extract(epoch FROM now() - COALESCE(start_date, cur_start))
                         / extract(epoch FROM COALESCE(end_date, cur_end) - COALESCE(start_date, cur_start))
                         * (flow_columns - first_active + 1))::int)] END
            WHERE start_date IS NOT NULL OR (realign AND scheduled);
        ELSIF EXISTS (SELECT 1 FROM demo_names_task WHERE NOT scheduled) THEN
            RAISE NOTICE 'Demo workspace names: task schedules kept because the board has no stage before its done column.';
        END IF;

        UPDATE "Assignments" x
        SET "Name" = t.name, "Description" = t.description,
            "StartDate" = COALESCE(t.start_date, x."StartDate"),
            "EndDate" = COALESCE(t.end_date, x."EndDate"),
            "WorkflowId" = COALESCE(t.workflow_id, x."WorkflowId")
        FROM demo_names_task t
        WHERE t.id = x."Id"
          AND (x."Name", x."Description", x."StartDate", x."EndDate", x."WorkflowId") IS DISTINCT FROM
              (t.name, t.description, COALESCE(t.start_date, x."StartDate"), COALESCE(t.end_date, x."EndDate"),
               COALESCE(t.workflow_id, x."WorkflowId"));
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Assignments=%s', changed);

        -- Time entries: a work-log line matching the task; newly scheduled tasks also get their entries
        -- dated inside the worked window.
        CREATE TEMP TABLE demo_names_entry (id uuid PRIMARY KEY, description text, keep_date timestamptz);
        INSERT INTO demo_names_entry
        SELECT e.id, format(c.val, t.defect, t.subject) || '.',
               CASE WHEN t.start_date IS NULL THEN e.keep_date
                    WHEN least(t.end_date, now()) <= t.start_date THEN t.start_date
                    ELSE least(greatest(
                             date_trunc('day', t.start_date + (least(t.end_date, now()) - t.start_date) * ((e.q + 1)::float8 / (e.c + 1)), 'UTC')
                                 + (9 + abs(hashtext(e.id::text)::bigint) % 8) * interval '1 hour',
                             t.start_date), least(t.end_date, now())) END
        FROM (SELECT "Id" AS id, "AssignmentId" AS task_id, "KeepDate" AS keep_date,
                     row_number() OVER (PARTITION BY "AssignmentId" ORDER BY "Id") - 1 AS q,
                     count(*) OVER (PARTITION BY "AssignmentId") AS c
              FROM "Appointments"
              WHERE "Description" IS NULL OR btrim("Description") = '' OR "Description" ~ hacker_phrase OR "Description" LIKE ANY (entry_patterns)) e
        JOIN demo_names_task t ON t.id = e.task_id
        JOIN demo_names_catalog c ON c.kind = 'entry' AND c.grp = t.role AND c.idx = e.q % 8;
        ANALYZE demo_names_entry;

        UPDATE "Appointments" x SET "Description" = e.description, "KeepDate" = e.keep_date
        FROM demo_names_entry e
        WHERE e.id = x."Id" AND (x."Description", x."KeepDate") IS DISTINCT FROM (e.description, e.keep_date);
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Appointments=%s', changed);

        -- Blocker notes repeat the impediment with a follow-up.
        WITH noted AS (
            SELECT x."Id", format(c.val, i."Name") AS description
            FROM (SELECT "Id", "ImpedimentId", row_number() OVER (ORDER BY "Id") - 1 AS n
                  FROM "AssignmentImpediments"
                  WHERE "Description" IS NULL OR btrim("Description") = '' OR "Description" ~ hacker_phrase OR "Description" LIKE ANY (note_patterns)) x
            JOIN "Impediments" i ON i."Id" = x."ImpedimentId"
            JOIN demo_names_catalog c ON c.kind = 'note' AND c.idx = x.n % 4)
        UPDATE "AssignmentImpediments" t SET "Description" = noted.description
        FROM noted WHERE noted."Id" = t."Id" AND t."Description" IS DISTINCT FROM noted.description;
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', AssignmentImpediments=%s', changed);

        -- Logins: first.last at the domain of the user's first organization (reserved .example TLD), for
        -- generated users only: learner-NNNNNN logins or the password hash the importer shares among all
        -- its fake users (people's salted hashes are unique).
        CREATE TEMP TABLE demo_names_user (id uuid PRIMARY KEY, local_part text, domain text, login text);
        INSERT INTO demo_names_user (id, local_part, domain)
        SELECT u."Id",
               COALESCE(NULLIF(regexp_replace(btrim(regexp_replace(lower(u."Name"), '[^a-z ]', '', 'g')), ' +', '.', 'g'), ''), 'member'),
               COALESCE((SELECT NULLIF(btrim(regexp_replace(lower(o."Name"), '[^a-z0-9]+', '-', 'g'), '-'), '')
                         FROM "UserProjects" up
                         JOIN "Projects" p ON p."Id" = up."ProjectId"
                         JOIN "Organizations" o ON o."Id" = p."OrganizationId"
                         WHERE up."UserId" = u."Id"
                         ORDER BY up."Active" DESC, up."Id" LIMIT 1), 'cpnucleo') || '.example'
        FROM "Users" u
        WHERE lower(btrim(u."Login")) <> demo_login
          AND (u."Login" ~ learner_login OR (u."Password", u."Salt") IN (
                  SELECT "Password", "Salt" FROM "Users" GROUP BY "Password", "Salt" HAVING count(*) >= shared_hash_minimum));
        CREATE TEMP TABLE demo_names_taken (login text PRIMARY KEY);
        INSERT INTO demo_names_taken
        SELECT DISTINCT lower(btrim(u."Login")) FROM "Users" u
        WHERE NOT EXISTS (SELECT 1 FROM demo_names_user g WHERE g.id = u."Id");
        ANALYZE demo_names_user;
        ANALYZE demo_names_taken;
        UPDATE demo_names_user g
        SET login = CASE WHEN c.rn = 1 AND t.login IS NULL
                         THEN c.local_part || chr(64) || c.domain
                         ELSE c.local_part || '.' || substr(md5(c.id::text), 1, 6) || chr(64) || c.domain END
        FROM (SELECT id, local_part, domain, row_number() OVER (PARTITION BY local_part, domain ORDER BY id) AS rn FROM demo_names_user) c
        LEFT JOIN demo_names_taken t ON t.login = c.local_part || chr(64) || c.domain
        WHERE c.id = g.id;
        -- Two phases: the login trigger checks uniqueness row by row, so logins swapping between
        -- generated users first move to placeholders no one else can hold.
        UPDATE "Users" t SET "Login" = 'renaming-' || t."Id" FROM demo_names_user g
        WHERE g.id = t."Id" AND t."Login" IS DISTINCT FROM g.login;
        GET DIAGNOSTICS changed = ROW_COUNT;
        UPDATE "Users" t SET "Login" = g.login FROM demo_names_user g
        WHERE g.id = t."Id" AND t."Login" = 'renaming-' || t."Id";
        summary := summary || format(', Users=%s', changed);

        RAISE NOTICE 'Demo workspace names: board columns [%], done column [%], type wording [%]', COALESCE(board, ''), COALESCE(done_name, ''),
            COALESCE((SELECT string_agg(name || '=' || (ARRAY['feature', 'bug', 'chore'])[role + 1], ', ' ORDER BY name) FROM demo_names_type), '');
        DROP TABLE pg_temp.demo_names_catalog, pg_temp.demo_names_org, pg_temp.demo_names_project, pg_temp.demo_names_type,
            pg_temp.demo_names_impediment, pg_temp.demo_names_task, pg_temp.demo_names_entry, pg_temp.demo_names_user,
            pg_temp.demo_names_taken;
        RAISE NOTICE 'Demo workspace names: %', summary;
    END
    $demo_workspace_names$;

    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    CREATE INDEX "IX_Organizations_Name_Trgm" ON "Organizations" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    CREATE INDEX "IX_Organizations_Description_Trgm" ON "Organizations" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    CREATE INDEX "IX_Projects_Name_Trgm" ON "Projects" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    CREATE INDEX "IX_Workflows_Name_Trgm" ON "Workflows" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    CREATE INDEX "IX_AssignmentTypes_Name_Trgm" ON "AssignmentTypes" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    CREATE INDEX "IX_Impediments_Name_Trgm" ON "Impediments" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    CREATE INDEX "IX_Users_Name_Trgm" ON "Users" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    CREATE INDEX "IX_Users_Login_Trgm" ON "Users" USING gin ("Login" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    CREATE INDEX "IX_Assignments_Name_Trgm" ON "Assignments" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    CREATE INDEX "IX_Assignments_Description_Trgm" ON "Assignments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    CREATE INDEX "IX_Appointments_Description_Trgm" ON "Appointments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    CREATE INDEX "IX_AssignmentImpediments_Description_Trgm" ON "AssignmentImpediments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000200_DemoWorkspaceNearMisses') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261009000200_DemoWorkspaceNearMisses', '11.0.1');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    DROP INDEX "IX_Organizations_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    DROP INDEX "IX_Organizations_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    DROP INDEX "IX_Projects_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    DROP INDEX "IX_Workflows_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    DROP INDEX "IX_AssignmentTypes_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    DROP INDEX "IX_Impediments_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    DROP INDEX "IX_Users_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    DROP INDEX "IX_Users_Login_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    DROP INDEX "IX_Assignments_Name_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    DROP INDEX "IX_Assignments_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    DROP INDEX "IX_Appointments_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    DROP INDEX "IX_AssignmentImpediments_Description_Trgm";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    -- Rewrites the Bogus-generated demo dataset into a coherent project workspace: industry companies,
    -- their products and initiatives, feature/bug/chore tasks with matching time entries and blocker
    -- notes, readable logins, and task schedules whose board column follows their dates.
    --
    -- Generated rows are recognised by their text: Bogus Hacker names ("monitor transmitting back-end",
    -- in any letter case and spacing, even with words appended), Hacker.Phrase and blank legacy
    -- descriptions, "learner-NNNNNN" logins, the one password hash the importer gives every fake user,
    -- and this script's own catalog names and sentence templates. Its own
    -- output is recomputed deterministically, so a newer version (or a run that sees more of the dataset)
    -- converges every generated row and a repeated run changes nothing. Rows people created, the demo
    -- account, Ids, relations, Active, DeletedAt, CreatedAt and UpdatedAt are never changed; board
    -- columns and assignment types keep any name that isn't generated. Schedules are only set for tasks
    -- that don't have one yet, and their column follows the active board columns in order.
    --
    -- One statement, so it is atomic with or without an explicit transaction. It runs at the end of
    -- FakeDataCsvImporter, through the DemoWorkspaceNames data migrations, as the legacy compose.yaml
    -- init script, and by hand through scripts/apply-demo-workspace-names.sh. Keep
    -- docker-entrypoint-initdb.d/004-demo-workspace-names.sql identical to this file.
    DO $demo_workspace_names$
    DECLARE
        hacker_name constant text := '^(alarm|application|array|bandwidth|bus|capacitor|card|circuit|driver|feed|firewall|hard drive|interface|matrix|microchip|monitor|panel|pixel|port|program|protocol|sensor|system|transmitter) (backing up|bypassing|calculating|compressing|connecting|copying|generating|hacking|indexing|navigating|overriding|parsing|programming|quantifying|synthesizing|transmitting) (1080p|auxiliary|back-end|bluetooth|cross-platform|digital|haptic|mobile|multi-byte|neural|online|open-source|optical|primary|redundant|solid state|virtual|wireless)( .+)?$';
        hacker_phrase constant text := '^(If we |We need to |Try to |You can''t |Use the |The |I''ll |[a-z]+ing (up )?the ).*!$';
        -- LIKE patterns for this script's own task descriptions (plain matching keeps the scan cheap).
        task_patterns constant text[] := ARRAY[
            'Deliver % in %. Done when it is covered by tests, reviewed and demoed to the product owner.',
            'Users of % report % in %. Reproduce it on staging, fix the root cause and add a regression test.',
            'Maintenance on % for %. No user-facing change expected; keep the build green.'];
        learner_login constant text := '^learner-[0-9]+$';
        demo_login constant text := 'demo@cpnucleo.local';
        shared_hash_minimum constant int := 50;
        stem_count constant int := 60;
        industry_count constant int := 14;
        systems_per_industry constant int := 12;
        initiative_count constant int := 32;
        verbs_per_role constant int := 12;
        features_per_project constant int := 40;
        workflow_names constant text[] := ARRAY['Backlog', 'To Do', 'In Progress', 'In Review', 'Testing', 'Done'];
        type_names constant text[] := ARRAY['Feature', 'Bug', 'Chore', 'Spike', 'Support', 'Research'];
        entry_patterns text[];
        note_patterns text[];
        blocked_column constant text := '(block|on hold|hold|waiting|imped|parked|stuck|bloque|aguard|espera)';
        done_column constant text := '(done|closed|complete|shipped|resolved|finished|released|deployed|conclu|feito|pronto|entregue)';
        flow_ids uuid[];
        flow_columns int;
        done_id uuid;
        done_name text;
        first_active int;
        realign boolean;
        overflow bigint;
        changed bigint;
        summary text := '';
        board text;
    BEGIN
        IF to_regclass('public."Assignments"') IS NULL OR to_regclass('public."Users"') IS NULL THEN
            RAISE NOTICE 'Demo workspace names skipped: the Cpnucleo schema does not exist.';
            RETURN;
        END IF;

        -- Catalogs: (kind, group, index, value, detail).
        CREATE TEMP TABLE demo_names_catalog (kind text, grp int, idx int, val text, detail text);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'stem', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Northwind', 'Blue Harbor', 'Cedar Ridge', 'Atlas', 'Lumen', 'Brightwave', 'Ironbridge', 'Silver Pine', 'Redwood', 'Clearpath',
            'Summit', 'Harborview', 'Oakline', 'Polaris', 'Riverstone', 'Greenfield', 'Skyline', 'Bluefin', 'Copperleaf', 'Evergreen',
            'Maple Street', 'Highland', 'Starling', 'Westgate', 'Granite Peak', 'Sunfield', 'Driftwood', 'Pinecrest', 'Meridian', 'Lakeshore',
            'Falcon', 'Horizon', 'Keystone', 'Larkspur', 'Moonstone', 'Nimbus', 'Orchard', 'Pioneer', 'Quarry Lane', 'Rosewood',
            'Sterling', 'Tidewater', 'Unity', 'Vantage', 'Willow Creek', 'Zenith', 'Amberly', 'Bayside', 'Crescent', 'Dovetail',
            'Elmstead', 'Foxglove', 'Goldcrest', 'Hollowbrook', 'Indigo', 'Juniper', 'Kestrel', 'Lighthouse', 'Mosaic', 'Northstar'
        ]) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'city', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Lisbon', 'Porto', 'São Paulo', 'Curitiba', 'Austin', 'Denver', 'Toronto', 'Dublin',
            'Berlin', 'Amsterdam', 'Madrid', 'Lyon', 'Kraków', 'Cape Town', 'Singapore', 'Sydney'
        ]) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val, detail) VALUES
            ('industry', 0, 0, 'Logistics', 'Freight and last-mile delivery operator'),
            ('industry', 0, 1, 'Health', 'Network of outpatient clinics'),
            ('industry', 0, 2, 'Bank', 'Regional retail bank'),
            ('industry', 0, 3, 'Retail', 'Omnichannel retail chain'),
            ('industry', 0, 4, 'Labs', 'Product design and software studio'),
            ('industry', 0, 5, 'Energy', 'Renewable energy provider'),
            ('industry', 0, 6, 'Insurance', 'Home and auto insurer'),
            ('industry', 0, 7, 'Media', 'Digital publishing group'),
            ('industry', 0, 8, 'Education', 'Online learning platform'),
            ('industry', 0, 9, 'Manufacturing', 'Industrial parts manufacturer'),
            ('industry', 0, 10, 'Travel', 'Travel booking agency'),
            ('industry', 0, 11, 'Foods', 'Food distribution company'),
            ('industry', 0, 12, 'Telecom', 'Broadband and mobile carrier'),
            ('industry', 0, 13, 'Software', 'B2B SaaS company');

        -- Products per industry (disjoint, so project names are unique across industries).
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'system', s.grp, u.ordinality - 1, u.val
        FROM (VALUES
            (0, ARRAY['Shipment Tracking', 'Route Planner', 'Warehouse Scanner App', 'Fleet Dashboard', 'Carrier Portal', 'Dock Scheduling', 'Freight Quotes', 'Customs Filing', 'Proof of Delivery', 'Returns Hub', 'Load Optimizer', 'Driver App']),
            (1, ARRAY['Patient Records', 'Appointment Scheduling', 'Telehealth', 'Lab Results', 'Prescription Refills', 'Patient Portal', 'Clinic Billing', 'Care Plans', 'Nurse Rostering', 'Insurance Verification', 'Vaccination Registry', 'Referral Management']),
            (2, ARRAY['Mobile Banking', 'Loan Origination', 'Card Management', 'Fraud Monitoring', 'Open Banking API', 'Branch Booking', 'KYC Onboarding', 'Statement Archive', 'Savings Goals', 'Wire Transfers', 'Credit Scoring', 'ATM Locator']),
            (3, ARRAY['Online Store', 'Checkout', 'Loyalty Program', 'Store Inventory', 'Click and Collect', 'Product Catalog', 'Gift Cards', 'Price Labels', 'Returns Portal', 'Customer Reviews', 'Promotions Engine', 'Point of Sale']),
            (4, ARRAY['Design System', 'Prototype Studio', 'Client Portal', 'Time Tracking', 'Asset Library', 'Feedback Board', 'Proposal Builder', 'Usability Lab', 'Component Docs', 'Sprint Reports', 'Brand Guidelines', 'Mockup Reviews']),
            (5, ARRAY['Smart Meter Portal', 'Outage Map', 'Solar Monitoring', 'Field Crew App', 'Grid Analytics', 'Tariff Calculator', 'EV Charging', 'Meter Reading', 'Energy Insights', 'Asset Maintenance', 'Demand Response', 'Billing Statements']),
            (6, ARRAY['Claims Processing', 'Policy Admin', 'Quote Engine', 'Agent Portal', 'Underwriting Rules', 'Renewals', 'Broker API', 'Customer Self-Service', 'Fraud Screening', 'Document Vault', 'Premium Billing', 'Roadside Assistance']),
            (7, ARRAY['Publishing CMS', 'Paywall', 'Newsletter', 'Video Player', 'Podcast Feed', 'Ad Manager', 'Comments', 'Editorial Calendar', 'Photo Archive', 'Live Blog', 'Recommendations', 'Audience Analytics']),
            (8, ARRAY['Course Catalog', 'Learning Portal', 'Gradebook', 'Enrollment', 'Virtual Classroom', 'Quiz Engine', 'Certificates', 'Tutor Matching', 'Student Records', 'Assignment Submissions', 'Discussion Forums', 'Attendance Tracker']),
            (9, ARRAY['Production Planning', 'Quality Control', 'Machine Monitoring', 'Supplier Portal', 'Bill of Materials', 'Maintenance Scheduler', 'Shop Floor App', 'Inventory Control', 'Safety Reporting', 'Batch Tracking', 'Shift Handover', 'Purchase Orders']),
            (10, ARRAY['Booking Engine', 'Itinerary App', 'Hotel Search', 'Flight Status', 'Loyalty Miles', 'Travel Insurance', 'Car Rental', 'Group Bookings', 'Visa Assistant', 'Trip Reviews', 'Fare Alerts', 'Concierge Chat']),
            (11, ARRAY['Order Management', 'Delivery Tracker', 'Menu Builder', 'Supplier Orders', 'Cold Chain Monitor', 'Recipe Costing', 'Wholesale Portal', 'Route Dispatch', 'Allergen Labels', 'Stock Forecast', 'Restaurant App', 'Invoice Matching']),
            (12, ARRAY['Customer Portal', 'Plan Selector', 'Network Status', 'SIM Activation', 'Billing Platform', 'Number Porting', 'Field Installation', 'Roaming', 'Usage Dashboard', 'Support Desk', 'Device Shop', 'Fiber Coverage Map']),
            (13, ARRAY['Admin Console', 'Subscription Billing', 'Public API', 'Developer Portal', 'Onboarding Flow', 'Usage Analytics', 'Single Sign-On', 'Audit Logging', 'Feature Flags', 'Status Page', 'Help Center', 'Integrations Hub'])
        ) AS s(grp, vals)
        CROSS JOIN LATERAL unnest(s.vals) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'initiative', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Redesign', 'Cloud Migration', 'v2 Launch', 'Modernization', 'Performance Overhaul', 'Accessibility Audit', 'MVP', 'Localization',
            'Security Hardening', 'Integration', 'Rollout', 'Refactor', 'Mobile Support', 'Self-Service', 'Automation', 'Data Cleanup',
            'Observability', 'Cost Reduction', 'Pilot', 'Replatform', 'Compliance Update', 'Onboarding Revamp', 'API Upgrade', 'Beta',
            'Offline Mode', 'Reliability Sprint', 'Analytics', 'Consolidation', 'Multi-Region', 'UX Polish', 'Go-Live', 'Phase 2'
        ]) WITH ORDINALITY AS u(val);

        -- Task subjects: 24 per industry (indexes 0-23) plus 16 shared ones (indexes 24-39).
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'feature', s.grp, u.ordinality - 1, u.val
        FROM (VALUES
            (0, ARRAY['shipment labels', 'delivery windows', 'route optimization', 'barcode scanning', 'proof-of-delivery photos', 'carrier rates', 'pallet tracking', 'customs forms', 'dock appointments', 'driver check-in', 'ETA notifications', 'returns intake', 'fuel reports', 'load manifests', 'geofence alerts', 'damage claims',
                 'cold storage alerts', 'delivery signatures', 'shipment splitting', 'warehouse slots', 'pickup requests', 'carrier scorecards', 'cross-dock transfers', 'delivery exceptions']),
            (1, ARRAY['appointment reminders', 'lab result sharing', 'consent forms', 'prescription renewals', 'visit summaries', 'insurance cards', 'triage questionnaire', 'provider calendar', 'patient messaging', 'allergy list', 'discharge notes', 'video visits', 'copay estimates', 'care team view', 'waitlist', 'referral letters',
                 'patient intake', 'vital signs chart', 'immunization records', 'medication list', 'clinic hours', 'telehealth waiting room', 'lab orders', 'visit invoices']),
            (2, ARRAY['card freeze', 'transfer limits', 'loan calculator', 'statement download', 'KYC document upload', 'savings goals', 'recurring transfers', 'spending insights', 'PIN reset', 'overdraft alerts', 'beneficiary list', 'cheque deposit', 'credit limit requests', 'travel notices', 'account nicknames', 'interest summary',
                 'direct debits', 'foreign exchange rates', 'joint accounts', 'mortgage applications', 'card disputes', 'standing orders', 'tax certificates', 'push payment alerts']),
            (3, ARRAY['coupon codes', 'wish lists', 'product reviews', 'size guide', 'gift card balance', 'store pickup', 'stock alerts', 'abandoned cart emails', 'price matching', 'bundle offers', 'loyalty points', 'receipt lookup', 'product comparison', 'back-in-stock alerts', 'shelf labels', 'order tracking',
                 'gift wrapping', 'delivery slots', 'store locator', 'product filters', 'flash sales', 'return labels', 'pickup lockers', 'price drop alerts']),
            (4, ARRAY['design tokens', 'component previews', 'client approvals', 'feedback pins', 'asset tagging', 'version history', 'proposal templates', 'usability notes', 'color contrast checks', 'icon set', 'handoff specs', 'sprint summary', 'Figma import', 'review comments', 'style guide pages', 'prototype links',
                 'moodboards', 'client invoices', 'project timelines', 'retainer hours', 'design QA checklist', 'user interview notes', 'animation specs', 'case study pages']),
            (5, ARRAY['meter readings', 'outage reports', 'solar yield charts', 'tariff comparison', 'EV charger booking', 'usage alerts', 'payment plans', 'crew dispatch', 'asset inspections', 'peak hour pricing', 'carbon savings', 'maintenance tickets', 'moving home flow', 'smart thermostat link', 'energy tips', 'budget billing',
                 'direct debit setup', 'meter exchange booking', 'feed-in tariffs', 'battery storage view', 'home energy audit', 'green energy certificates', 'outage compensation', 'tariff switching']),
            (6, ARRAY['claim photos', 'quote comparison', 'policy documents', 'renewal reminders', 'premium installments', 'accident reports', 'coverage summary', 'beneficiary changes', 'underwriting notes', 'broker commissions', 'roadside requests', 'no-claims bonus', 'deductible options', 'adjuster scheduling', 'risk questionnaire', 'proof of insurance',
                 'pet cover', 'home inventory', 'claim status tracker', 'policy cancellation', 'multi-car discount', 'windscreen claims', 'travel cover', 'payment reminders']),
            (7, ARRAY['article drafts', 'paywall meter', 'newsletter signup', 'video captions', 'podcast chapters', 'ad slots', 'comment moderation', 'editorial calendar', 'photo credits', 'live updates', 'related articles', 'reading time', 'author pages', 'breaking news alerts', 'subscription offers', 'content tags',
                 'push alerts', 'print edition', 'video playlists', 'reader polls', 'corrections log', 'embargo dates', 'syndication feed', 'podcast transcripts']),
            (8, ARRAY['course enrollment', 'quiz timer', 'certificate download', 'grade export', 'lesson bookmarks', 'discussion threads', 'assignment uploads', 'attendance check-in', 'tutor booking', 'progress tracker', 'video lessons', 'rubric scoring', 'class roster', 'deadline reminders', 'plagiarism check', 'learning paths',
                 'parent portal', 'exam timetable', 'course reviews', 'scholarship applications', 'lesson notes', 'peer review', 'office hours', 'transcript requests']),
            (9, ARRAY['work orders', 'defect reports', 'machine alerts', 'batch traceability', 'supplier quotes', 'BOM revisions', 'preventive maintenance', 'shift notes', 'safety incidents', 'spare parts', 'scrap tracking', 'line efficiency', 'purchase approvals', 'calibration logs', 'material requests', 'label printing',
                 'tool tracking', 'production schedule', 'downtime reasons', 'quality audits', 'inbound inspections', 'packing lists', 'energy usage', 'operator training']),
            (10, ARRAY['seat selection', 'fare alerts', 'itinerary sharing', 'hotel filters', 'flight status updates', 'miles balance', 'booking changes', 'travel insurance add-on', 'car rental extras', 'group invoices', 'visa checklist', 'trip reviews', 'boarding passes', 'baggage add-on', 'cancellation refunds', 'destination guides',
                 'price calendar', 'loyalty upgrades', 'check-in reminders', 'multi-city search', 'refund vouchers', 'hotel reviews', 'airport transfers', 'travel documents']),
            (11, ARRAY['menu items', 'delivery slots', 'allergen labels', 'recipe costs', 'supplier orders', 'temperature alerts', 'wholesale pricing', 'standing orders', 'substitutions', 'stock forecast', 'driver routes', 'invoice matching', 'expiry tracking', 'nutrition facts', 'order cut-off times', 'credit notes',
                 'pallet returns', 'price lists', 'batch recalls', 'delivery notes', 'customer catalogs', 'minimum order rules', 'supplier certificates', 'waste reports']),
            (12, ARRAY['plan upgrades', 'data usage alerts', 'SIM activation', 'number porting', 'roaming packs', 'bill breakdown', 'outage notices', 'installation booking', 'device financing', 'coverage checker', 'eSIM download', 'family plans', 'top-ups', 'contract renewal', 'speed test', 'router setup',
                 'SIM swap', 'international calling', 'parental controls', 'bill disputes', 'loyalty discounts', '5G upgrade', 'home moves', 'voicemail settings']),
            (13, ARRAY['API keys', 'webhooks', 'SSO login', 'audit trail', 'feature flags', 'usage limits', 'team invitations', 'role management', 'billing plans', 'rate limiting', 'status page', 'data export', 'onboarding checklist', 'integration marketplace', 'two-factor login', 'sandbox accounts',
                 'SCIM provisioning', 'usage invoices', 'API changelog', 'workspace settings', 'trial extensions', 'IP allowlist', 'export scheduling', 'notification preferences'])
        ) AS s(grp, vals)
        CROSS JOIN LATERAL unnest(s.vals) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'feature', -1, 23 + ordinality, val FROM unnest(ARRAY[
            'CSV export', 'password reset', 'email notifications', 'saved filters', 'bulk edit', 'dark mode', 'activity feed', 'dashboard widgets',
            'profile settings', 'search suggestions', 'file uploads', 'language picker', 'session timeout', 'accessibility labels', 'keyboard shortcuts', 'PDF reports'
        ]) WITH ORDINALITY AS u(val);

        -- Task wording per role: 0 feature, 1 bug (val = title defect, detail = report wording), 2 chore.
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'verb', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Add', 'Build', 'Implement', 'Design', 'Enable', 'Support', 'Introduce', 'Prototype', 'Ship', 'Extend', 'Improve', 'Redesign'
        ]) WITH ORDINALITY AS u(val);
        INSERT INTO demo_names_catalog (kind, grp, idx, val, detail) VALUES
            ('verb', 1, 0, 'crash', 'crashes'), ('verb', 1, 1, 'wrong totals', 'wrong totals'),
            ('verb', 1, 2, 'timeout', 'timeouts'), ('verb', 1, 3, 'broken layout', 'a broken layout'),
            ('verb', 1, 4, 'duplicate entries', 'duplicate entries'), ('verb', 1, 5, 'missing translations', 'missing translations'),
            ('verb', 1, 6, 'slow loading', 'slow loading'), ('verb', 1, 7, 'validation error', 'validation errors'),
            ('verb', 1, 8, 'broken link', 'broken links'), ('verb', 1, 9, 'race condition', 'intermittent failures'),
            ('verb', 1, 10, 'memory leak', 'growing memory use'), ('verb', 1, 11, 'wrong sorting', 'wrong sorting');
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'verb', 2, ordinality - 1, val FROM unnest(ARRAY[
            'Upgrade dependencies of', 'Add unit tests for', 'Refactor', 'Document', 'Add monitoring to', 'Clean up logs in',
            'Remove dead code from', 'Add CI checks for', 'Improve error handling in', 'Review permissions of', 'Add metrics to', 'Archive old data from'
        ]) WITH ORDINALITY AS u(val);

        -- Time-entry lines per role; %1$s is the defect, %2$s the subject.
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'entry', s.grp, u.ordinality - 1, u.val
        FROM (VALUES
            (0, ARRAY['Implemented the main flow for %2$s', 'Wrote unit tests for %2$s', 'Addressed review comments on %2$s', 'Paired on %2$s edge cases',
                      'Updated the API contract for %2$s', 'Demoed %2$s to the product owner', 'Refined the %2$s UI copy', 'Opened the pull request for %2$s']),
            (1, ARRAY['Reproduced the %1$s in %2$s on staging', 'Investigated logs and traces for the %1$s', 'Found the root cause of the %1$s in %2$s', 'Implemented the fix for the %1$s',
                      'Added a regression test for %2$s', 'Verified the %2$s fix in QA', 'Discussed the %1$s impact with support', 'Deployed the %2$s hotfix']),
            (2, ARRAY['Updated %2$s dependencies and ran the test suite', 'Cleaned up %2$s configuration', 'Reviewed CI failures in %2$s', 'Wrote documentation for %2$s',
                      'Removed unused code from %2$s', 'Tuned %2$s dashboards and alerts', 'Reviewed %2$s access rules', 'Planned follow-up work for %2$s'])
        ) AS s(grp, vals)
        CROSS JOIN LATERAL unnest(s.vals) WITH ORDINALITY AS u(val);

        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'blocker', 0, ordinality - 1, val FROM unnest(ARRAY[
            'Waiting on design sign-off for %s', 'Waiting on security review of %s', 'Missing production access for %s', 'Unclear acceptance criteria for %s',
            'Third-party API outage affecting %s', 'Staging environment down for %s', 'Pending legal approval for %s', 'Flaky end-to-end tests in %s',
            'Blocked by upstream release of %s', 'Key reviewer unavailable for %s'
        ]) WITH ORDINALITY AS u(val);
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'area', 0, ordinality - 1, val FROM unnest(ARRAY[
            'payments', 'authentication', 'reporting', 'search', 'notifications', 'checkout',
            'onboarding', 'data import', 'the mobile release', 'the API gateway', 'billing', 'analytics'
        ]) WITH ORDINALITY AS u(val);
        INSERT INTO demo_names_catalog (kind, grp, idx, val)
        SELECT 'note', 0, ordinality - 1, val FROM unnest(ARRAY[
            '%s. Raised in stand-up; an owner is following up.', '%s. Escalated to the project lead.',
            '%s. Work continues on other tasks meanwhile.', '%s. Revisit at the next planning session.'
        ]) WITH ORDINALITY AS u(val);

        ANALYZE demo_names_catalog;

        -- LIKE patterns for this script's own time entries and blocker notes (the templates contain no % or _).
        SELECT array_agg(replace(replace(val, '%1$s', '%'), '%2$s', '%') || '.') INTO entry_patterns FROM demo_names_catalog WHERE kind = 'entry';
        SELECT array_agg(replace(val, '%s', '%')) INTO note_patterns FROM demo_names_catalog WHERE kind = 'note';

        -- Organizations: brand stem x industry, a bijection for up to 840 generated rows.
        CREATE TEMP TABLE demo_names_org (id uuid PRIMARY KEY, generated boolean, industry int, name text, description text);
        INSERT INTO demo_names_org (id, generated)
        SELECT o."Id", regexp_replace(lower(btrim(o."Name")), '\s+', ' ', 'g') ~ hacker_name OR EXISTS (
                   SELECT 1 FROM demo_names_catalog s JOIN demo_names_catalog i ON i.kind = 'industry'
                   WHERE s.kind = 'stem' AND o."Name" = s.val || ' ' || i.val AND o."Description" LIKE i.detail || ' based in %.')
        FROM "Organizations" o;
        SELECT count(*) INTO overflow FROM demo_names_org WHERE generated;
        IF overflow > stem_count * industry_count THEN
            RAISE EXCEPTION 'Demo workspace names: % generated organizations exceed the % available names.', overflow, stem_count * industry_count;
        END IF;
        UPDATE demo_names_org m
        SET industry = (g.n / stem_count + g.n % stem_count) % industry_count,
            name = s.val || ' ' || i.val,
            description = i.detail || ' based in ' || c.val || '.'
        FROM (SELECT id, row_number() OVER (ORDER BY id) - 1 AS n FROM demo_names_org WHERE generated) g
        JOIN demo_names_catalog s ON s.kind = 'stem' AND s.idx = g.n % stem_count
        JOIN demo_names_catalog i ON i.kind = 'industry' AND i.idx = (g.n / stem_count + g.n % stem_count) % industry_count
        JOIN demo_names_catalog c ON c.kind = 'city' AND c.idx = g.n % 16
        WHERE g.id = m.id;
        UPDATE demo_names_org SET industry = abs(hashtext(id::text)::bigint) % industry_count WHERE NOT generated;
        ANALYZE demo_names_org;

        UPDATE "Organizations" t SET "Name" = m.name, "Description" = m.description
        FROM demo_names_org m
        WHERE m.id = t."Id" AND m.generated AND (t."Name", t."Description") IS DISTINCT FROM (m.name, m.description);
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format('Organizations=%s', changed);

        -- Projects: an industry product x initiative, unique within and across industries (the stride 7
        -- is coprime with 32, so each product gets distinct initiatives).
        CREATE TEMP TABLE demo_names_project (id uuid PRIMARY KEY, generated boolean, industry int, name text);
        INSERT INTO demo_names_project (id, generated, industry, name)
        SELECT p."Id",
               regexp_replace(lower(btrim(p."Name")), '\s+', ' ', 'g') ~ hacker_name OR p."Name" IN (
                   SELECT s.val || ' ' || i.val FROM demo_names_catalog s JOIN demo_names_catalog i ON i.kind = 'initiative' WHERE s.kind = 'system'),
               o.industry, p."Name"
        FROM "Projects" p JOIN demo_names_org o ON o.id = p."OrganizationId";
        SELECT count(*) INTO overflow FROM (
            SELECT industry FROM demo_names_project WHERE generated GROUP BY industry HAVING count(*) > systems_per_industry * initiative_count) x;
        IF overflow > 0 THEN
            RAISE EXCEPTION 'Demo workspace names: generated projects exceed the % names available per industry.', systems_per_industry * initiative_count;
        END IF;
        UPDATE demo_names_project m SET name = s.val || ' ' || i.val
        FROM (SELECT id, industry, row_number() OVER (PARTITION BY industry ORDER BY id) - 1 AS j FROM demo_names_project WHERE generated) g
        JOIN demo_names_catalog s ON s.kind = 'system' AND s.grp = g.industry AND s.idx = g.j % systems_per_industry
        JOIN demo_names_catalog i ON i.kind = 'initiative'
            AND i.idx = ((g.j / systems_per_industry) * 7 + (g.j % systems_per_industry) * 5 + g.industry * 3) % initiative_count
        WHERE g.id = m.id;
        ANALYZE demo_names_project;

        UPDATE "Projects" t SET "Name" = m.name FROM demo_names_project m
        WHERE m.id = t."Id" AND m.generated AND t."Name" IS DISTINCT FROM m.name;
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Projects=%s', changed);

        -- Generated workflows become the board columns in their order (legacy datasets number them from
        -- 2062); columns with any other name are kept.
        WITH ranked AS (
            SELECT "Id", row_number() OVER (ORDER BY "Order", "Id")::int AS position
            FROM "Workflows" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name)
        UPDATE "Workflows" t
        SET "Name" = CASE WHEN ranked.position <= cardinality(workflow_names) THEN workflow_names[ranked.position] ELSE 'Stage ' || ranked.position END
        FROM ranked WHERE ranked."Id" = t."Id";
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Workflows=%s', changed);

        -- Generated assignment types become Feature, Bug and Chore. Every type's name picks the task
        -- wording: bug-like names get bug reports, chore-like names maintenance, the rest (Feature, Story,
        -- Task...) features.
        SELECT count(*) INTO overflow FROM "AssignmentTypes" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name;
        IF overflow > cardinality(type_names) THEN
            RAISE EXCEPTION 'Demo workspace names: % generated assignment types exceed the % available names.', overflow, cardinality(type_names);
        END IF;
        WITH named AS (
            SELECT "Id", type_names[row_number() OVER (ORDER BY "Id")::int] AS name
            FROM "AssignmentTypes" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name)
        UPDATE "AssignmentTypes" t SET "Name" = named.name FROM named WHERE named."Id" = t."Id";
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', AssignmentTypes=%s', changed);
        CREATE TEMP TABLE demo_names_type (id uuid PRIMARY KEY, name text, role int);
        INSERT INTO demo_names_type
        SELECT "Id", "Name", CASE
            WHEN "Name" ~* '(bug|defect|fix|incident|issue|problem|erro|falha|defeito)' THEN 1
            WHEN "Name" ~* '(chore|maint|tech|debt|ops|support|refactor|manuten|suporte)' THEN 2
            ELSE 0 END
        FROM "AssignmentTypes";

        -- Impediments: blocker x area.
        CREATE TEMP TABLE demo_names_impediment (id uuid PRIMARY KEY, name text);
        INSERT INTO demo_names_impediment
        SELECT x."Id", format(b.val, a.val)
        FROM (SELECT "Id", row_number() OVER (ORDER BY "Id") - 1 AS n FROM "Impediments"
              WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name OR "Name" IN (
                  SELECT format(b.val, a.val) FROM demo_names_catalog b JOIN demo_names_catalog a ON a.kind = 'area' WHERE b.kind = 'blocker')) x
        JOIN demo_names_catalog b ON b.kind = 'blocker' AND b.idx = x.n % 10
        JOIN demo_names_catalog a ON a.kind = 'area' AND a.idx = (x.n / 10 + x.n % 10) % 12;
        SELECT count(*) INTO overflow FROM "Impediments" WHERE regexp_replace(lower(btrim("Name")), '\s+', ' ', 'g') ~ hacker_name OR "Name" IN (
            SELECT format(b.val, a.val) FROM demo_names_catalog b JOIN demo_names_catalog a ON a.kind = 'area' WHERE b.kind = 'blocker');
        IF overflow > 120 THEN
            RAISE EXCEPTION 'Demo workspace names: % generated impediments exceed the 120 available names.', overflow;
        END IF;
        UPDATE "Impediments" t SET "Name" = m.name FROM demo_names_impediment m
        WHERE m.id = t."Id" AND t."Name" IS DISTINCT FROM m.name;
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Impediments=%s', changed);

        -- Tasks: wording by role; the subject comes from the project's industry or the shared pool.
        -- The stride 7 is coprime with 40, so names are unique within a project and type for up to 480 tasks.
        CREATE TEMP TABLE demo_names_task (
            id uuid PRIMARY KEY, project_id uuid, role int, hours int, has_entries boolean, scheduled boolean, k int, shift int,
            subject text, defect text, name text, description text,
            cur_start timestamptz, cur_end timestamptz, start_date timestamptz, end_date timestamptz, workflow_id uuid);
        INSERT INTO demo_names_task (id, project_id, role, hours, cur_start, cur_end, has_entries, scheduled, k, shift)
        SELECT x."Id", x."ProjectId", ty.role, x."AmountHours", x."StartDate", x."EndDate",
               EXISTS (SELECT 1 FROM "Appointments" e WHERE e."AssignmentId" = x."Id"),
               (x."StartDate" AT TIME ZONE 'UTC')::time = '09:00' AND (x."EndDate" AT TIME ZONE 'UTC')::time = '17:00',
               row_number() OVER (PARTITION BY x."ProjectId", x."AssignmentTypeId" ORDER BY x."Id") - 1,
               abs(hashtext(x."ProjectId"::text)::bigint) % features_per_project
        FROM "Assignments" x JOIN demo_names_type ty ON ty.id = x."AssignmentTypeId"
        WHERE regexp_replace(lower(btrim(x."Name")), '\s+', ' ', 'g') ~ hacker_name OR x."Description" LIKE ANY (task_patterns);
        SELECT count(*) INTO overflow FROM demo_names_task WHERE k >= verbs_per_role * features_per_project;
        IF overflow > 0 THEN
            RAISE EXCEPTION 'Demo workspace names: % generated tasks exceed the % names available per project and type.', overflow, verbs_per_role * features_per_project;
        END IF;
        UPDATE demo_names_task t
        SET subject = f.val, defect = v.val,
            name = CASE t.role WHEN 1 THEN 'Fix ' || v.val || ' in ' || f.val ELSE v.val || ' ' || f.val END,
            description = CASE t.role
                WHEN 0 THEN format('Deliver %s in %s. Done when it is covered by tests, reviewed and demoed to the product owner.', f.val, p.name)
                WHEN 1 THEN format('Users of %s report %s in %s. Reproduce it on staging, fix the root cause and add a regression test.', p.name, v.detail, f.val)
                ELSE format('Maintenance on %s for %s. No user-facing change expected; keep the build green.', f.val, p.name) END
        FROM demo_names_project p, demo_names_catalog v, demo_names_catalog f
        WHERE p.id = t.project_id
          AND v.kind = 'verb' AND v.grp = t.role AND v.idx = t.k % verbs_per_role
          AND f.kind = 'feature'
          AND f.idx = ((t.k / verbs_per_role) * 7 + (t.k % verbs_per_role) * 3 + t.shift) % features_per_project
          AND f.grp = CASE WHEN ((t.k / verbs_per_role) * 7 + (t.k % verbs_per_role) * 3 + t.shift) % features_per_project < 24 THEN p.industry ELSE -1 END;
        ANALYZE demo_names_task;

        -- The board: active columns in order. Blocked-style columns (blocked, on hold, waiting...) are
        -- not a stage; the done column is the last one named like done (else the last stage), and the
        -- columns before it are the stages a task passes through.
        SELECT string_agg("Name", ' | ' ORDER BY "Order", "Id") INTO board FROM "Workflows" WHERE "Active";
        SELECT "Id", "Name" INTO done_id, done_name FROM "Workflows"
        WHERE "Active" AND "Name" !~* blocked_column
        ORDER BY ("Name" ~* done_column) DESC, "Order" DESC, "Id" DESC LIMIT 1;
        SELECT array_agg(w."Id" ORDER BY w."Order", w."Id") INTO flow_ids
        FROM "Workflows" w JOIN "Workflows" d ON d."Id" = done_id
        WHERE w."Active" AND w."Name" !~* blocked_column AND (w."Order", w."Id") < (d."Order", d."Id");
        flow_columns := COALESCE(cardinality(flow_ids), 0);
        -- Set only by the DemoWorkspaceBoard migration: re-place already scheduled generated tasks once.
        realign := COALESCE(current_setting('cpnucleo.demo_realign_board', true), '') = 'on';

        -- Schedules for generated tasks that have none yet. Tasks with time entries are spread over the
        -- past 270 days (the latest still in flight), the others from 60 days ago to 90 days ahead; each
        -- is sized by its hours and put in the column its dates imply: the first stages before it
        -- starts, the later ones while it runs, the done column once it ends.
        IF flow_columns >= 1 THEN
            first_active := CASE WHEN flow_columns >= 4 THEN 3 WHEN flow_columns >= 2 THEN 2 ELSE 1 END;
            WITH placed AS (
                SELECT id, hours,
                       date_trunc('day', now(), 'UTC') + interval '9 hours'
                           + CASE WHEN has_entries THEN -270 ELSE -60 END * interval '1 day'
                           + floor((row_number() OVER (PARTITION BY project_id, has_entries ORDER BY id) - 1)
                                   * CASE WHEN has_entries THEN 267.0 ELSE 150.0 END
                                   / count(*) OVER (PARTITION BY project_id, has_entries)) * interval '1 day' AS start_date
                FROM demo_names_task WHERE NOT scheduled)
            UPDATE demo_names_task t
            SET start_date = placed.start_date,
                end_date = placed.start_date + (greatest(ceil(placed.hours / 4.0), 1) - 1) * interval '1 day' + interval '8 hours'
            FROM placed WHERE placed.id = t.id;
            UPDATE demo_names_task SET workflow_id = CASE
                WHEN COALESCE(end_date, cur_end) < now() THEN done_id
                WHEN COALESCE(start_date, cur_start) > now() + interval '30 days' THEN flow_ids[1]
                WHEN COALESCE(start_date, cur_start) > now() THEN flow_ids[CASE WHEN flow_columns >= 4 THEN 2 ELSE 1 END]
                ELSE flow_ids[least(flow_columns, first_active + floor(
                         extract(epoch FROM now() - COALESCE(start_date, cur_start))
                         / extract(epoch FROM COALESCE(end_date, cur_end) - COALESCE(start_date, cur_start))
                         * (flow_columns - first_active + 1))::int)] END
            WHERE start_date IS NOT NULL OR (realign AND scheduled);
        ELSIF EXISTS (SELECT 1 FROM demo_names_task WHERE NOT scheduled) THEN
            RAISE NOTICE 'Demo workspace names: task schedules kept because the board has no stage before its done column.';
        END IF;

        UPDATE "Assignments" x
        SET "Name" = t.name, "Description" = t.description,
            "StartDate" = COALESCE(t.start_date, x."StartDate"),
            "EndDate" = COALESCE(t.end_date, x."EndDate"),
            "WorkflowId" = COALESCE(t.workflow_id, x."WorkflowId")
        FROM demo_names_task t
        WHERE t.id = x."Id"
          AND (x."Name", x."Description", x."StartDate", x."EndDate", x."WorkflowId") IS DISTINCT FROM
              (t.name, t.description, COALESCE(t.start_date, x."StartDate"), COALESCE(t.end_date, x."EndDate"),
               COALESCE(t.workflow_id, x."WorkflowId"));
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Assignments=%s', changed);

        -- Time entries: a work-log line matching the task; newly scheduled tasks also get their entries
        -- dated inside the worked window.
        CREATE TEMP TABLE demo_names_entry (id uuid PRIMARY KEY, description text, keep_date timestamptz);
        INSERT INTO demo_names_entry
        SELECT e.id, format(c.val, t.defect, t.subject) || '.',
               CASE WHEN t.start_date IS NULL THEN e.keep_date
                    WHEN least(t.end_date, now()) <= t.start_date THEN t.start_date
                    ELSE least(greatest(
                             date_trunc('day', t.start_date + (least(t.end_date, now()) - t.start_date) * ((e.q + 1)::float8 / (e.c + 1)), 'UTC')
                                 + (9 + abs(hashtext(e.id::text)::bigint) % 8) * interval '1 hour',
                             t.start_date), least(t.end_date, now())) END
        FROM (SELECT "Id" AS id, "AssignmentId" AS task_id, "KeepDate" AS keep_date,
                     row_number() OVER (PARTITION BY "AssignmentId" ORDER BY "Id") - 1 AS q,
                     count(*) OVER (PARTITION BY "AssignmentId") AS c
              FROM "Appointments"
              WHERE "Description" IS NULL OR btrim("Description") = '' OR "Description" ~ hacker_phrase OR "Description" LIKE ANY (entry_patterns)) e
        JOIN demo_names_task t ON t.id = e.task_id
        JOIN demo_names_catalog c ON c.kind = 'entry' AND c.grp = t.role AND c.idx = e.q % 8;
        ANALYZE demo_names_entry;

        UPDATE "Appointments" x SET "Description" = e.description, "KeepDate" = e.keep_date
        FROM demo_names_entry e
        WHERE e.id = x."Id" AND (x."Description", x."KeepDate") IS DISTINCT FROM (e.description, e.keep_date);
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', Appointments=%s', changed);

        -- Blocker notes repeat the impediment with a follow-up.
        WITH noted AS (
            SELECT x."Id", format(c.val, i."Name") AS description
            FROM (SELECT "Id", "ImpedimentId", row_number() OVER (ORDER BY "Id") - 1 AS n
                  FROM "AssignmentImpediments"
                  WHERE "Description" IS NULL OR btrim("Description") = '' OR "Description" ~ hacker_phrase OR "Description" LIKE ANY (note_patterns)) x
            JOIN "Impediments" i ON i."Id" = x."ImpedimentId"
            JOIN demo_names_catalog c ON c.kind = 'note' AND c.idx = x.n % 4)
        UPDATE "AssignmentImpediments" t SET "Description" = noted.description
        FROM noted WHERE noted."Id" = t."Id" AND t."Description" IS DISTINCT FROM noted.description;
        GET DIAGNOSTICS changed = ROW_COUNT;
        summary := summary || format(', AssignmentImpediments=%s', changed);

        -- Logins: first.last at the domain of the user's first organization (reserved .example TLD), for
        -- generated users only: learner-NNNNNN logins or the password hash the importer shares among all
        -- its fake users (people's salted hashes are unique).
        CREATE TEMP TABLE demo_names_user (id uuid PRIMARY KEY, local_part text, domain text, login text);
        INSERT INTO demo_names_user (id, local_part, domain)
        SELECT u."Id",
               COALESCE(NULLIF(regexp_replace(btrim(regexp_replace(lower(u."Name"), '[^a-z ]', '', 'g')), ' +', '.', 'g'), ''), 'member'),
               COALESCE((SELECT NULLIF(btrim(regexp_replace(lower(o."Name"), '[^a-z0-9]+', '-', 'g'), '-'), '')
                         FROM "UserProjects" up
                         JOIN "Projects" p ON p."Id" = up."ProjectId"
                         JOIN "Organizations" o ON o."Id" = p."OrganizationId"
                         WHERE up."UserId" = u."Id"
                         ORDER BY up."Active" DESC, up."Id" LIMIT 1), 'cpnucleo') || '.example'
        FROM "Users" u
        WHERE lower(btrim(u."Login")) <> demo_login
          AND (u."Login" ~ learner_login OR (u."Password", u."Salt") IN (
                  SELECT "Password", "Salt" FROM "Users" GROUP BY "Password", "Salt" HAVING count(*) >= shared_hash_minimum));
        CREATE TEMP TABLE demo_names_taken (login text PRIMARY KEY);
        INSERT INTO demo_names_taken
        SELECT DISTINCT lower(btrim(u."Login")) FROM "Users" u
        WHERE NOT EXISTS (SELECT 1 FROM demo_names_user g WHERE g.id = u."Id");
        ANALYZE demo_names_user;
        ANALYZE demo_names_taken;
        UPDATE demo_names_user g
        SET login = CASE WHEN c.rn = 1 AND t.login IS NULL
                         THEN c.local_part || chr(64) || c.domain
                         ELSE c.local_part || '.' || substr(md5(c.id::text), 1, 6) || chr(64) || c.domain END
        FROM (SELECT id, local_part, domain, row_number() OVER (PARTITION BY local_part, domain ORDER BY id) AS rn FROM demo_names_user) c
        LEFT JOIN demo_names_taken t ON t.login = c.local_part || chr(64) || c.domain
        WHERE c.id = g.id;
        -- Two phases: the login trigger checks uniqueness row by row, so logins swapping between
        -- generated users first move to placeholders no one else can hold.
        UPDATE "Users" t SET "Login" = 'renaming-' || t."Id" FROM demo_names_user g
        WHERE g.id = t."Id" AND t."Login" IS DISTINCT FROM g.login;
        GET DIAGNOSTICS changed = ROW_COUNT;
        UPDATE "Users" t SET "Login" = g.login FROM demo_names_user g
        WHERE g.id = t."Id" AND t."Login" = 'renaming-' || t."Id";
        summary := summary || format(', Users=%s', changed);

        RAISE NOTICE 'Demo workspace names: board columns [%], done column [%], type wording [%]', COALESCE(board, ''), COALESCE(done_name, ''),
            COALESCE((SELECT string_agg(name || '=' || (ARRAY['feature', 'bug', 'chore'])[role + 1], ', ' ORDER BY name) FROM demo_names_type), '');
        DROP TABLE pg_temp.demo_names_catalog, pg_temp.demo_names_org, pg_temp.demo_names_project, pg_temp.demo_names_type,
            pg_temp.demo_names_impediment, pg_temp.demo_names_task, pg_temp.demo_names_entry, pg_temp.demo_names_user,
            pg_temp.demo_names_taken;
        RAISE NOTICE 'Demo workspace names: %', summary;
    END
    $demo_workspace_names$;

    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    CREATE INDEX "IX_Organizations_Name_Trgm" ON "Organizations" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    CREATE INDEX "IX_Organizations_Description_Trgm" ON "Organizations" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    CREATE INDEX "IX_Projects_Name_Trgm" ON "Projects" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    CREATE INDEX "IX_Workflows_Name_Trgm" ON "Workflows" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    CREATE INDEX "IX_AssignmentTypes_Name_Trgm" ON "AssignmentTypes" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    CREATE INDEX "IX_Impediments_Name_Trgm" ON "Impediments" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    CREATE INDEX "IX_Users_Name_Trgm" ON "Users" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    CREATE INDEX "IX_Users_Login_Trgm" ON "Users" USING gin ("Login" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    CREATE INDEX "IX_Assignments_Name_Trgm" ON "Assignments" USING gin ("Name" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    CREATE INDEX "IX_Assignments_Description_Trgm" ON "Assignments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    CREATE INDEX "IX_Appointments_Description_Trgm" ON "Appointments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    CREATE INDEX "IX_AssignmentImpediments_Description_Trgm" ON "AssignmentImpediments" USING gin ("Description" gin_trgm_ops) WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261009000300_DemoWorkspaceSuffixedNames') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261009000300_DemoWorkspaceSuffixedNames', '11.0.1');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Appointments" DROP CONSTRAINT "FK_Appointments_Assignments_AssignmentId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Appointments" DROP CONSTRAINT "FK_Appointments_Users_UserId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "AssignmentImpediments" DROP CONSTRAINT "FK_AssignmentImpediments_Assignments_AssignmentId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "AssignmentImpediments" DROP CONSTRAINT "FK_AssignmentImpediments_Impediments_ImpedimentId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Assignments" DROP CONSTRAINT "FK_Assignments_AssignmentTypes_AssignmentTypeId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Assignments" DROP CONSTRAINT "FK_Assignments_Projects_ProjectId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Assignments" DROP CONSTRAINT "FK_Assignments_Users_UserId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Assignments" DROP CONSTRAINT "FK_Assignments_Workflows_WorkflowId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Projects" DROP CONSTRAINT "FK_Projects_Organizations_OrganizationId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "UserAssignments" DROP CONSTRAINT "FK_UserAssignments_Assignments_AssignmentId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "UserAssignments" DROP CONSTRAINT "FK_UserAssignments_Users_UserId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "UserProjects" DROP CONSTRAINT "FK_UserProjects_Projects_ProjectId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "UserProjects" DROP CONSTRAINT "FK_UserProjects_Users_UserId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Workflows" ALTER COLUMN "Name" TYPE character varying(200);
    UPDATE "Workflows" SET "Name" = '' WHERE "Name" IS NULL;
    ALTER TABLE "Workflows" ALTER COLUMN "Name" SET NOT NULL;
    ALTER TABLE "Workflows" ALTER COLUMN "Name" SET DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    UPDATE "Users" SET "Salt" = '' WHERE "Salt" IS NULL;
    ALTER TABLE "Users" ALTER COLUMN "Salt" SET NOT NULL;
    ALTER TABLE "Users" ALTER COLUMN "Salt" SET DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    UPDATE "Users" SET "Password" = '' WHERE "Password" IS NULL;
    ALTER TABLE "Users" ALTER COLUMN "Password" SET NOT NULL;
    ALTER TABLE "Users" ALTER COLUMN "Password" SET DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Users" ALTER COLUMN "Name" TYPE character varying(200);
    UPDATE "Users" SET "Name" = '' WHERE "Name" IS NULL;
    ALTER TABLE "Users" ALTER COLUMN "Name" SET NOT NULL;
    ALTER TABLE "Users" ALTER COLUMN "Name" SET DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    DROP TRIGGER "Users_LoginIntegrity" ON "Users";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Users" ALTER COLUMN "Login" TYPE character varying(256);
    ALTER TABLE "Users" ALTER COLUMN "Login" SET NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    CREATE TRIGGER "Users_LoginIntegrity" BEFORE INSERT OR UPDATE OF "Login", "Active" ON "Users"
        FOR EACH ROW EXECUTE FUNCTION cpnucleo_check_login();
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Projects" ALTER COLUMN "Name" TYPE character varying(200);
    UPDATE "Projects" SET "Name" = '' WHERE "Name" IS NULL;
    ALTER TABLE "Projects" ALTER COLUMN "Name" SET NOT NULL;
    ALTER TABLE "Projects" ALTER COLUMN "Name" SET DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Organizations" ALTER COLUMN "Name" TYPE character varying(200);
    UPDATE "Organizations" SET "Name" = '' WHERE "Name" IS NULL;
    ALTER TABLE "Organizations" ALTER COLUMN "Name" SET NOT NULL;
    ALTER TABLE "Organizations" ALTER COLUMN "Name" SET DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Organizations" ALTER COLUMN "Description" TYPE character varying(2000);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Impediments" ALTER COLUMN "Name" TYPE character varying(200);
    UPDATE "Impediments" SET "Name" = '' WHERE "Name" IS NULL;
    ALTER TABLE "Impediments" ALTER COLUMN "Name" SET NOT NULL;
    ALTER TABLE "Impediments" ALTER COLUMN "Name" SET DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "AssignmentTypes" ALTER COLUMN "Name" TYPE character varying(200);
    UPDATE "AssignmentTypes" SET "Name" = '' WHERE "Name" IS NULL;
    ALTER TABLE "AssignmentTypes" ALTER COLUMN "Name" SET NOT NULL;
    ALTER TABLE "AssignmentTypes" ALTER COLUMN "Name" SET DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Assignments" ALTER COLUMN "Name" TYPE character varying(200);
    UPDATE "Assignments" SET "Name" = '' WHERE "Name" IS NULL;
    ALTER TABLE "Assignments" ALTER COLUMN "Name" SET NOT NULL;
    ALTER TABLE "Assignments" ALTER COLUMN "Name" SET DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Assignments" ALTER COLUMN "Description" TYPE character varying(2000);
    UPDATE "Assignments" SET "Description" = '' WHERE "Description" IS NULL;
    ALTER TABLE "Assignments" ALTER COLUMN "Description" SET NOT NULL;
    ALTER TABLE "Assignments" ALTER COLUMN "Description" SET DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "AssignmentImpediments" ALTER COLUMN "Description" TYPE character varying(2000);
    UPDATE "AssignmentImpediments" SET "Description" = '' WHERE "Description" IS NULL;
    ALTER TABLE "AssignmentImpediments" ALTER COLUMN "Description" SET NOT NULL;
    ALTER TABLE "AssignmentImpediments" ALTER COLUMN "Description" SET DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Appointments" ALTER COLUMN "Description" TYPE character varying(2000);
    UPDATE "Appointments" SET "Description" = '' WHERE "Description" IS NULL;
    ALTER TABLE "Appointments" ALTER COLUMN "Description" SET NOT NULL;
    ALTER TABLE "Appointments" ALTER COLUMN "Description" SET DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    CREATE INDEX "IX_Assignments_StartDate_EndDate_Active" ON "Assignments" ("StartDate", "EndDate") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    CREATE INDEX "IX_Appointments_KeepDate_Active" ON "Appointments" ("KeepDate") WHERE "Active";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Appointments" ADD CONSTRAINT "FK_Appointments_Assignments_AssignmentId" FOREIGN KEY ("AssignmentId") REFERENCES "Assignments" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Appointments" ADD CONSTRAINT "FK_Appointments_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "AssignmentImpediments" ADD CONSTRAINT "FK_AssignmentImpediments_Assignments_AssignmentId" FOREIGN KEY ("AssignmentId") REFERENCES "Assignments" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "AssignmentImpediments" ADD CONSTRAINT "FK_AssignmentImpediments_Impediments_ImpedimentId" FOREIGN KEY ("ImpedimentId") REFERENCES "Impediments" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Assignments" ADD CONSTRAINT "FK_Assignments_AssignmentTypes_AssignmentTypeId" FOREIGN KEY ("AssignmentTypeId") REFERENCES "AssignmentTypes" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Assignments" ADD CONSTRAINT "FK_Assignments_Projects_ProjectId" FOREIGN KEY ("ProjectId") REFERENCES "Projects" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Assignments" ADD CONSTRAINT "FK_Assignments_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Assignments" ADD CONSTRAINT "FK_Assignments_Workflows_WorkflowId" FOREIGN KEY ("WorkflowId") REFERENCES "Workflows" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "Projects" ADD CONSTRAINT "FK_Projects_Organizations_OrganizationId" FOREIGN KEY ("OrganizationId") REFERENCES "Organizations" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "UserAssignments" ADD CONSTRAINT "FK_UserAssignments_Assignments_AssignmentId" FOREIGN KEY ("AssignmentId") REFERENCES "Assignments" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "UserAssignments" ADD CONSTRAINT "FK_UserAssignments_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "UserProjects" ADD CONSTRAINT "FK_UserProjects_Projects_ProjectId" FOREIGN KEY ("ProjectId") REFERENCES "Projects" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    ALTER TABLE "UserProjects" ADD CONSTRAINT "FK_UserProjects_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261213171300_HardenConstraintsAndIndexes') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261213171300_HardenConstraintsAndIndexes', '11.0.1');
    END IF;
END $EF$;
COMMIT;

