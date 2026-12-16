-- =============================================================================
-- Clinica Veterinaria Huellas
-- Script 02: Disparadores (Triggers) de negocio/auditoria y Vistas SQL
-- =============================================================================

-- -----------------------------------------------------------------------------
-- 1. Trigger: Validar agenda de citas (traslapes, rol y transiciones)
-- -----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_citas_validar_reglas()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
DECLARE
    v_rol_usuario VARCHAR(20);
BEGIN
    IF TG_OP = 'DELETE' THEN
        IF OLD.estado = 'ATENDIDA' THEN
            RAISE EXCEPTION 'No se puede eliminar fisicamente la cita % porque ya fue ATENDIDA.', OLD.codigo
                USING ERRCODE = 'P0001';
        END IF;
        RETURN OLD;
    END IF;

    -- Validar que si el usuario asignado existe, posea rol VETERINARIO
    -- (Si no existe, se permite que la FK genere SQLSTATE 23503)
    SELECT rol INTO v_rol_usuario
    FROM usuarios
    WHERE id = NEW.veterinario_id;

    IF FOUND AND v_rol_usuario <> 'VETERINARIO' THEN
        RAISE EXCEPTION 'El usuario % no tiene rol VETERINARIO (rol actual: %).', NEW.veterinario_id, v_rol_usuario
            USING ERRCODE = 'P0001';
    END IF;

    -- Impedir reabrir o cambiar estado de una cita ya ATENDIDA o CANCELADA
    IF TG_OP = 'UPDATE' THEN
        IF OLD.estado IN ('ATENDIDA', 'CANCELADA') AND NEW.estado IS DISTINCT FROM OLD.estado THEN
            RAISE EXCEPTION 'No se puede reabrir ni modificar el estado de la cita % porque ya se encuentra en estado %.', OLD.codigo, OLD.estado
                USING ERRCODE = 'P0001';
        END IF;
    END IF;

    -- Impedir traslape para veterinario o paciente en citas PROGRAMADAS
    IF NEW.estado = 'PROGRAMADA' THEN
        IF EXISTS (
            SELECT 1
            FROM citas c
            WHERE c.estado = 'PROGRAMADA'
              AND c.fecha_hora = NEW.fecha_hora
              AND c.veterinario_id = NEW.veterinario_id
              AND c.id IS DISTINCT FROM NEW.id
        ) THEN
            RAISE EXCEPTION 'Traslape de agenda: el veterinario % ya tiene otra cita PROGRAMADA en %.', NEW.veterinario_id, NEW.fecha_hora
                USING ERRCODE = 'P0001';
        END IF;

        IF EXISTS (
            SELECT 1
            FROM citas c
            WHERE c.estado = 'PROGRAMADA'
              AND c.fecha_hora = NEW.fecha_hora
              AND c.paciente_id = NEW.paciente_id
              AND c.id IS DISTINCT FROM NEW.id
        ) THEN
            RAISE EXCEPTION 'Traslape de agenda: el paciente % ya tiene otra cita PROGRAMADA en %.', NEW.paciente_id, NEW.fecha_hora
                USING ERRCODE = 'P0001';
        END IF;
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_citas_validar_reglas ON citas;
CREATE TRIGGER trg_citas_validar_reglas
BEFORE INSERT OR UPDATE OR DELETE ON citas
FOR EACH ROW
EXECUTE FUNCTION fn_citas_validar_reglas();

-- -----------------------------------------------------------------------------
-- 2. Trigger: Inmutabilidad de auditoria_eventos
-- -----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_auditoria_inmutable()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    RAISE EXCEPTION 'Los registros de auditoria_eventos son inmutables; no se permite %.', TG_OP
        USING ERRCODE = 'P0001';
END;
$$;

DROP TRIGGER IF EXISTS trg_auditoria_inmutable ON auditoria_eventos;
CREATE TRIGGER trg_auditoria_inmutable
BEFORE UPDATE OR DELETE ON auditoria_eventos
FOR EACH ROW
EXECUTE FUNCTION fn_auditoria_inmutable();

-- -----------------------------------------------------------------------------
-- 3. Trigger: Inmutabilidad de expedientes_clinicos cerrados
-- -----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_expedientes_proteger_cerrados()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    IF OLD.cerrado = TRUE THEN
        RAISE EXCEPTION 'El expediente clinico #% se encuentra cerrado y no puede ser modificado ni eliminado (%).', OLD.id, TG_OP
            USING ERRCODE = 'P0001';
    END IF;

    IF TG_OP = 'DELETE' THEN
        RETURN OLD;
    END IF;

    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_expedientes_proteger_cerrados ON expedientes_clinicos;
CREATE TRIGGER trg_expedientes_proteger_cerrados
BEFORE UPDATE OR DELETE ON expedientes_clinicos
FOR EACH ROW
EXECUTE FUNCTION fn_expedientes_proteger_cerrados();

