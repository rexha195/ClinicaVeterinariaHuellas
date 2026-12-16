-- =============================================================================
-- Clinica Veterinaria Huellas
-- Script 04: Pruebas automatizadas de integridad, triggers, vistas y conteos
-- Nota: Se ejecuta integramente dentro de una transaccion con ROLLBACK final.
-- =============================================================================

BEGIN;

CREATE TEMP TABLE tmp_resultados_pruebas (
    orden               INTEGER NOT NULL,
    prueba              TEXT    NOT NULL,
    sqlstate_esperado   TEXT    NOT NULL,
    sqlstate            TEXT    NOT NULL,
    resultado           TEXT    NOT NULL
) ON COMMIT DROP;

DO $$
DECLARE
    v_state          TEXT;
    v_vet_id         INTEGER;
    v_vet2_id        INTEGER;
    v_recep_id       INTEGER;
    v_prop_id        INTEGER;
    v_pac1_id        INTEGER;
    v_pac2_id        INTEGER;
    v_cita_atendida  INTEGER;
    v_cita_cancelada INTEGER;
    v_exp_cerrado    INTEGER;
    v_exp_abierto    INTEGER;
    v_audit_id       BIGINT;
    v_audit_antes    INTEGER;
    v_audit_despues  INTEGER;
    v_nueva_cita_id  INTEGER;
