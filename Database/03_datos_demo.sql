-- =============================================================================
-- Clinica Veterinaria Huellas
-- Script 03: Datos iniciales de demostracion (Costa Rica)
-- =============================================================================

BEGIN;

-- -----------------------------------------------------------------------------
-- 1. Usuarios (Administrador, Veterinarios y Recepcion)
-- -----------------------------------------------------------------------------
INSERT INTO usuarios (codigo, identificacion, nombre, correo, rol, activo) VALUES
    ('USR-001', '1-1120-0456', 'Dra. Valeria Monge Solis',       'vmonge@huellas.cr',   'ADMINISTRADOR', TRUE),
    ('USR-002', '1-1489-0234', 'Dr. Sebastian Araya Brenes',     'saraya@huellas.cr',   'VETERINARIO',   TRUE),
    ('USR-003', '2-0731-0891', 'Dra. Mariana Quesada Valverde',  'mquesada@huellas.cr', 'VETERINARIO',   TRUE),
    ('USR-004', '4-0215-0673', 'Camila Rojas Madrigal',          'crojas@huellas.cr',   'RECEPCION',     TRUE);

-- -----------------------------------------------------------------------------
-- 2. Propietarios
-- -----------------------------------------------------------------------------
INSERT INTO propietarios (identificacion, nombre, telefono, correo, direccion, activo) VALUES
    ('1-1542-0812', 'Andres Villalobos Mora',       '+506 8845-2190', 'andres.villalobos@correo.cr', 'San Jose, Montes de Oca, San Pedro, 150 m sur de la Iglesia', TRUE),
    ('2-0634-0198', 'Sofia Castro Jimenez',         '+506 7012-4488', 'sofia.castro@correo.cr',      'Heredia, Santo Domingo, Barrio El Socorro, casa 22',          TRUE),
    ('3-0498-0721', 'Carlos Eduardo Mendez Fallas', '+506 8321-6509', NULL,                          'Cartago, La Union, Tres Rios, 300 m oeste del parque central', TRUE);

-- -----------------------------------------------------------------------------
-- 3. Pacientes (Mascotas)
-- -----------------------------------------------------------------------------
INSERT INTO pacientes (codigo, propietario_id, nombre, especie, raza, sexo, peso_kg, ficha_extra, activo) VALUES
    (
        'PAC-001',
        (SELECT id FROM propietarios WHERE identificacion = '1-1542-0812'),
        'Canela',
        'Canino',
        'Zaguatito Criollo',
        'HEMBRA',
        14.50,
        '{"vacunas": ["Rabia", "Sextuple"], "alergias": "Ninguna", "microchip": "CR-900118001"}'::jsonb,
        TRUE
    ),
    (
        'PAC-002',
        (SELECT id FROM propietarios WHERE identificacion = '1-1542-0812'),
        'Mishi',
        'Felino',
        'Siames',
        'MACHO',
        4.80,
        '{"vacunas": ["Triple Felina"], "esterilizado": true}'::jsonb,
        TRUE
    ),
    (
        'PAC-003',
        (SELECT id FROM propietarios WHERE identificacion = '2-0634-0198'),
        'Toby',
        'Canino',
        'Golden Retriever',
        'MACHO',
        29.40,
        '{"vacunas": ["Rabia", "Bordetella"], "dieta": "Hipocalorica"}'::jsonb,
        TRUE
    ),
    (
        'PAC-004',
        (SELECT id FROM propietarios WHERE identificacion = '3-0498-0721'),
        'Luna',
        'Felino',
        'Domestico pelo corto',
        'HEMBRA',
        3.95,
        '{"vacunas": ["Triple Felina", "Leucemia"], "observaciones": "Nerviosa en consulta"}'::jsonb,
        TRUE
    );

