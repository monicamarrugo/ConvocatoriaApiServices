-- Catálogo de perfiles de la convocatoria docente 2026 (UTF-8).
-- Base: PERFILES DOC1. Medicina 064–086: DOC2.
-- PERFILES CORREGIDOS prevalece para 031, 050, 051 y 052.
-- Sólo modifica public.perfil. No elimina perfiles, no cambia códigos ni asignaciones.
-- Ejecutar después del respaldo, con psql -X -v ON_ERROR_STOP=1 -f ARCHIVO.sql
BEGIN;
SET LOCAL client_encoding = 'UTF8';
SET LOCAL lock_timeout = '10s';
CREATE TEMP TABLE perfiles_convocatoria_2026 (
    codigo text PRIMARY KEY CHECK (codigo ~ '^[0-9]{3}$'),
    descripcion text NOT NULL CHECK (btrim(descripcion) <> '')
) ON COMMIT DROP;
INSERT INTO pg_temp.perfiles_convocatoria_2026 (codigo, descripcion) VALUES
('001', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Administración de Empresas
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 2
AREA DE CONVOCATORIA: Mercadeo estratégico y gestión de mercados
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Administrador(a) de Empresas
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Administración, Mercadeo, Marketing, Gerencia de Mercadeo, Dirección de Marketing, Gestión Comercial, Ciencias sociales: mención gerencia, o áreas afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Estrategias de Marketing Mix$ficha$),
('002', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Administración Industrial
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Producción y operaciones
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Administrador(a) Industrial
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Producción y Operaciones, Gestión de Operaciones, Gerencia de Producción, Dirección de Operaciones
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Simulación de procesos, diseño de producto, sistemas de producción, mejoramiento de procesos$ficha$),
('003', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Contaduría Pública
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Contabilidad: Contabilidad financiera
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Contador(a) público(a)
TÍTULO DE POSGRADO: Maestría y/o doctorado en Contabilidad, Contabilidad Financiera, Finanzas, Ciencias Financieras, Finanzas Corporativas, Administración con énfasis o profundización en Finanzas y/o en inversiones y seguros
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Derivados financieros: aspectos financieros, tratamiento contable de acuerdo a las Normas Internacionales de Información Financiera (NIIF) y contabilidad de cobertura$ficha$),
('004', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Contaduría Pública
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Ciencias Conexas: Administración, Contabilidad y Finanzas Públicas
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Contador(a) público(a)
TÍTULO DE POSGRADO: Maestría y/o doctorado en Administración Pública, Gestión Pública, Gobierno, Finanzas Públicas, Hacienda Pública, Ciencia Política y Gobierno, Políticas Públicas o áreas afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Contabilidad y presupuestos públicos en Colombia: marco normativo, reconocimiento de hechos económicos, estructura presupuestal y articulación entre la información contable, presupuestal y financiera de las entidades públicas$ficha$),
('005', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Contaduría Pública
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Contabilidad: Contabilidad financiera, instrumentos financieros y Normas Internacionales de Información Financiera (NIIF)
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Contador(a) público(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Contabilidad, Contabilidad Financiera, Finanzas, Finanzas Corporativas, Ciencias Financieras, Administración con énfasis o profundización en Negocios y Finanzas
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Tratamiento contable y financiero de instrumentos financieros de acuerdo a las Normas Internacionales de Información Financiera (NIIF)$ficha$),
('006', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Contaduría Pública
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Contabilidad, control y aseguramiento: Contabilidad de Gestión y Control Organizacional
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Contador(a) público(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Contabilidad, Contabilidad de Gestión, Auditoría, Auditoría y Aseguramiento, Control, Administración, Gestión Organizacional, Gerencia
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Contabilidad de gestión, el control organizacional y su relación con la auditoría del talento humano$ficha$),
('007', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Contaduría Pública
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Contabilidad: Contabilidad Financiera, Información Financiera y Procesos Contables
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Contador(a) público(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Contabilidad, Contabilidad Financiera, Finanzas, Administración con énfasis o profundización en Finanzas, Administración de Negocios con énfasis o profundización financiera o contable
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Reconocimiento, medición, presentación y revelación del impuesto a las ganancias, con énfasis en activos y pasivos por impuesto diferido, diferencias temporarias y conciliación entre bases contables y fiscales, de acuerdo con las Normas Internacionales de Información Financiera$ficha$),
('008', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Contaduría Pública
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Ciencias Conexas: Gestión de Tecnologías de Información, Analítica de Datos e Innovación Digital
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Contador(a) público(a) o Administrador(a) de Empresas
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Gestión de la Innovación, Gestión de la Innovación y la Tecnología, Tecnologías de la Información, Sistemas de Información, Analítica de Datos, Analítica de Negocios, Ciencia de Datos, Inteligencia de Negocios, Transformación Digital, Dirección Estratégica de Tecnologías de la Información, o áreas afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Aplicación de inteligencia artificial, analítica de datos y tecnologías emergentes en los sistemas de información contable, el análisis de negocios y la toma de decisiones empresariales$ficha$),
('009', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Contaduría Pública
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Ciencias conexas: administración, gestión organizacional y talento humano
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Contador(a) público(a) o Administrador(a) de Empresas
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Administración, Administración de Empresas, Administración de Negocios, Gestión Organizacional, Dirección de Empresas, Gerencia Empresarial, Gerencia Estratégica, Gestión del Talento Humano, Gerencia del Talento Humano, Desarrollo Organizacional o en áreas afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Aplicación del proceso administrativo y de la gestión estratégica del talento humano al desempeño y desarrollo sostenible de las organizaciones$ficha$),
('010', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Contaduría Pública
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Ciencias Conexas: Finanzas, Formulación y Evaluación de Proyectos
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Contador(a) público(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Finanzas, Finanzas Corporativas, Administración Financiera, Gerencia Financiera, Administración de Proyectos, Gerencia de Proyectos, Gestión de Proyectos, Evaluación de Proyectos, Administración con énfasis o profundización en Finanzas o Proyectos
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Formulación y evaluación financiera de proyectos de inversión: construcción y análisis financiero de proyectos, criterios de decisión, análisis de riesgo y toma de decisiones de inversión$ficha$),
('011', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Economía
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Análisis de Datos - Análisis Multivariados
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Economista
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Análisis de Datos, Estadística, Economía
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Análisis de Datos - Análisis Multivariados - Investigación Aplicada$ficha$),
('012', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Administración de Empresas
MODALIDAD: Distancia
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Administración
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Administrador(a) de Empresas
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Administración, Administración de Empresas, Administración de Negocios, Dirección de Empresas, Gestión Organizacional o Gerencia
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes. Para el caso específico de docentes de programas a distancia el año de experiencia docente deberá ser acreditada en la metodología a distancia y/o virtual en educación superior.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Teorías administrativas - Proceso administrativo - Enfoques contemporáneos de la administración$ficha$),
('013', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Administración de Empresas
MODALIDAD: Distancia
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Contabilidad administrativa y gestión financiera empresarial
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Administrador(a) de Empresas o Contador(a) Público(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Finanzas, Administración Financiera, Gerencia Financiera, Contabilidad, Ciencias Contables, Contabilidad y Finanzas, Finanzas Corporativas, Tributación, Gerencia Tributaria o Administración con énfasis o profundización en Finanzas
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes. Para el caso específico de docentes de programas a distancia el año de experiencia docente deberá ser acreditada en la metodología a distancia y/o virtual en educación superior.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Análisis de costos, resultados e indicadores financieros de una empresa para la toma de decisiones gerenciales, considerando sus implicaciones tributarias$ficha$),
('014', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Administración de Empresas Turísticas y Hoteleras
MODALIDAD: Distancia
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Hospitalidad y gestión de servicios de alimentos y bebidas
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Administrador(a) de Empresas Turísticas y Hoteleras, Administrador(a) Turístico(a) y Hotelero(a), Profesional en Gastronomía o Ingeniero(a) de Alimentos
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Turismo, Planificación y Gestión del Turismo, Gestión Hotelera, Gestión e Innovación en Eventos y Gastronomía o Ingeniería de Alimentos
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes. Para el caso específico de docentes de programas a distancia el año de experiencia docente deberá ser acreditada en la metodología a distancia y/o virtual en educación superior.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Operación de servicios de alimentos y bebidas en establecimientos turísticos y hoteleros: organización y control de los procesos de recepción, almacenamiento, producción y prestación del servicio$ficha$),
('015', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Administración de Empresas Turísticas y Hoteleras
MODALIDAD: Distancia
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Experiencias turísticas, agencia de viajes y hotelería
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Administrador(a) de Empresas Turísticas y Hoteleras, Administrador(a) Turística y Hotelera o Administrador(a) de Turismo
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Turismo, Gestión Hotelera, Dirección y Organización de Empresas Turísticas, Planificación y Gestión del Turismo
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes. Para el caso específico de docentes de programas a distancia el año de experiencia docente deberá ser acreditada en la metodología a distancia y/o virtual en educación superior.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Diseño y gestión de productos y experiencias turísticas; operación e intermediación de servicios turísticos; agencias de viajes, guianza y transporte aéreo; y gestión del turismo de reuniones y eventos (MICE)$ficha$),
('016', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Administración Financiera
MODALIDAD: Distancia
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Finanzas y Mercados de Capitales
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Administrador(a) Financiero(a), Profesional en Finanzas y Negocios Internacionales o Administrador(a) en Finanzas y Negocios Internacionales
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Finanzas, Administración Financiera, Mercados Financieros, Finanzas Corporativas, Inversiones y Gestión de Riesgos Financieros
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes. Para el caso específico de docentes de programas a distancia el año de experiencia docente deberá ser acreditada en la metodología a distancia y/o virtual en educación superior.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Análisis de instrumentos de renta fija y renta variable$ficha$),
('017', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Administración Financiera
MODALIDAD: Distancia
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Emprendimiento, Innovación y Desarrollo Empresarial
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Administrador (a) Financiero (a), Administrador (a) de Empresas, Profesional en Finanzas, Economista o Contador (a) Público (a).
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Emprendimiento, Innovación, Administración, Gestión Empresarial o Dirección estratégica, Finanzas o áreas afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes. Para el caso específico de docentes de programas a distancia el año de experiencia docente deberá ser acreditada en la metodología a distancia y/o virtual en educación superior.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Análisis financiero de un emprendimiento mediante la proyección de flujos de caja$ficha$),
('018', $ficha$FACULTAD: Ciencias Económicas
PROGRAMA: Administración Pública
MODALIDAD: Distancia
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Organización y funcionamiento del Estado
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Administrador(a) Público(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Administración Pública o Derecho Administrativo
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes. Para el caso específico de docentes de programas a distancia el año de experiencia docente deberá ser acreditada en la metodología a distancia y/o virtual en educación superior.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Ramas del poder público$ficha$),
('019', $ficha$FACULTAD: Ciencias Exactas y Naturales
PROGRAMA: Biología
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Botánica de plantas no vasculares y Micología de macrohongos
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Biólogo(a) o Ingeniero(a) Forestal
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Ciencias-Biología, Biología, Biología Vegetal, Gestión Ambiental, Ciencias Biológicas o Ciencias Naturales
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Estado del arte del conocimiento de plantas no vasculares (musgos, hepáticas y antoceros) y Macrohongos en Colombia y la región Caribe, con énfasis en sistemática, taxonomía, y manejo de colecciones de herbario y fungario$ficha$),
('020', $ficha$FACULTAD: Ciencias Exactas y Naturales
PROGRAMA: Biología
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Botánica de plantas vasculares
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Biólogo(a) o Ingeniero(a) Forestal
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Ciencias-Biología, Biología, Biología Vegetal, Gestión Ambiental, Ciencias Biológicas o Ciencias Naturales
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Estado del arte del conocimiento de plantas vasculares (licófitos, helechos, gimnospermas y angiospermas) en Colombia y la región Caribe, con énfasis en sistemática, taxonomía y manejo de colecciones de herbario$ficha$),
('021', $ficha$FACULTAD: Ciencias Exactas y Naturales
PROGRAMA: Matemáticas
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Estadística, Probabilidad y Análisis de Datos
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Matemático(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Matemáticas, Ciencias, Estadística, Estadística Aplicada o Ciencia de Datos
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Teorema central del límite y sus aplicaciones en la estadística actual$ficha$),
('022', $ficha$FACULTAD: Ciencias Exactas y Naturales
PROGRAMA: Matemáticas
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Álgebra
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Matemático(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Matemáticas o Ciencias
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Teorema espectral y sus aplicaciones$ficha$),
('023', $ficha$FACULTAD: Ciencias Exactas y Naturales
PROGRAMA: Química
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Fisicoquímica experimental o Química cuántica
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Químico(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Química o Ciencias
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: El experimento de Millikan y la determinación de la carga del electrón$ficha$),
('024', $ficha$FACULTAD: Ciencias Exactas y Naturales
PROGRAMA: Química
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Química Analítica con énfasis en el área de Electroquímica
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Químico(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Química o Ciencias
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Fundamentos de voltametría y su aplicación al análisis químico$ficha$),
('025', $ficha$FACULTAD: Ciencias Farmacéuticas
PROGRAMA: Química Farmacéuticas
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Farmacia comunitaria
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Químico(a) Farmacéutico(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Farmacia Asistencial, Farmacia Clínica o Farmacología Clínica
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Automedicación, autoprescripción y uso adecuado de los medicamentos$ficha$),
('026', $ficha$FACULTAD: Ciencias Humanas
PROGRAMA: Filosofía
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Filosofía Antigua
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Filósofo(a) o Licenciado(a) en Filosofía
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Filosofía
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión. Únicamente los perfiles que dentro del requisito de formación incluya a los licenciados se les reconocerá como experiencia profesional la experiencia docente en instituciones de educación básica, media o superior reconocidas por las autoridades competentes.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Relaciones entre ética y política en Aristóteles$ficha$),
('027', $ficha$FACULTAD: Ciencias Humanas
PROGRAMA: Historia
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Historia ambiental
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Historiador(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Historia
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Historia ambiental y transformaciones del territorio en el Caribe en perspectiva global: fuentes, métodos y herramientas para su estudio$ficha$),
('028', $ficha$FACULTAD: Ciencias Humanas
PROGRAMA: Departamento de Humanidades e Idiomas
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Inglés
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Profesional en Lenguas Extranjeras (inglés), Licenciado(a) en Lenguas Modernas con énfasis en inglés, Licenciado(a) en Lenguas extranjeras con énfasis en inglés, Licenciado(a) en Bilingüismo con énfasis en inglés, Licenciado(a) en Inglés, Licenciado(a) en Inglés y Bilingüismo, Licenciado(a) en Educación básica con énfasis en inglés o Filólogo(a) con énfasis en inglés
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Enseñanza de las Lenguas Extranjeras (inglés), Enseñanza de Lenguas Modernas (inglés), Didáctica de la enseñanza del inglés, Didáctica de las lenguas con énfasis en el inglés, Enseñanza del inglés como lengua extranjera, Didáctica del inglés para el aprendizaje autodirigido, Lenguas Extranjeras Aplicadas, Literatura Inglesa- Anglófona, Traducción e interpretación (en inglés), Lingüística Aplicada a la Enseñanza del Inglés o Educación
NIVEL DE INGLÉS: C1 o superior conforme al MCER
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión. Únicamente los perfiles que dentro del requisito de formación incluya a los licenciados se les reconocerá como experiencia profesional la experiencia docente en instituciones de educación básica, media o superior reconocidas por las autoridades competentes.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Second conditional (Present Unreal Conditional) desde un enfoque comunicativo integrando tecnologías de información y comunicación$ficha$),
('029', $ficha$FACULTAD: Ciencias Humanas
PROGRAMA: Lingüística y Literatura
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Lingüística
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Lingüista; Profesional en Lingüística y Literatura, Filólogo(a), Licenciado(a) en Español/Lengua Castellana, Licenciado(a) en Humanidades con énfasis en Español/Lengua Castellana, Licenciado(a) en Español y Lenguas Extranjeras
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Lingüística, Lingüística Hispánica/Española, Lingüística Aplicada, Lingüística Computacional, Filología Hispánica/Española o Ciencias del Lenguaje
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión. Únicamente los perfiles que dentro del requisito de formación incluya a los licenciados se les reconocerá como experiencia profesional la experiencia docente en instituciones de educación básica, media o superior reconocidas por las autoridades competentes.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Lingüística de corpus y el procesamiento del lenguaje natural (PLN): fundamentos, métodos y aplicaciones al análisis lingüístico, incluido el estudio de la variación lingüística$ficha$),
('030', $ficha$FACULTAD: Ciencias Humanas
PROGRAMA: Profesional Universitario en Lenguas Extranjeras
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Inglés y/o francés
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Profesional Universitario en Lenguas Extranjeras, Profesional en Lenguas Extranjeras, Licenciado(a) en Lenguas Modernas con Énfasis en Inglés y/o Francés, Profesional en Lenguas Modernas y Cultura, Licenciado(a) en Lenguas Extranjeras con Énfasis en Inglés y/o Francés, Licenciado(a) en Lenguas Extranjeras, Licenciado(a) en Lenguas Extranjeras con Énfasis en Inglés, Licenciado(a) en Filología e Idiomas – Inglés, Licenciado(a) en Filología e Idiomas – Francés, Licenciado(a) en Español y Lenguas Extranjeras con Énfasis en Inglés y/o Francés, Licenciado(a) en Lengua Castellana, Inglés y Francés, Licenciado(a) en Bilingüismo con Énfasis en Inglés y Español, Profesional en Lenguas Modernas, Licenciado(a) en Lenguas Extranjeras con Énfasis en Inglés y Español, Licenciado(a) en Lenguas Modernas con Énfasis en Inglés o Licenciado(a) en Lenguas Modernas con Énfasis en Francés
TÍTULO DE POSGRADO: Maestría y/o Doctorado en: Lenguas Extranjeras Aplicadas, Docencia de Idiomas, Enseñanza de las Lenguas Extranjeras, Enseñanza del inglés, Didáctica del Inglés, Literatura inglesa/anglófona, Literatura francesa/francófona, Traducción (inglés y/o francés), Traducción e interpretación (inglés y/o francés), Estudios multiculturales (inglés y/o francés), Relaciones Internacionales, Cooperación Internacional (inglés y/o francés) o Lingüística aplicada a la enseñanza del inglés y/o francés
NIVEL DE LENGUA EXTRANJERA: C1 o superior (inglés y/o francés) conforme al MCER
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión. Únicamente los perfiles que dentro del requisito de formación incluya a los licenciados se les reconocerá como experiencia profesional la experiencia docente en instituciones de educación básica, media o superior reconocidas por las autoridades competentes.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Interculturalidad, tecnologías para las Lenguas Extranjeras$ficha$),
('031', $ficha$FACULTAD: Ciencias Sociales y Educación
PROGRAMA: Comunicación Social
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 2
AREA DE CONVOCATORIA: Comunicación Social - Comunicación Digital
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Comunicador(a) social y (-) periodista, Comunicador(a) digital, Publicista, Comunicador(a) Audiovisual, Diseñador(a) Gráfico, Profesional en áreas afines a la Comunicación Social
TÍTULO DE POSGRADO: Maestría y/o Doctorado en: Comunicación Digital, Marketing Digital, Publicidad Digital, Periodismo y Comunicación Digital, Periodismo de Datos Digital, Narrativas Digitales, Comunicación, Industrias Culturales y Creativas, Tecnología de la Información y Comunicación, Comunicación, culturas digitales y visualización de datos, Generación y Gestión de contenidos digitales, Comunicación y creación interactiva, Comunicación creativa y medios emergentes, Comunicación transmedia o Narrativas transmedia
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Estrategias de comunicación transmedia para la gestión de comunidades y contenidos en plataformas digitales$ficha$),
('032', $ficha$FACULTAD: Ciencias Sociales y Educación
PROGRAMA: Licenciatura en Educación con Énfasis en Ciencias Sociales y Ambientales
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 2
AREA DE CONVOCATORIA: Enseñanza de las ciencias sociales
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Licenciado(a) en educación con énfasis en ciencias sociales y ambientales, Licenciado(a) en ciencias sociales (solo o con otra opción o con énfasis), Licenciado(a) en educación básica con énfasis en ciencias sociales, Licenciado(a) en pedagogía y sociales, Licenciado(a) en educación con énfasis o especialidad en ciencias sociales (solo, con otra opción o énfasis), Licenciado(a) en estudios sociales y humanos, Licenciado(a) en estudios sociales y desarrollo local, Licenciado(a) en pedagogía y/o didáctica de las ciencias sociales (solo o con otra opción, con énfasis), Licenciado(a) en pedagogía y didáctica de las ciencias sociales y artes, Licenciado(a) en pedagogía con énfasis en ciencias sociales o Licenciado(a) en ciencias sociales y gestión del desarrollo
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Ciencias Sociales, Educación y/o afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión. Únicamente los perfiles que dentro del requisito de formación incluya a los licenciados se les reconocerá como experiencia profesional la experiencia docente en instituciones de educación básica, media o superior reconocidas por las autoridades competentes.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: La enseñanza en las Ciencias Sociales y su articulación con la práctica pedagógica$ficha$),
('033', $ficha$FACULTAD: Ciencias Sociales y Educación
PROGRAMA: Licenciatura en Educación Infantil
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Fundamentos de las actividades rectoras
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Licenciado (a) en Pedagogía Infantil, Licenciado (a) en Educación Infantil o Licenciado (a) en Preescolar
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Educación, Pedagogía, Infancia y/o áreas afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión. Únicamente los perfiles que dentro del requisito de formación incluya a los licenciados se les reconocerá como experiencia profesional la experiencia docente en instituciones de educación básica, media o superior reconocidas por las autoridades competentes.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Momentos de la práctica pedagógica en el marco de los lineamientos técnicos de la educación infantil en Colombia$ficha$),
('034', $ficha$FACULTAD: Ciencias Sociales y Educación
PROGRAMA: Licenciatura en Educación Infantil
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Didáctica en Educación inicial - Valoración del desarrollo y Aprendizaje Infantil
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Licenciado(a) en Pedagogía Infantil, Licenciado(a) en Educación Infantil o Licenciado (a) en preescolar
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Educación, Pedagogía, Infancia o áreas afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión. Únicamente los perfiles que dentro del requisito de formación incluya a los licenciados se les reconocerá como experiencia profesional la experiencia docente en instituciones de educación básica, media o superior reconocidas por las autoridades competentes.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Estrategias para la valoración del desarrollo y aprendizaje infantil$ficha$),
('035', $ficha$FACULTAD: Ciencias Sociales y Educación
PROGRAMA: Trabajo Social
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Trabajo Social en procesos comunitarios y salud pública
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Trabajador(a) Social
TÍTULO DE POSGRADO: Maestría y/o Doctorado en: Trabajo Social, Familias y Género, Conflicto Social y Construcción de Paz, Estudios Culturales, Intervención Social, Salud Pública, Salud Colectiva, Ciencias de la Salud, Desarrollo Comunitario, Desarrollo Social, Ciencias Sociales o áreas afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Diseño de una propuesta de intervención social comunitaria en salud pública: diagnóstico participativo de los determinantes sociales de la salud y estrategias de promoción de la salud y prevención de la enfermedad con comunidades del Caribe colombiano$ficha$),
('036', $ficha$FACULTAD: Ciencias Sociales y Educación
PROGRAMA: Trabajo Social
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Trabajo Social con grupos y educación popular
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Trabajador(a) Social
TÍTULO DE POSGRADO: Maestría y/o Doctorado en: Trabajo Social, Familias y Género, Conflicto Social y Construcción de Paz, Estudios Culturales, Intervención Social, Educación Popular, Educación Comunitaria y construcción de paz, Educación y Desarrollo Humano, Desarrollo Comunitario, Desarrollo Social, Ciencias Sociales o áreas afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Diseño metodológico de un proceso de intervención con grupos desde la educación popular: fundamentos conceptuales (pedagogía crítica y diálogo de saberes), dinámica grupal y estrategias participativas para la transformación social$ficha$),
('037', $ficha$FACULTAD: Derecho y Ciencias Políticas
PROGRAMA: Derecho
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Derecho Laboral - Individual
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Abogado(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Derecho, Derecho Laboral, Derecho Laboral y Seguridad Social, Derecho del Trabajo y de la Seguridad Social
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Problemáticas contemporáneas en el derecho laboral individual colombiano$ficha$),
('038', $ficha$FACULTAD: Derecho y Ciencias Políticas
PROGRAMA: Derecho
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Derecho Laboral - Seguridad Social
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Abogado(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Derecho, Derecho Laboral, Derecho Laboral y Seguridad Social, Derecho del Trabajo y de la Seguridad Social
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Responsabilidades jurídicas derivadas de los riesgos laborales (Sistema de Gestión de Seguridad y Salud en el Trabajo)$ficha$),
('039', $ficha$FACULTAD: Derecho y Ciencias Políticas
PROGRAMA: Derecho
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Derecho Público
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Abogado(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Derecho, Derecho Constitucional o Derecho Público
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Acción pública de constitucionalidad en Colombia$ficha$),
('040', $ficha$FACULTAD: Derecho y Ciencias Políticas
PROGRAMA: Derecho
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Derecho Administrativo - empleo público
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Abogado(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Derecho, Derecho Público o Derecho Administrativo
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Régimen jurídico del empleo público, derechos laborales y diferencias frente al régimen laboral privado$ficha$),
('041', $ficha$FACULTAD: Derecho y Ciencias Políticas
PROGRAMA: Derecho
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Derecho Administrativo - régimen sancionatorio
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Abogado(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Derecho, Derecho Público, Derecho Administrativo o Derecho Económico
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Hacienda pública y potestades fiscales y sancionatorias en Colombia$ficha$),
('042', $ficha$FACULTAD: Derecho y Ciencias Políticas
PROGRAMA: Derecho
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Derecho Penal y Procesal Penal
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Abogado(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Derecho Penal
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Características del sistema procesal penal acusatorio en Colombia$ficha$),
('043', $ficha$FACULTAD: Derecho y Ciencias Políticas
PROGRAMA: Derecho
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 2
AREA DE CONVOCATORIA: Derecho Penal y Procesal Penal
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Abogado(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Derecho, Derecho Penal, Derecho Procesal Penal o Ciencias Penales y Criminológicas
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Desafíos de la Criminología moderna$ficha$),
('044', $ficha$FACULTAD: Derecho y Ciencias Políticas
PROGRAMA: Derecho
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Derecho Privado - Civil y de Familia
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Abogado(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Derecho, Derecho Privado, Derecho de Familia, Derecho Civil o Derecho Civil y de Familia
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: La responsabilidad civil en el derecho de familia$ficha$),
('045', $ficha$FACULTAD: Derecho y Ciencias Políticas
PROGRAMA: Derecho
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Derecho Privado - Marítimo, portuario y turístico
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Abogado(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Derecho, Derecho Privado, Derecho Civil, Derecho Comercial, Derecho del Comercio y de la Responsabilidad Civil, Derecho de los Contratos, Derecho Privado y de los Negocios o Derecho Internacional del Mar y Marítimo
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: El contrato de remolque en derecho marítimo. Los remedios frente a su incumplimiento$ficha$),
('046', $ficha$FACULTAD: Derecho y Ciencias Políticas
PROGRAMA: Derecho
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Derecho Privado - Contratos
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Abogado(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Derecho, Derecho Privado, Derecho Civil, Derecho Comercial, Derecho del Comercio y la Responsabilidad Civil, Derecho de los Contratos o Derecho Privado y de los Negocios
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: El contrato de viaje combinado. Remedios frente a su incumplimiento$ficha$),
('047', $ficha$FACULTAD: Enfermería
PROGRAMA: Enfermería
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Urgencias y cuidados intensivos del adulto
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Enfermera(o)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Enfermería o Enfermería en Cuidado Crítico
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Cuidado al paciente adulto en estado critico$ficha$),
('048', $ficha$FACULTAD: Enfermería
PROGRAMA: Enfermería
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Materno perinatal
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Enfermera(o)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Enfermería o Enfermería materno perinatal
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Cuidado de enfermería en el trabajo de parto y parto en las urgencias obstétricas$ficha$),
('049', $ficha$FACULTAD: Enfermería
PROGRAMA: Enfermería
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Cuidado integral al adulto hospitalizado en unidades médicas y quirúrgicas
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Enfermera(o)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Enfermería o Enfermería en Cuidado Crítico
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Adulto hospitalizado en situaciones médicas o quirúrgicas$ficha$),
('050', $ficha$FACULTAD: Enfermería
PROGRAMA: Administración de Servicios de Salud
MODALIDAD: Distancia
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Ética empresarial, bioética e investigación
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Administrador(a) de Servicios de Salud o Enfermera(o)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Bioética, Ética y bioética, Bioética y Ética de la Investigación o Bioderecho y Bioética
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes. Para el caso específico de docentes de programas a distancia el año de experiencia docente deberá ser acreditada en la metodología a distancia y/o virtual en educación superior.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Ética empresarial y desempeño laboral en organizaciones$ficha$),
('051', $ficha$FACULTAD: Enfermería
PROGRAMA: Administración de Servicios de Salud
MODALIDAD: Distancia
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Planeación y Facturación en Salud
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Administrador(a) de Servicios de Salud
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Administración de Salud, Gestión de Servicios de la Salud o áreas afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes. Para el caso específico de docentes de programas a distancia el año de experiencia docente deberá ser acreditada en la metodología a distancia y/o virtual en educación superior.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Modelos de negociación en salud y facturación en salud$ficha$),
('052', $ficha$FACULTAD: Enfermería
PROGRAMA: Seguridad y Salud en el Trabajo
MODALIDAD: Distancia
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 2
AREA DE CONVOCATORIA: Seguridad y Salud en el Trabajo
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Profesional en Salud Ocupacional, Salud y Seguridad en el Trabajo o Ingeniero(a) Industrial
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Seguridad y Salud en el Trabajo o áreas afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes. Para el caso específico de docentes de programas a distancia el año de experiencia docente deberá ser acreditada en la metodología a distancia y/o virtual en educación superior.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Gestión integrada de la seguridad y salud laboral en el sector industrial$ficha$),
('053', $ficha$FACULTAD: Ingeniería
PROGRAMA: Ingeniería Civil
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Vías
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Ingeniero(a) Civil
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Ingeniería con énfasis en Vías o áreas afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Uso de Sistemas de Información Geográfica en la planeación en proyectos de infraestructura vial: análisis espacial y multicriterio para la selección de alternativas de trazado$ficha$),
('054', $ficha$FACULTAD: Ingeniería
PROGRAMA: Ingeniería Civil
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Vías y Transporte
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Ingeniero(a) Civil o Ingeniero(a) de Vías y Transporte
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Ingeniería con énfasis en vías, transporte o áreas afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Desarrollo integral de un proyecto vial: caso de estudio incluye prefactibilidad, factibilidad y diseño$ficha$),
('055', $ficha$FACULTAD: Ingeniería
PROGRAMA: Ingeniería Civil
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Hidráulica y Ciencias del Mar
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Ingeniero(a) Civil
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Ciencias de Mar, Ingeniería con énfasis en Hidráulica de Costas o áreas afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Morfodinámica de playas ante eventos extremos$ficha$),
('056', $ficha$FACULTAD: Ingeniería
PROGRAMA: Ingeniería Civil
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Estructuras
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Ingeniero(a) Civil
TÍTULO DE POSGRADO: Maestría y/o Doctorado en estructuras, Ingeniería con énfasis en Estructuras o áreas afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Criterios de diseño sismo resistente de edificaciones$ficha$),
('057', $ficha$FACULTAD: Ingeniería
PROGRAMA: Ingeniería Civil
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 2
AREA DE CONVOCATORIA: Construcciones, Gerencia de Proyectos de Construcción
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Ingeniero(a) Civil
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Ingeniería con énfasis en Construcciones, Gerencia de Proyectos de Construcción o áreas afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Control de proyectos de obras civiles empleando BIM con estándares internacionales$ficha$),
('058', $ficha$FACULTAD: Ingeniería
PROGRAMA: Ingeniería Civil
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Geotecnia
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Ingeniero(a) Civil
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Geotecnia, Ingeniería con énfasis en Geotecnia o áreas afines
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Análisis de estabilidad de taludes con el método de elementos finitos$ficha$),
('059', $ficha$FACULTAD: Ingeniería
PROGRAMA: Ingeniería de Alimentos
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 2
AREA DE CONVOCATORIA: Básicas de ingeniería
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Ingeniero(a) de alimentos
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Ingeniería o Ingeniería de Alimentos
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Viscoelasticidad de fluidos complejos aplicada a los alimentos$ficha$),
('060', $ficha$FACULTAD: Ingeniería
PROGRAMA: Ingeniería de Alimentos
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Tiempo completo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Ingeniería aplicada
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Ingeniero(a) de alimentos
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Ciencia y Tecnología de Alimentos o Tecnología de Alimentos
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Biorecubrimientos comestibles activos para frutas tropicales mínimamente procesados: innovación, conservación y sostenibilidad$ficha$),
('061', $ficha$FACULTAD: Ingeniería
PROGRAMA: Ingeniería de Sistemas
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 2
AREA DE CONVOCATORIA: Tecnologías de la información y la comunicación
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Ingeniero(a) de Sistemas
TÍTULO DE POSGRADO: Maestría y/o Doctorado en: Ingeniería de Sistemas, Ingeniería de Software, Software libre o Ciencias de la Computación
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Cardinalidad en el Modelo Entidad - Relación: Definiciones, ilustraciones y ejemplos$ficha$),
('062', $ficha$FACULTAD: Ingeniería
PROGRAMA: Ingeniería de Software
MODALIDAD: Distancia
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Desarrollo y análisis de software y aplicaciones
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Ingeniero(a) de Software, Ingeniero(a) de Sistemas o Ingeniero(a) de Sistemas y Computación
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Ingeniería de Software, Ingeniería de Sistemas y Computación, Ingeniería, Ciencias de la Computación, Ingeniería Informática o Tecnologías de la Información
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes. Para el caso específico de docentes de programas a distancia el año de experiencia docente deberá ser acreditada en la metodología a distancia y/o virtual en educación superior.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Metodologías de desarrollo de software. Realizar una breve descripción de las tres más utilizadas y en qué contextos se recomienda aplicar cada una$ficha$),
('063', $ficha$FACULTAD: Ingeniería
PROGRAMA: Tecnología en Procesos Industriales
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Ingeniería y Procesos Químicos
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Ingeniero(a) Químico(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Ingeniería, Ingeniería Química, Ingeniería Ambiental, Ingeniería de Petróleos o Energías Renovables
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: La química del petróleo$ficha$),
('064', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 3
AREA DE CONVOCATORIA: Pediatría
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Especialista en Pediatría
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Examen Clínico Objetivo Estructurado en Pediatría$ficha$),
('065', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Inmunología Pediátrica
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Inmunología
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Inmunodeficiencias primarias en pediatría$ficha$),
('066', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 3
AREA DE CONVOCATORIA: Ginecología y Obstetricia
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Especialista en Ginecología y Obstetricia
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Endometriosis$ficha$),
('067', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 2
AREA DE CONVOCATORIA: Anestesiología
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Especialista en Anestesiología o Anestesiología y Reanimación
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Valoración Anestésica Prequirúrgica$ficha$),
('068', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 2
AREA DE CONVOCATORIA: Ortopedia
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Especialista en Ortopedia y Traumatología
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Biocompuestos para regenerar tejidos óseos$ficha$),
('069', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Otorrinolaringología
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Especialista en Otorrinolaringología
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Vértigo$ficha$),
('070', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 2
AREA DE CONVOCATORIA: Urología
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Especialista en Urología
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Innovaciones en Cáncer de Próstata$ficha$),
('071', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 3
AREA DE CONVOCATORIA: Neurocirugía
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Especialista en Neurocirugía
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Innovaciones en manejo quirúrgico de epilepsia$ficha$),
('072', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 3
AREA DE CONVOCATORIA: Radiología
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Especialista en Radiología
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Imágenes en Abdomen$ficha$),
('073', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 2
AREA DE CONVOCATORIA: Dermatología
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Especialista en Dermatología
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Psoriasis$ficha$),
('074', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Neumología
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Especialista en Neumología
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Fibrosis Pulmonar$ficha$),
('075', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Semiología
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Especialista en Gastroenterología
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Examen Clínico Objetivo Estructurado en Gastroenterología$ficha$),
('076', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Semiología
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Especialista en Cardiología
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Examen Clínico Objetivo Estructurado Cardiovascular$ficha$),
('077', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Morfología
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Ciencias Básicas
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Anatomía humana en la era de la IA$ficha$),
('078', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 2
AREA DE CONVOCATORIA: Medicina Crítica y Cuidado Intensivo
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Especialista en Medicina Crítica y Cuidado Intensivo
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Choque cardiogénico$ficha$),
('079', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Bioquímica
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Medico(a) o Biólogo(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Bioquímica
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Metabolismo de nucleótidos$ficha$),
('080', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 2
AREA DE CONVOCATORIA: Farmacología
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Farmacología
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Práctica de Farmacología Clínica Cardiovascular Simulada$ficha$),
('081', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Microbiología
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Microbiólogo(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Microbiología
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Leishmaniasis$ficha$),
('082', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Microbiología
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a), Odontólogo(a) o Bacteriólogo(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Microbiología Clínica
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Biofilm como agente etiológico$ficha$),
('083', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Investigación Biomédica e investigación tecnológica
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Medicina Tropical
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Biología molecular en enfermedades transmisibles$ficha$),
('084', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Medicina Familiar
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Especialista en Medicina Familiar
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Rol del Médico dentro del Sistema de Salud colombiano$ficha$),
('085', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Salud Pública
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Salud Pública
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Atención médica en primer nivel de atención bajo el modelo de Colombia$ficha$),
('086', $ficha$FACULTAD: Medicina
PROGRAMA: Medicina
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Estadística Clínica
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Médico(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Estadística Aplicada y Ciencia de Datos
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Análisis de datos usando software R$ficha$),
('087', $ficha$FACULTAD: Odontología
PROGRAMA: Odontología
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Endodoncia
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Odontólogo(a)
TÍTULO DE POSGRADO: Especialista en Endodoncia
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Imagenología Craneofacial$ficha$),
('088', $ficha$FACULTAD: Odontología
PROGRAMA: Odontología
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Cirugía Maxilofacial o Cirugía Oral
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Odontólogo(a)
TÍTULO DE POSGRADO: Especialista en Cirugía Maxilofacial o Cirugía Oral
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Patología Cráneo Facial$ficha$),
('089', $ficha$FACULTAD: Odontología
PROGRAMA: Odontología
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Patología, Cirugía Bucal y Forense
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Odontólogo(a)
TÍTULO DE POSGRADO: Especialista en Patología y Cirugía Bucal
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Patología bucal como herramienta para la identificación humana y la investigación forense$ficha$),
('090', $ficha$FACULTAD: Odontología
PROGRAMA: Odontología
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Estomatología y Cirugía Oral
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Odontólogo(a)
TÍTULO DE POSGRADO: Especialista en Estomatología y Cirugía Oral
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Manejo Integral de las Urgencias en Odontología$ficha$),
('091', $ficha$FACULTAD: Odontología
PROGRAMA: Odontología
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 2
AREA DE CONVOCATORIA: Odontopediatría y Ortopedia Maxilar
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Odontólogo(a)
TÍTULO DE POSGRADO: Especialista en Odontopediatría y Ortopedia Maxilar
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Cariología$ficha$),
('092', $ficha$FACULTAD: Odontología
PROGRAMA: Odontología
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 2
AREA DE CONVOCATORIA: Rehabilitación Oral
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Odontólogo(a)
TÍTULO DE POSGRADO: Especialista en Rehabilitación Oral o Prostodoncia
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Innovación en Odontología Digital$ficha$),
('093', $ficha$FACULTAD: Odontología
PROGRAMA: Odontología
MODALIDAD: Presencial
TIPO DE VINCULACIÓN (DEDICACIÓN): Medio tiempo
NÚMERO DE VACANTES A PROVEER: 1
AREA DE CONVOCATORIA: Investigación
TÍTULO(S) PROFESIONAL UNIVERSITARIO: Odontólogo(a)
TÍTULO DE POSGRADO: Maestría y/o Doctorado en Epidemiologia o Salud Publica
EXPERIENCIA DOCENTE UNIVERSITARIA: Mínimo un (1) año de experiencia desarrollada en Instituciones de Educación Superior debidamente reconocidas por las autoridades competentes.
EXPERIENCIA PROFESIONAL NO DOCENTE: Mínimo dos (2) años de experiencia en el ejercicio de la profesión.
TEMÁTICA PARA LA PRUEBA DE COMPETENCIAS ACADÉMICAS: Perspectivas actuales en Epidemiología y Salud Pública$ficha$);

DO $validar$
BEGIN
    IF (SELECT count(*) FROM pg_temp.perfiles_convocatoria_2026) <> 93 THEN
        RAISE EXCEPTION 'El catálogo debe contener 93 fichas.';
    END IF;
END
$validar$;

SELECT count(*) FILTER (WHERE p.codigo IS NULL) AS nuevos,
       count(*) FILTER (WHERE p.codigo IS NOT NULL AND
           (p.nombre, p.descripcion) IS DISTINCT FROM (f.codigo, f.descripcion)) AS por_actualizar,
       count(*) FILTER (WHERE (p.nombre, p.descripcion) IS NOT DISTINCT FROM (f.codigo, f.descripcion)) AS sin_cambios
FROM pg_temp.perfiles_convocatoria_2026 f LEFT JOIN public.perfil p USING (codigo);

INSERT INTO public.perfil AS p (codigo, nombre, descripcion)
SELECT codigo, codigo, descripcion FROM pg_temp.perfiles_convocatoria_2026 ORDER BY codigo
ON CONFLICT (codigo) DO UPDATE
SET nombre = EXCLUDED.nombre, descripcion = EXCLUDED.descripcion
WHERE (p.nombre, p.descripcion) IS DISTINCT FROM (EXCLUDED.nombre, EXCLUDED.descripcion);

DO $comprobar$
BEGIN
    IF EXISTS (SELECT 1 FROM pg_temp.perfiles_convocatoria_2026 f LEFT JOIN public.perfil p USING (codigo)
               WHERE (p.nombre, p.descripcion) IS DISTINCT FROM (f.codigo, f.descripcion)) THEN
        RAISE EXCEPTION 'La verificación de los perfiles falló.';
    END IF;
END
$comprobar$;
COMMIT;
