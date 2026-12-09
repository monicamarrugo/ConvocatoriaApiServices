using ConvocatoriaApiServices.Models;
using ConvocatoriaApiServices.Models.Dtos;
using ConvocatoriaApiServices.Services.Interfaces;
using ConvocatoriaServices.Context.Application;
using ConvocatoriaServices.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using Convocatoria.Application.Documents;

namespace ConvocatoriaApiServices.Services
{
    public class ConvocatoriaService: IConvocatoriaService
    {
        private readonly ApplicationDbContext _context;

        public ConvocatoriaService(ApplicationDbContext context)
        {
            _context = context;
        }

        public List<global::ConvocatoriaServices.Models.Convocatoria> GetAllConvocatorias()
        {
            return _context.Convocatorias.ToList();
        }

        public ConvocatoriaDto EstadoConvocatoria(int IdConvocatoria)
        {
            ConvocatoriaDto convocatoriaResponse = new ConvocatoriaDto();
            global::ConvocatoriaServices.Models.Convocatoria convocatoria = _context.Convocatorias.Where(c => c.codigo.Equals(IdConvocatoria)).First();
            convocatoriaResponse.codigo = convocatoria.codigo;
            convocatoriaResponse.nombre = convocatoria.nombre;
            convocatoriaResponse.fechaInicio = convocatoria.fecha_inicio.ToString("dd-MM-yyyy");
            convocatoriaResponse.fechaFin = convocatoria.fecha_fin.ToString("dd-MM-yyyy");

            convocatoriaResponse.activo = EstaDentroDelRango(convocatoria, DateTime.Today);
            return convocatoriaResponse;
        }

        public bool EstaActiva(int idConvocatoria)
        {
            var convocatoria = _context.Convocatorias.SingleOrDefault(item => item.codigo == idConvocatoria);
            return convocatoria is not null && EstaDentroDelRango(convocatoria, DateTime.Today);
        }

        public bool EstaActivaParaInscripcion(string codigoInscripcion)
        {
            return GetDocumentUploadAvailability(codigoInscripcion).IsCallOpen;
        }

        public DocumentUploadAvailability GetDocumentUploadAvailability(string codigoInscripcion)
        {
            var normalizedCode = codigoInscripcion.Trim().ToUpperInvariant();
            var state = _context.Inscripcion_Convocatorias
                .AsNoTracking()
                .Where(inscripcion => inscripcion.codigo == normalizedCode)
                .Select(inscripcion => new
                {
                    inscripcion.finalizada,
                    inscripcion.Convocatoria.fecha_inicio,
                    inscripcion.Convocatoria.fecha_fin
                })
                .SingleOrDefault();

            if (state is null)
            {
                return new DocumentUploadAvailability(false, false, false);
            }

            var today = DateTime.Today;
            var isCallOpen = state.fecha_inicio.Date <= today && today <= state.fecha_fin.Date;
            return new DocumentUploadAvailability(true, state.finalizada, isCallOpen);
        }

        private static bool EstaDentroDelRango(global::ConvocatoriaServices.Models.Convocatoria convocatoria, DateTime fecha)
        {
            var fechaActual = fecha.Date;
            return convocatoria.fecha_inicio.Date <= fechaActual && fechaActual <= convocatoria.fecha_fin.Date;
        }

        public EvaluacionDto GetCompentenciasAcademicas()
        {
            List<Competencias> competenciasDto = new List<Competencias>();
            List<CompentenciasAcademicas> competencias =  _context.CompentenciasAcademicas.ToList();
            foreach(var competencia in competencias)
            {
                competenciasDto.Add(new Competencias()
                {
                    idCompetencia = competencia.id,
                    descripcion = competencia.descripcion,
                    tipo = competencia.tipo,
                    inferior = competencia.inferior,
                    medio = competencia.medio,
                    superior = competencia.superior,
                    peso = competencia.peso
                });
            }
            EvaluacionDto evaluacionDto = new EvaluacionDto();
            evaluacionDto.competencias = competenciasDto;
            return evaluacionDto;
        }