BEGIN
    SELECT id INTO v_vet_id         FROM usuarios WHERE codigo = 'USR-002';
    SELECT id INTO v_vet2_id        FROM usuarios WHERE codigo = 'USR-003';
    SELECT id INTO v_recep_id       FROM usuarios WHERE codigo = 'USR-004';
    SELECT id INTO v_prop_id        FROM propietarios WHERE identificacion = '1-1542-0812';
    SELECT id INTO v_pac1_id        FROM pacientes WHERE codigo = 'PAC-001';
    SELECT id INTO v_pac2_id        FROM pacientes WHERE codigo = 'PAC-002';
    SELECT id INTO v_cita_atendida  FROM citas WHERE codigo = 'CIT-001';
    SELECT id INTO v_cita_cancelada FROM citas WHERE codigo = 'CIT-004';
    SELECT id INTO v_exp_cerrado    FROM expedientes_clinicos WHERE cita_id = v_cita_atendida;
    SELECT id INTO v_exp_abierto    FROM expedientes_clinicos WHERE cerrado = FALSE LIMIT 1;
    SELECT id INTO v_audit_id       FROM auditoria_eventos ORDER BY id LIMIT 1;

    -- 1. Error 23505 (unique_violation): codigo de usuario duplicado
    BEGIN
        INSERT INTO usuarios (codigo, identificacion, nombre, correo, rol)
        VALUES ('USR-001', '9-9999-9999', 'Duplicado Test', 'dup@huellas.cr', 'VETERINARIO');
        INSERT INTO tmp_resultados_pruebas VALUES (1, 'UQ usuario codigo duplicado', '23505', 'SIN_ERROR', 'FAIL');
    EXCEPTION WHEN SQLSTATE '23505' THEN
        GET STACKED DIAGNOSTICS v_state = RETURNED_SQLSTATE;
        INSERT INTO tmp_resultados_pruebas VALUES (1, 'UQ usuario codigo duplicado', '23505', v_state, 'PASS');
    END;

    -- 2. Error 23502 (not_null_violation): propietario sin nombre
    BEGIN
        INSERT INTO propietarios (identificacion, nombre, telefono, direccion)
        VALUES ('9-1111-1111', NULL, '+506 8000-0000', 'San Jose');
        INSERT INTO tmp_resultados_pruebas VALUES (2, 'NOT NULL propietario.nombre', '23502', 'SIN_ERROR', 'FAIL');
    EXCEPTION WHEN SQLSTATE '23502' THEN
        GET STACKED DIAGNOSTICS v_state = RETURNED_SQLSTATE;
        INSERT INTO tmp_resultados_pruebas VALUES (2, 'NOT NULL propietario.nombre', '23502', v_state, 'PASS');
    END;

    -- 3. Error 23514 (check_violation): peso_kg <= 0 en pacientes
    BEGIN
        INSERT INTO pacientes (codigo, propietario_id, nombre, especie, raza, sexo, peso_kg, ficha_extra)
        VALUES ('PAC-ERR1', v_prop_id, 'ErrorPeso', 'Canino', 'Mestizo', 'MACHO', 0, '{}'::jsonb);
        INSERT INTO tmp_resultados_pruebas VALUES (3, 'CHECK pacientes.peso_kg > 0', '23514', 'SIN_ERROR', 'FAIL');
    EXCEPTION WHEN SQLSTATE '23514' THEN
        GET STACKED DIAGNOSTICS v_state = RETURNED_SQLSTATE;
        INSERT INTO tmp_resultados_pruebas VALUES (3, 'CHECK pacientes.peso_kg > 0', '23514', v_state, 'PASS');
    END;

    -- 4. Error 23514 (check_violation): JSONB invalido (arreglo en lugar de objeto)
    BEGIN
        INSERT INTO pacientes (codigo, propietario_id, nombre, especie, raza, sexo, peso_kg, ficha_extra)
        VALUES ('PAC-ERR2', v_prop_id, 'ErrorJson', 'Felino', 'Mestizo', 'HEMBRA', 3.5, '["invalido"]'::jsonb);
        INSERT INTO tmp_resultados_pruebas VALUES (4, 'CHECK pacientes.ficha_extra objeto JSONB', '23514', 'SIN_ERROR', 'FAIL');
    EXCEPTION WHEN SQLSTATE '23514' THEN
        GET STACKED DIAGNOSTICS v_state = RETURNED_SQLSTATE;
        INSERT INTO tmp_resultados_pruebas VALUES (4, 'CHECK pacientes.ficha_extra objeto JSONB', '23514', v_state, 'PASS');
    END;

    -- 5. Error 23514 (check_violation): rol invalido en usuarios
    BEGIN
        INSERT INTO usuarios (codigo, identificacion, nombre, correo, rol)
        VALUES ('USR-ERR', '8-8888-8888', 'Rol Invalido', 'rolerr@huellas.cr', 'PASANTE');
        INSERT INTO tmp_resultados_pruebas VALUES (5, 'CHECK usuarios.rol permitido', '23514', 'SIN_ERROR', 'FAIL');
    EXCEPTION WHEN SQLSTATE '23514' THEN
        GET STACKED DIAGNOSTICS v_state = RETURNED_SQLSTATE;
        INSERT INTO tmp_resultados_pruebas VALUES (5, 'CHECK usuarios.rol permitido', '23514', v_state, 'PASS');
    END;

    -- 6. Error 23503 (foreign_key_violation): paciente inexistente en citas
    BEGIN
        INSERT INTO citas (codigo, paciente_id, veterinario_id, fecha_hora, motivo)
        VALUES ('CIT-ERR-FK', 999999, v_vet_id, '2026-12-20 09:00:00-06', 'Prueba FK');
        INSERT INTO tmp_resultados_pruebas VALUES (6, 'FK citas.paciente_id inexistente', '23503', 'SIN_ERROR', 'FAIL');
    EXCEPTION WHEN SQLSTATE '23503' THEN
        GET STACKED DIAGNOSTICS v_state = RETURNED_SQLSTATE;
        INSERT INTO tmp_resultados_pruebas VALUES (6, 'FK citas.paciente_id inexistente', '23503', v_state, 'PASS');
    END;

    -- 7. Error P0001: traslape de veterinario en cita PROGRAMADA
    BEGIN
        INSERT INTO citas (codigo, paciente_id, veterinario_id, fecha_hora, motivo, estado)
        VALUES ('CIT-TRASL-VET', v_pac2_id, v_vet_id, '2026-12-18 10:30:00-06', 'Traslape veterinario', 'PROGRAMADA');
        INSERT INTO tmp_resultados_pruebas VALUES (7, 'TRIGGER traslape veterinario en citas', 'P0001', 'SIN_ERROR', 'FAIL');
    EXCEPTION WHEN SQLSTATE 'P0001' THEN
        GET STACKED DIAGNOSTICS v_state = RETURNED_SQLSTATE;
        INSERT INTO tmp_resultados_pruebas VALUES (7, 'TRIGGER traslape veterinario en citas', 'P0001', v_state, 'PASS');
    END;

    -- 8. Error P0001: traslape de paciente en cita PROGRAMADA
    BEGIN
        INSERT INTO citas (codigo, paciente_id, veterinario_id, fecha_hora, motivo, estado)
        VALUES ('CIT-TRASL-PAC', v_pac1_id, v_vet2_id, '2026-12-18 10:30:00-06', 'Traslape paciente', 'PROGRAMADA');
        INSERT INTO tmp_resultados_pruebas VALUES (8, 'TRIGGER traslape paciente en citas', 'P0001', 'SIN_ERROR', 'FAIL');
    EXCEPTION WHEN SQLSTATE 'P0001' THEN
        GET STACKED DIAGNOSTICS v_state = RETURNED_SQLSTATE;
        INSERT INTO tmp_resultados_pruebas VALUES (8, 'TRIGGER traslape paciente en citas', 'P0001', v_state, 'PASS');
    END;

    -- 9. Error P0001: impedir UPDATE sobre auditoria_eventos
    BEGIN
        UPDATE auditoria_eventos SET detalle = 'Alterado' WHERE id = v_audit_id;
        INSERT INTO tmp_resultados_pruebas VALUES (9, 'TRIGGER inmutabilidad UPDATE auditoria_eventos', 'P0001', 'SIN_ERROR', 'FAIL');
    EXCEPTION WHEN SQLSTATE 'P0001' THEN
        GET STACKED DIAGNOSTICS v_state = RETURNED_SQLSTATE;
        INSERT INTO tmp_resultados_pruebas VALUES (9, 'TRIGGER inmutabilidad UPDATE auditoria_eventos', 'P0001', v_state, 'PASS');
    END;

    -- 10. Error P0001: impedir DELETE sobre auditoria_eventos
    BEGIN
        DELETE FROM auditoria_eventos WHERE id = v_audit_id;
        INSERT INTO tmp_resultados_pruebas VALUES (10, 'TRIGGER inmutabilidad DELETE auditoria_eventos', 'P0001', 'SIN_ERROR', 'FAIL');
    EXCEPTION WHEN SQLSTATE 'P0001' THEN
        GET STACKED DIAGNOSTICS v_state = RETURNED_SQLSTATE;
        INSERT INTO tmp_resultados_pruebas VALUES (10, 'TRIGGER inmutabilidad DELETE auditoria_eventos', 'P0001', v_state, 'PASS');
    END;

    -- 11. Error P0001: impedir modificar expediente cerrado = true
    BEGIN
        UPDATE expedientes_clinicos SET diagnostico = 'Alterado' WHERE id = v_exp_cerrado;
        INSERT INTO tmp_resultados_pruebas VALUES (11, 'TRIGGER bloquear UPDATE expediente cerrado', 'P0001', 'SIN_ERROR', 'FAIL');
    EXCEPTION WHEN SQLSTATE 'P0001' THEN
        GET STACKED DIAGNOSTICS v_state = RETURNED_SQLSTATE;
        INSERT INTO tmp_resultados_pruebas VALUES (11, 'TRIGGER bloquear UPDATE expediente cerrado', 'P0001', v_state, 'PASS');
    END;

    -- 12. Error P0001: impedir eliminar expediente cerrado = true
    BEGIN
        DELETE FROM expedientes_clinicos WHERE id = v_exp_cerrado;
        INSERT INTO tmp_resultados_pruebas VALUES (12, 'TRIGGER bloquear DELETE expediente cerrado', 'P0001', 'SIN_ERROR', 'FAIL');
    EXCEPTION WHEN SQLSTATE 'P0001' THEN
        GET STACKED DIAGNOSTICS v_state = RETURNED_SQLSTATE;
        INSERT INTO tmp_resultados_pruebas VALUES (12, 'TRIGGER bloquear DELETE expediente cerrado', 'P0001', v_state, 'PASS');
    END;

    -- 13. Error P0001: impedir eliminar fisicamente cita ATENDIDA
    BEGIN
        DELETE FROM citas WHERE id = v_cita_atendida;
        INSERT INTO tmp_resultados_pruebas VALUES (13, 'TRIGGER bloquear DELETE cita ATENDIDA', 'P0001', 'SIN_ERROR', 'FAIL');
    EXCEPTION WHEN SQLSTATE 'P0001' THEN
        GET STACKED DIAGNOSTICS v_state = RETURNED_SQLSTATE;
        INSERT INTO tmp_resultados_pruebas VALUES (13, 'TRIGGER bloquear DELETE cita ATENDIDA', 'P0001', v_state, 'PASS');
    END;

    -- 14. Error P0001: impedir reabrir cita ATENDIDA o CANCELADA
    BEGIN
        UPDATE citas SET estado = 'PROGRAMADA' WHERE id = v_cita_cancelada;
        INSERT INTO tmp_resultados_pruebas VALUES (14, 'TRIGGER bloquear reapertura cita CANCELADA/ATENDIDA', 'P0001', 'SIN_ERROR', 'FAIL');
    EXCEPTION WHEN SQLSTATE 'P0001' THEN
        GET STACKED DIAGNOSTICS v_state = RETURNED_SQLSTATE;
        INSERT INTO tmp_resultados_pruebas VALUES (14, 'TRIGGER bloquear reapertura cita CANCELADA/ATENDIDA', 'P0001', v_state, 'PASS');
    END;

    -- 15. Error P0001: impedir asignar cita a usuario sin rol VETERINARIO
    BEGIN
        INSERT INTO citas (codigo, paciente_id, veterinario_id, fecha_hora, motivo)
        VALUES ('CIT-NO-VET', v_pac1_id, v_recep_id, '2026-12-21 09:00:00-06', 'Usuario recepcion');
        INSERT INTO tmp_resultados_pruebas VALUES (15, 'TRIGGER validar rol VETERINARIO en citas', 'P0001', 'SIN_ERROR', 'FAIL');
    EXCEPTION WHEN SQLSTATE 'P0001' THEN
        GET STACKED DIAGNOSTICS v_state = RETURNED_SQLSTATE;
        INSERT INTO tmp_resultados_pruebas VALUES (15, 'TRIGGER validar rol VETERINARIO en citas', 'P0001', v_state, 'PASS');
    END;

    -- 16. Verificacion positiva: auditoria automatica al insertar y cerrar expediente/cita
    SELECT COUNT(*) INTO v_audit_antes FROM auditoria_eventos;

    INSERT INTO citas (codigo, paciente_id, veterinario_id, fecha_hora, motivo, estado)
    VALUES ('CIT-AUDIT-TEST', v_pac2_id, v_vet2_id, '2026-12-22 10:00:00-06', 'Prueba auditoria', 'PROGRAMADA')
    RETURNING id INTO v_nueva_cita_id;

    UPDATE citas SET estado = 'ATENDIDA' WHERE id = v_nueva_cita_id;
    UPDATE expedientes_clinicos SET cerrado = TRUE WHERE id = v_exp_abierto;

    SELECT COUNT(*) INTO v_audit_despues FROM auditoria_eventos;

    IF v_audit_despues = v_audit_antes + 3 THEN
        INSERT INTO tmp_resultados_pruebas VALUES (16, 'TRIGGER auditoria automatica citas y expedientes', 'OK', 'OK', 'PASS');
    ELSE
        INSERT INTO tmp_resultados_pruebas VALUES (16, 'TRIGGER auditoria automatica citas y expedientes', 'OK', 'COUNT_' || (v_audit_despues - v_audit_antes), 'FAIL');
    END IF;