-- -----------------------------------------------------------------------------
-- 4. Citas (6 citas: se insertan y se actualizan estados para generar auditoria)
-- -----------------------------------------------------------------------------
INSERT INTO citas (codigo, paciente_id, veterinario_id, fecha_hora, motivo, estado) VALUES
    (
        'CIT-001',
        (SELECT id FROM pacientes WHERE codigo = 'PAC-001'),
        (SELECT id FROM usuarios  WHERE codigo = 'USR-002'),
        '2026-12-10 09:00:00-06',
        'Control anual y refuerzo de vacuna sextuple',
        'PROGRAMADA'
    ),
    (
        'CIT-002',
        (SELECT id FROM pacientes WHERE codigo = 'PAC-003'),
        (SELECT id FROM usuarios  WHERE codigo = 'USR-003'),
        '2026-12-11 10:30:00-06',
        'Revision por sacudida frecuente de cabeza y molestia en oido derecho',
        'PROGRAMADA'
    ),
    (
        'CIT-003',
        (SELECT id FROM pacientes WHERE codigo = 'PAC-002'),
        (SELECT id FROM usuarios  WHERE codigo = 'USR-002'),
        '2026-12-12 15:00:00-06',
        'Evaluacion odontologica por mal aliento y sarro leve',
        'PROGRAMADA'
    ),
    (
        'CIT-004',
        (SELECT id FROM pacientes WHERE codigo = 'PAC-004'),
        (SELECT id FROM usuarios  WHERE codigo = 'USR-003'),
        '2026-12-14 11:00:00-06',
        'Desparasitacion trimestral preventiva',
        'PROGRAMADA'
    ),
    (
        'CIT-005',
        (SELECT id FROM pacientes WHERE codigo = 'PAC-001'),
        (SELECT id FROM usuarios  WHERE codigo = 'USR-002'),
        '2026-12-18 10:30:00-06',
        'Seguimiento post-vacunacion y control de peso',
        'PROGRAMADA'
    ),
    (
        'CIT-006',
        (SELECT id FROM pacientes WHERE codigo = 'PAC-004'),
        (SELECT id FROM usuarios  WHERE codigo = 'USR-003'),
        '2026-12-18 14:00:00-06',
        'Reprogramacion de desparasitacion y control general',
        'PROGRAMADA'
    );

-- Transiciones de estado para contar con citas ATENDIDA, CANCELADA y PROGRAMADA
UPDATE citas SET estado = 'ATENDIDA'  WHERE codigo IN ('CIT-001', 'CIT-002', 'CIT-003');
UPDATE citas SET estado = 'CANCELADA' WHERE codigo = 'CIT-004';

-- -----------------------------------------------------------------------------
-- 5. Expedientes clinicos (3 expedientes vinculados a las citas atendidas)
-- -----------------------------------------------------------------------------
INSERT INTO expedientes_clinicos (cita_id, paciente_id, veterinario_id, diagnostico, tratamiento, signos_vitales, cerrado, registrado_en) VALUES
    (
        (SELECT id FROM citas     WHERE codigo = 'CIT-001'),
        (SELECT id FROM pacientes WHERE codigo = 'PAC-001'),
        (SELECT id FROM usuarios  WHERE codigo = 'USR-002'),
        'Paciente clinicamente sano, mucosas rosadas e hidratacion adecuada.',
        'Aplicacion de refuerzo sextuple y desparasitante oral en dosis unica.',
        '{"temperatura_c": 38.5, "frecuencia_cardiaca_lpm": 96, "frecuencia_respiratoria_rpm": 22}'::jsonb,
        TRUE,
        '2026-12-10 09:40:00-06'
    ),
    (
        (SELECT id FROM citas     WHERE codigo = 'CIT-002'),
        (SELECT id FROM pacientes WHERE codigo = 'PAC-003'),
        (SELECT id FROM usuarios  WHERE codigo = 'USR-003'),
        'Otitis externa leve en conducto auditivo derecho sin perforacion timpanica.',
        'Limpieza otica clinica y aplicacion de gotas oticas cada 12 horas durante 7 dias.',
        '{"temperatura_c": 38.8, "frecuencia_cardiaca_lpm": 88, "frecuencia_respiratoria_rpm": 20}'::jsonb,
        TRUE,
        '2026-12-11 11:15:00-06'
    ),
    (
        (SELECT id FROM citas     WHERE codigo = 'CIT-003'),
        (SELECT id FROM pacientes WHERE codigo = 'PAC-002'),
        (SELECT id FROM usuarios  WHERE codigo = 'USR-002'),
        'Gingivitis grado I y acumulacion leve de sarro dental en premolares.',
        'Gel antiseptico oral topico por 10 dias; pendiente profilaxis dental en proxima visita.',
        '{"temperatura_c": 38.3, "frecuencia_cardiaca_lpm": 140, "frecuencia_respiratoria_rpm": 28}'::jsonb,
        FALSE,
        '2026-12-12 15:35:00-06'
    );

COMMIT;