        public EvaluacionDto GetCompentenciasPonderadas(string codigoInscripcion)
        {
            List<Competencias> competenciasDto = new List<Competencias>();
            List<Detalle_Evaluacion> detalles = new List<Detalle_Evaluacion>();
            List<Evaluacion_Competencia> evaluaciones = _context.Evaluacion_Competencia.Include(ev => ev.Detalle_Evaluacion)
                .ThenInclude(c => c.CompentenciasAcademicas)
                .Where( e => e.codigo_inscripcion.Equals(codigoInscripcion)).ToList();
            int numEvaluaciones = evaluaciones.Count;

          
            foreach (var evaluacion in evaluaciones)
            {
                foreach(var detalle in evaluacion.Detalle_Evaluacion)
                {
                    detalles.Add(detalle);
                }
              
            }

            var resultado = detalles
            .GroupBy(item => item.id_competencia)
            .Select(grupo => new Competencias
            {
                idCompetencia = grupo.Key ?? 0,
                descripcion = grupo.Select(d => d.CompentenciasAcademicas!.descripcion).FirstOrDefault(),
                calificacionPromediada = (double)grupo.Sum(item => item.calificacionPonderada)/ numEvaluaciones
            }).ToList(); 

            EvaluacionDto evaluacionDto = new EvaluacionDto();
            evaluacionDto.competencias = resultado;
            return evaluacionDto;
        }

        public RtaTransaccion SaveEvalucionCompetencia(EvaluacionDto dtoEvaluacion)
        {
            try
            {
                RtaTransaccion rta = new RtaTransaccion();
                var encontrado =  _context.Evaluacion_Competencia
                    .Any(c => c.identificacion_evaluador.Equals(dtoEvaluacion.cabeceraEvaluacion.identificacionEvaluador) 
                    && c.codigo_inscripcion.Equals(dtoEvaluacion.cabeceraEvaluacion.codigoInscripicion));
                if (encontrado)
                {
                    rta.error = "SI";
                    rta.errorDetail = "Usted ya realizó una evaluación a este participante!";
                    return rta;
                }
                
                Evaluacion_Competencia evaluacion = new Evaluacion_Competencia();
                List<Detalle_Evaluacion> detalleEvaluacion = new List<Detalle_Evaluacion>();

                evaluacion.codigo_inscripcion = dtoEvaluacion.cabeceraEvaluacion.codigoInscripicion;
                evaluacion.identificacion_evaluador = dtoEvaluacion.cabeceraEvaluacion.identificacionEvaluador;
                evaluacion.nombre_evaluador = dtoEvaluacion.cabeceraEvaluacion.nombreEvaluador;
                evaluacion.total = dtoEvaluacion.cabeceraEvaluacion.totalEvaluacion;
                evaluacion.observacion = dtoEvaluacion.cabeceraEvaluacion.observacion;
                evaluacion.codigo_perfil = dtoEvaluacion.cabeceraEvaluacion.codigoPerfil;

                foreach (var detalle in dtoEvaluacion.detalleEvaluacion)
                {
                    detalleEvaluacion.Add(new Detalle_Evaluacion()
                    {
                        id_competencia = detalle.idCompetencia,
                        calificacionObtenida = detalle.calificacionObtenida,
                        calificacionPonderada = detalle.calificacionPonderada
                    });
                }
                evaluacion.Detalle_Evaluacion = detalleEvaluacion;
                _context.Evaluacion_Competencia.Add(evaluacion);
                _context.SaveChanges();

                rta.error = "NO";
                rta.mensaje = "Evaluación guardada con exito!";
                return rta;
            }
            catch (Exception ex)
            {
                RtaTransaccion rta = new RtaTransaccion();
                rta.error = "SI";
                rta.errorDetail = ex.Message;
                return rta;
            }
            
        }
        public RtaTransaccion SavePromedioCompetencia(ConsolidadoCompetenciaDto dtoConsolidado)
        {
            try
            {
                RtaTransaccion rta = new RtaTransaccion();
                Evaluacion_Competencia_Consolidado consolidado = new Evaluacion_Competencia_Consolidado();
                var evaluaciones = _context.Evaluacion_Competencia
                    .Where(c => c.codigo_inscripcion.Equals(dtoConsolidado.codigo_inscripcion));
                if (evaluaciones.Count() == 0)
                {
                    rta.error = "SI";
                    rta.errorDetail = "NO Existe evaluaciones realizadas!";
                    return rta;
                }

                var existeConsolidado = _context.Evaluacion_Competencia_Consolidado
                   .Where(c => c.codigo_inscripcion.Equals(dtoConsolidado.codigo_inscripcion)).FirstOrDefault();
                
                if(existeConsolidado != null)
                {
                    existeConsolidado.total_ponderado = (decimal?)dtoConsolidado.total_ponderado;
                    existeConsolidado.admitido = dtoConsolidado.elegible;
                }
                else
                {
                    consolidado.codigo_inscripcion = dtoConsolidado.codigo_inscripcion;
                    consolidado.total_ponderado = (decimal?)dtoConsolidado.total_ponderado;
                    consolidado.admitido = dtoConsolidado.elegible;
                    consolidado.codigo_perfil = dtoConsolidado.codigoPerfil;
                    _context.Evaluacion_Competencia_Consolidado.Add(consolidado);
                }                
                
                _context.SaveChanges();

                rta.error = "NO";
                rta.mensaje = "Consolidado guardado con exito!";
                return rta;
            }
            catch (Exception ex)
            {
                RtaTransaccion rta = new RtaTransaccion();
                rta.error = "SI";
                rta.errorDetail = ex.Message;
                return rta;
            }

        }