-- -----------------------------------------------------------------------------
-- 4. Trigger: Auditoria automatica en citas y expedientes_clinicos
-- -----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_auditar_citas()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    IF TG_OP = 'INSERT' THEN
        INSERT INTO auditoria_eventos (tabla_afectada, operacion, registro_id, detalle)
        VALUES (
            'citas',
            'INSERT',
            NEW.id,
            format(
                'Cita %s creada para paciente_id=%s, veterinario_id=%s, fecha_hora=%s, estado=%s',
                NEW.codigo, NEW.paciente_id, NEW.veterinario_id, NEW.fecha_hora, NEW.estado
            )
        );
    ELSIF TG_OP = 'UPDATE' AND NEW.estado IS DISTINCT FROM OLD.estado THEN
        INSERT INTO auditoria_eventos (tabla_afectada, operacion, registro_id, detalle)
        VALUES (
            'citas',
            'UPDATE',
            NEW.id,
            format(
                'Cambio de estado en cita %s: %s -> %s',
                NEW.codigo, OLD.estado, NEW.estado
            )
        );
    END IF;

    RETURN NULL;
END;
$$;

DROP TRIGGER IF EXISTS trg_auditar_citas ON citas;
CREATE TRIGGER trg_auditar_citas
AFTER INSERT OR UPDATE ON citas
FOR EACH ROW
EXECUTE FUNCTION fn_auditar_citas();

CREATE OR REPLACE FUNCTION fn_auditar_expedientes()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    IF TG_OP = 'INSERT' THEN
        INSERT INTO auditoria_eventos (tabla_afectada, operacion, registro_id, detalle)
        VALUES (
            'expedientes_clinicos',
            'INSERT',
            NEW.id,
            format(
                'Expediente clinico #%s creado para cita_id=%s, paciente_id=%s, veterinario_id=%s, cerrado=%s',
                NEW.id, NEW.cita_id, NEW.paciente_id, NEW.veterinario_id, NEW.cerrado
            )
        );
    ELSIF TG_OP = 'UPDATE' AND NEW.cerrado IS DISTINCT FROM OLD.cerrado THEN
        INSERT INTO auditoria_eventos (tabla_afectada, operacion, registro_id, detalle)
        VALUES (
            'expedientes_clinicos',
            'UPDATE',
            NEW.id,
            format(
                'Cambio de estado de cierre en expediente clinico #%s: cerrado %s -> %s',
                NEW.id, OLD.cerrado, NEW.cerrado
            )
        );
    END IF;

    RETURN NULL;
END;
$$;

DROP TRIGGER IF EXISTS trg_auditar_expedientes ON expedientes_clinicos;
CREATE TRIGGER trg_auditar_expedientes
AFTER INSERT OR UPDATE ON expedientes_clinicos
FOR EACH ROW
EXECUTE FUNCTION fn_auditar_expedientes();

-- -----------------------------------------------------------------------------
-- 5. Vista: vw_agenda_citas
-- -----------------------------------------------------------------------------
CREATE OR REPLACE VIEW vw_agenda_citas AS
SELECT
    c.id                    AS cita_id,
    c.codigo                AS cita_codigo,
    c.fecha_hora,
    c.motivo,
    c.estado,
    CASE c.estado
        WHEN 'PROGRAMADA' THEN 'Programada'
        WHEN 'ATENDIDA'   THEN 'Atendida'
        WHEN 'CANCELADA'  THEN 'Cancelada'
        ELSE c.estado
    END                     AS estado_legible,
    c.creada_en,
    pa.id                   AS paciente_id,
    pa.codigo               AS paciente_codigo,
    pa.nombre               AS paciente_nombre,
    pa.especie              AS paciente_especie,
    pa.raza                 AS paciente_raza,
    pr.id                   AS propietario_id,
    pr.identificacion       AS propietario_identificacion,
    pr.nombre               AS propietario_nombre,
    pr.telefono             AS propietario_telefono,
    v.id                    AS veterinario_id,
    v.codigo                AS veterinario_codigo,
    v.nombre                AS veterinario_nombre,
    v.correo                AS veterinario_correo
FROM citas c
INNER JOIN pacientes pa    ON pa.id = c.paciente_id
INNER JOIN propietarios pr ON pr.id = pa.propietario_id
INNER JOIN usuarios v      ON v.id  = c.veterinario_id;

-- -----------------------------------------------------------------------------
-- 6. Vista: vw_historial_expedientes
-- -----------------------------------------------------------------------------
CREATE OR REPLACE VIEW vw_historial_expedientes AS
SELECT
    e.id                    AS expediente_id,
    e.registrado_en,
    e.diagnostico,
    e.tratamiento,
    e.signos_vitales,
    e.cerrado,
    CASE
        WHEN e.cerrado THEN 'Cerrado'
        ELSE 'Abierto'
    END                     AS estado_expediente,
    c.id                    AS cita_id,
    c.codigo                AS cita_codigo,
    c.fecha_hora            AS cita_fecha_hora,
    c.motivo                AS cita_motivo,
    pa.id                   AS paciente_id,
    pa.codigo               AS paciente_codigo,
    pa.nombre               AS paciente_nombre,
    pa.especie              AS paciente_especie,
    pa.raza                 AS paciente_raza,
    pr.id                   AS propietario_id,
    pr.identificacion       AS propietario_identificacion,
    pr.nombre               AS propietario_nombre,
    pr.telefono             AS propietario_telefono,
    v.id                    AS veterinario_id,
    v.codigo                AS veterinario_codigo,
    v.nombre                AS veterinario_nombre
FROM expedientes_clinicos e
INNER JOIN citas c         ON c.id  = e.cita_id
INNER JOIN pacientes pa    ON pa.id = e.paciente_id
INNER JOIN propietarios pr ON pr.id = pa.propietario_id
INNER JOIN usuarios v      ON v.id  = e.veterinario_id
ORDER BY e.registrado_en DESC, e.id DESC;
