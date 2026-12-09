-- Ejecutar completo en pgAdmin. Por defecto solo revisa.
-- Si no hay actuaciones ni otros usuarios en la comisión, puede cambiar ejecutar a true.
-- Si hay actuaciones, NO las elimina: muestra cuáles requieren limpieza específica.
BEGIN;
SET LOCAL lock_timeout='10s';
CREATE TEMP TABLE revision_comision_uno (concepto text, detalle text, cantidad bigint) ON COMMIT PRESERVE ROWS;
DO $$
DECLARE
 ejecutar boolean := false;
 u public.usuario%ROWTYPE;
 c record;
 total bigint;
 bloqueos bigint := 0;
BEGIN
 SELECT * INTO STRICT u FROM public.usuario WHERE lower(nombre_usuario)='comision.uno';
 IF u.id_comision IS NULL OR NOT EXISTS (SELECT 1 FROM public.comision_convocatoria WHERE id=u.id_comision) THEN
  RAISE EXCEPTION 'El usuario no tiene una comisión válida asociada.';
 END IF;
 IF EXISTS (SELECT 1 FROM public.usuario_rol ur JOIN public.rol r ON r.id=ur.rol_id
 WHERE ur.usuario_id=u.id AND r.nombre IN ('ADMINISTRADOR','COMITE_CENTRAL')) THEN
  RAISE EXCEPTION 'No se permite eliminar un usuario administrador o de comisión central.';
 END IF;
 INSERT INTO revision_comision_uno VALUES ('Usuario',u.nombre_usuario,1);
 INSERT INTO revision_comision_uno SELECT 'Comisión',nombre,id FROM public.comision_convocatoria WHERE id=u.id_comision;
 SELECT count(*) INTO total FROM public.usuario WHERE id_comision=u.id_comision AND id<>u.id;
 INSERT INTO revision_comision_uno VALUES ('Otros usuarios en la comisión','Debe ser cero para eliminar la comisión',total);
 bloqueos:=bloqueos+total;
 INSERT INTO revision_comision_uno SELECT 'Asignaciones de perfiles','Se eliminarían las asignaciones, no los perfiles',count(*) FROM public.facultadperfil WHERE id_comision=u.id_comision;
 -- Incluye referencias UUID lógicas que no siempre tienen FK declarada.
 FOR c IN SELECT table_name,column_name FROM information_schema.columns
 WHERE table_schema='public' AND udt_name='uuid' AND column_name LIKE 'usuario%'
 AND table_name NOT IN ('usuario_rol','refresh_token') LOOP
  EXECUTE format('SELECT count(*) FROM public.%I WHERE %I=$1',c.table_name,c.column_name) INTO total USING u.id;
  IF total>0 THEN
   INSERT INTO revision_comision_uno VALUES ('Actuaciones asociadas',c.table_name||'.'||c.column_name,total);
   bloqueos:=bloqueos+total;
  END IF;
 END LOOP;
 IF NOT ejecutar THEN
  INSERT INTO revision_comision_uno VALUES ('Estado','SOLO CONSULTA. No se borró nada.',bloqueos);
  RETURN;
 END IF;
 IF bloqueos>0 THEN
  RAISE EXCEPTION 'Hay actuaciones u otros usuarios asociados. Ejecute en modo consulta y revise el detalle antes de preparar su eliminación.';
 END IF;
 DELETE FROM public.refresh_token WHERE usuario_id=u.id;
 DELETE FROM public.usuario_rol WHERE usuario_id=u.id;
 DELETE FROM public.facultadperfil WHERE id_comision=u.id_comision;
 DELETE FROM public.usuario WHERE id=u.id;
 DELETE FROM public.comision_convocatoria WHERE id=u.id_comision;
 INSERT INTO revision_comision_uno VALUES ('Estado','Usuario, comisión y asignaciones eliminados',1);
END $$;
COMMIT;
-- Este resultado queda visible porque el SELECT es la última instrucción.
SELECT * FROM revision_comision_uno ORDER BY concepto,detalle;
-- Para repetir, use una pestaña NUEVA de Query Tool.