        public List<EvaluacionDto> GetEvalCompentenciasInscripcion(string codigoInscripcion)
        {
            List<EvaluacionDto> consolidadoDto = new List<EvaluacionDto>();
            List<Evaluacion_Competencia> evaluaciones = _context.Evaluacion_Competencia
                .Where(e => e.codigo_inscripcion.Equals(codigoInscripcion)).ToList();
            int numEvaluaciones = evaluaciones.Count;


            foreach (var evaluacion in evaluaciones)
            {
                consolidadoDto.Add(new EvaluacionDto()
                {
                    cabeceraEvaluacion = new EvaluacionCompetencia()
                    {
                        codigoInscripicion = evaluacion.codigo_inscripcion,
                        identificacionEvaluador = evaluacion.identificacion_evaluador,
                        nombreEvaluador = evaluacion.nombre_evaluador,
                        totalEvaluacion = (int)evaluacion.total,
                        observacion = evaluacion.observacion
                    }
                });
            }
           
            return consolidadoDto;
        }

        public List<ConsolidadoCompetenciaDto> GetCompentenciasConsolidado(
            List<string> perfiles,
            int codigoConvocatoria)
        {
            List<ConsolidadoCompetenciaDto> consolidadoDto = new List<ConsolidadoCompetenciaDto>();
            List<Evaluacion_Competencia_Consolidado> consolidados =
                (from consolidated in _context.Evaluacion_Competencia_Consolidado
                 join registration in _context.Inscripcion_Convocatorias
                     on consolidated.codigo_inscripcion equals registration.codigo
                 where perfiles.Contains(consolidated.codigo_perfil)
                     && registration.codigo_convocatoria == codigoConvocatoria
                 select consolidated)
                .ToList();


            foreach (var competencia in consolidados)
            {
                consolidadoDto.Add(new ConsolidadoCompetenciaDto()
                {
                    codigoPerfil = competencia.codigo_perfil,
                    codigo_inscripcion= competencia.codigo_inscripcion,
                    total_ponderado = (double?)competencia.total_ponderado,
                    elegible = competencia.admitido
                });
            }
            return consolidadoDto;
        }
    }
}
