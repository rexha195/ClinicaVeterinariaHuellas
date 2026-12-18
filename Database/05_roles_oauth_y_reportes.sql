-- Clinica Veterinaria Huellas
-- Script 05: ampliacion no destructiva para roles OAuth, busquedas y reportes.
-- Ejecutar sobre clinica_veterinaria_huellas luego de 01-04.

BEGIN;

ALTER TABLE usuarios
    ADD COLUMN IF NOT EXISTS google_subject VARCHAR(255);

ALTER TABLE usuarios
    DROP CONSTRAINT IF EXISTS ck_usuarios_rol;

ALTER TABLE usuarios
    ADD CONSTRAINT ck_usuarios_rol
    CHECK (rol IN ('ADMINISTRADOR', 'VETERINARIO', 'RECEPCION', 'READONLY'));

CREATE UNIQUE INDEX IF NOT EXISTS uq_usuarios_google_subject
    ON usuarios (google_subject)
    WHERE google_subject IS NOT NULL;

CREATE EXTENSION IF NOT EXISTS pg_trgm;

CREATE INDEX IF NOT EXISTS idx_pacientes_nombre_trgm
    ON pacientes USING GIN (lower(nombre) gin_trgm_ops);

CREATE INDEX IF NOT EXISTS idx_pacientes_codigo_trgm
    ON pacientes USING GIN (lower(codigo) gin_trgm_ops);

CREATE INDEX IF NOT EXISTS idx_propietarios_nombre_trgm
    ON propietarios USING GIN (lower(nombre) gin_trgm_ops);

CREATE INDEX IF NOT EXISTS idx_propietarios_identificacion_trgm
    ON propietarios USING GIN (lower(identificacion) gin_trgm_ops);

CREATE INDEX IF NOT EXISTS idx_citas_estado_fecha_hora
    ON citas (estado, fecha_hora);

CREATE OR REPLACE VIEW vw_reporte_resumen AS
SELECT 'citas_por_estado'::VARCHAR(40) AS tipo, c.estado::TEXT AS categoria, COUNT(*)::BIGINT AS total
FROM citas c
GROUP BY c.estado
UNION ALL
SELECT 'citas_por_veterinario', u.nombre::TEXT, COUNT(*)::BIGINT
FROM citas c
JOIN usuarios u ON u.id = c.veterinario_id
GROUP BY u.id, u.nombre
UNION ALL
SELECT 'pacientes_por_especie', p.especie::TEXT, COUNT(*)::BIGINT
FROM pacientes p
WHERE p.activo = TRUE
GROUP BY p.especie
UNION ALL
SELECT 'atenciones_por_fecha', TO_CHAR(e.registrado_en::DATE, 'YYYY-MM-DD'), COUNT(*)::BIGINT
FROM expedientes_clinicos e
GROUP BY e.registrado_en::DATE;

COMMIT;