END $$;

-- -----------------------------------------------------------------------------
-- Tabla resumen de pruebas
-- -----------------------------------------------------------------------------
SELECT
    prueba,
    sqlstate,
    resultado
FROM tmp_resultados_pruebas
ORDER BY orden;

-- -----------------------------------------------------------------------------
-- Verificacion de conteo de filas por tabla (antes del ROLLBACK de prueba)
-- -----------------------------------------------------------------------------
SELECT 'usuarios' AS tabla, COUNT(*) AS total_filas FROM usuarios
UNION ALL
SELECT 'propietarios', COUNT(*) FROM propietarios
UNION ALL
SELECT 'pacientes', COUNT(*) FROM pacientes
UNION ALL
SELECT 'citas', COUNT(*) FROM citas
UNION ALL
SELECT 'expedientes_clinicos', COUNT(*) FROM expedientes_clinicos
UNION ALL
SELECT 'auditoria_eventos', COUNT(*) FROM auditoria_eventos;

-- -----------------------------------------------------------------------------
-- Verificacion de vistas SQL
-- -----------------------------------------------------------------------------
SELECT
    cita_codigo,
    fecha_hora,
    paciente_nombre,
    propietario_nombre,
    veterinario_nombre,
    estado_legible
FROM vw_agenda_citas
ORDER BY fecha_hora;

SELECT
    expediente_id,
    registrado_en,
    cita_codigo,
    paciente_nombre,
    propietario_nombre,
    veterinario_nombre,
    estado_expediente
FROM vw_historial_expedientes;

ROLLBACK;
