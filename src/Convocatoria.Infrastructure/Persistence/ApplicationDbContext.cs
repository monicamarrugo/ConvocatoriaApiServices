using ConvocatoriaApiServices.Models;
using ConvocatoriaServices.Models;
using Microsoft.EntityFrameworkCore;
using Convocatoria.Domain.Entities;

namespace ConvocatoriaServices.Context.Application;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Participante> Participantes => Set<Participante>();
    public DbSet<global::ConvocatoriaServices.Models.Convocatoria> Convocatorias => Set<global::ConvocatoriaServices.Models.Convocatoria>();
    public DbSet<Documento> Documentos => Set<Documento>();
    public DbSet<Inscripcion_Convocatoria> Inscripcion_Convocatorias => Set<Inscripcion_Convocatoria>();
    public DbSet<Perfil> Perfiles => Set<Perfil>();
    public DbSet<Tipo_Documento> Tipo_Documentos => Set<Tipo_Documento>();
    public DbSet<Tipo_Identificacion> Tipo_Identificaciones => Set<Tipo_Identificacion>();
    public DbSet<Comision_Convocatoria> Comision_Convocatorias => Set<Comision_Convocatoria>();
    public DbSet<Tipo_DocumentoMinimo> Tipo_DocumentoMinimo => Set<Tipo_DocumentoMinimo>();
    public DbSet<FacultadPerfil> FacultadPerfil => Set<FacultadPerfil>();
    public DbSet<Inscripcion_DocumentoMinimo> Inscripcion_DocumentoMinimo => Set<Inscripcion_DocumentoMinimo>();
    public DbSet<CompentenciasAcademicas> CompentenciasAcademicas => Set<CompentenciasAcademicas>();
    public DbSet<Evaluacion_Competencia> Evaluacion_Competencia => Set<Evaluacion_Competencia>();
    public DbSet<Detalle_Evaluacion> Detalle_Evaluacion => Set<Detalle_Evaluacion>();
    public DbSet<Evaluacion_Competencia_Consolidado> Evaluacion_Competencia_Consolidado => Set<Evaluacion_Competencia_Consolidado>();
    public DbSet<RubricaCompetenciaAcademica> RubricasCompetenciaAcademica => Set<RubricaCompetenciaAcademica>();
    public DbSet<RubricaCompetenciaAcademicaItem> RubricasCompetenciaAcademicaItems => Set<RubricaCompetenciaAcademicaItem>();
    public DbSet<EvaluacionCompetenciaActa> EvaluacionesCompetenciaActa => Set<EvaluacionCompetenciaActa>();
    public DbSet<SubTipo_Documento> SubtipoDocumento => Set<SubTipo_Documento>();
    public DbSet<CorreoReintentoManual> CorreosReintentoManual => Set<CorreoReintentoManual>();
    public DbSet<CorreoEnvio> CorreosEnvio => Set<CorreoEnvio>();
    public DbSet<TipoEtapa> TiposEtapa => Set<TipoEtapa>();
    public DbSet<ConvocatoriaEtapa> ConvocatoriasEtapa => Set<ConvocatoriaEtapa>();
    public DbSet<ResultadoEtapa> ResultadosEtapa => Set<ResultadoEtapa>();
    public DbSet<ResultadoEtapaActa> ResultadosEtapaActa => Set<ResultadoEtapaActa>();
    public DbSet<DocumentoPublicacionEtapa> DocumentosPublicacionEtapa => Set<DocumentoPublicacionEtapa>();
    public DbSet<Reclamacion> Reclamaciones => Set<Reclamacion>();
    public DbSet<RespuestaReclamacion> RespuestasReclamacion => Set<RespuestaReclamacion>();
    public DbSet<AutorizacionRectificacionResultado> AutorizacionesRectificacionResultado => Set<AutorizacionRectificacionResultado>();
    public DbSet<RectificacionResultadoEtapa> RectificacionesResultadoEtapa => Set<RectificacionResultadoEtapa>();
    public DbSet<ActaConsolidadaEtapa> ActasConsolidadasEtapa => Set<ActaConsolidadaEtapa>();
    public DbSet<ActaConsolidadaEtapaDetalle> ActasConsolidadasEtapaDetalle => Set<ActaConsolidadaEtapaDetalle>();
    public DbSet<AuditoriaPublicacionEtapa> AuditoriasPublicacionEtapa => Set<AuditoriaPublicacionEtapa>();
    public DbSet<RubricaHojaVida> RubricasHojaVida => Set<RubricaHojaVida>();
    public DbSet<RubricaHojaVidaAspecto> RubricasHojaVidaAspectos => Set<RubricaHojaVidaAspecto>();
    public DbSet<RubricaHojaVidaCategoria> RubricasHojaVidaCategorias => Set<RubricaHojaVidaCategoria>();
    public DbSet<RubricaHojaVidaCriterio> RubricasHojaVidaCriterios => Set<RubricaHojaVidaCriterio>();
    public DbSet<RubricaHojaVidaCriterioCampo> RubricasHojaVidaCriterioCampos => Set<RubricaHojaVidaCriterioCampo>();
    public DbSet<RubricaHojaVidaCriterioCampoOpcion> RubricasHojaVidaCriterioCampoOpciones => Set<RubricaHojaVidaCriterioCampoOpcion>();
    public DbSet<EvaluacionHojaVida> EvaluacionesHojaVida => Set<EvaluacionHojaVida>();
    public DbSet<EvaluacionHojaVidaDetalle> EvaluacionesHojaVidaDetalles => Set<EvaluacionHojaVidaDetalle>();
    public DbSet<EvaluacionHojaVidaDetalleCampo> EvaluacionesHojaVidaDetalleCampos => Set<EvaluacionHojaVidaDetalleCampo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<InformePsicologico>(entity =>
        {
            entity.ToTable("informe_psicologico");
            entity.HasKey(item => item.CodigoInscripcion);
            entity.Property(item => item.CodigoInscripcion).HasColumnName("codigo_inscripcion").HasMaxLength(100);
            entity.Property(item => item.NombreOriginal).HasColumnName("nombre_original").HasMaxLength(255);
            entity.Property(item => item.RutaRelativa).HasColumnName("ruta_relativa").HasMaxLength(1000);
            entity.Property(item => item.Tamano).HasColumnName("tamano");
            entity.Property(item => item.HashSha256).HasColumnName("hash_sha256").HasMaxLength(64);
            entity.Property(item => item.UsuarioCargaId).HasColumnName("usuario_carga_id");
            entity.Property(item => item.FechaCarga).HasColumnName("fecha_carga");
        });
        modelBuilder.Entity<Aviso>(entity =>
        {
            entity.ToTable("aviso");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.Titulo).HasColumnName("titulo").HasMaxLength(200).IsRequired();
            entity.Property(item => item.NombreArchivo).HasColumnName("nombre_archivo").HasMaxLength(255);
            entity.Property(item => item.ContenidoArchivo).HasColumnName("contenido_archivo");
            entity.Property(item => item.Descripcion).HasColumnName("descripcion").IsRequired();
            entity.Property(item => item.Activo).HasColumnName("activo");
            entity.Property(item => item.FechaCreacion).HasColumnName("fecha_creacion");
            entity.Property(item => item.FechaActualizacion).HasColumnName("fecha_actualizacion");
            entity.Property(item => item.UsuarioCreacionId).HasColumnName("usuario_creacion_id");
            entity.Property(item => item.UsuarioActualizacionId).HasColumnName("usuario_actualizacion_id");
        });

        modelBuilder.Entity<CorreoEnvio>(entity =>
        {
            entity.ToTable("correo_envio");
            entity.HasKey(item => item.Id).HasName("pk_correo_envio");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.CodigoInscripcion).HasColumnName("codigo_inscripcion").HasMaxLength(50).IsRequired();
            entity.Property(item => item.TipoCorreo).HasColumnName("tipo_correo").HasMaxLength(50).IsRequired();
            entity.Property(item => item.Destinatario).HasColumnName("destinatario").HasMaxLength(254).IsRequired();
            entity.Property(item => item.Asunto).HasColumnName("asunto").HasMaxLength(300).IsRequired();
            entity.Property(item => item.FechaIntento).HasColumnName("fecha_intento").IsRequired();
            entity.Property(item => item.FechaEnvio).HasColumnName("fecha_envio");
            entity.Property(item => item.Estado).HasColumnName("estado").HasMaxLength(20).IsRequired();
            entity.Property(item => item.DetalleError).HasColumnName("detalle_error").HasMaxLength(2000);
            entity.HasIndex(item => item.CodigoInscripcion).HasDatabaseName("ix_correo_envio_codigo_inscripcion");
            entity.HasIndex(item => item.FechaIntento).HasDatabaseName("ix_correo_envio_fecha_intento");
        });

        modelBuilder.Entity<Tipo_Identificacion>()
            .HasOne(tipo => tipo.Participante)
            .WithOne(participante => participante.TipoIdentificacion)
            .HasForeignKey<Participante>(participante => participante.tipo_identificacion);

        modelBuilder.Entity<Tipo_DocumentoMinimo>()
            .HasMany(tipo => tipo.Inscripciones_DocumentoMinimo)
            .WithOne(documento => documento.Tipo_DocumentoMinimo)
            .HasForeignKey(documento => documento.codigo_documento);

        modelBuilder.Entity<Inscripcion_Convocatoria>()
            .HasMany(inscripcion => inscripcion.Inscripciones_DocumentoMinimo)
            .WithOne(documento => documento.Inscripcion_Convocatoria)
            .HasForeignKey(documento => documento.codigo_inscripcion);

        modelBuilder.Entity<SubTipo_Documento>()
            .HasOne(subtipo => subtipo.TipoDocumento)
            .WithMany(tipo => tipo.Subtipos)
            .HasForeignKey(subtipo => subtipo.codigo_tipo_documento);

        modelBuilder.Entity<Documento>()
            .HasOne(documento => documento.TipoDocumento)
            .WithMany(tipo => tipo.Documentos)
            .HasForeignKey(documento => documento.tipo_documento);

        modelBuilder.Entity<Detalle_Evaluacion>()
            .HasOne(detalle => detalle.Evaluacion_Competencia)
            .WithMany(evaluacion => evaluacion.Detalle_Evaluacion)
            .HasForeignKey(detalle => detalle.id_evaluacionCompetencia);

        modelBuilder.Entity<Detalle_Evaluacion>()
            .HasOne(detalle => detalle.CompentenciasAcademicas)
            .WithMany(competencia => competencia.Detalle_Evaluacion)
            .HasForeignKey(detalle => detalle.id_competencia);

        modelBuilder.Entity<Evaluacion_Competencia>(entity =>
        {
            entity.Property(item => item.total).HasPrecision(8, 4);
            entity.HasOne(item => item.Rubrica)
                .WithMany()
                .HasForeignKey(item => item.rubrica_id)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.codigo_inscripcion, item.identificacion_evaluador })
                .IsUnique();
        });

        modelBuilder.Entity<Detalle_Evaluacion>(entity =>
        {
            entity.Property(item => item.calificacionPonderada).HasPrecision(8, 4);
            entity.HasOne(item => item.RubricaItem)
                .WithMany()
                .HasForeignKey(item => item.rubrica_item_id)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.id_evaluacionCompetencia, item.rubrica_item_id })
                .IsUnique();
        });

        modelBuilder.Entity<Evaluacion_Competencia_Consolidado>(entity =>
        {
            entity.Property(item => item.total_ponderado).HasPrecision(8, 4);
            entity.HasIndex(item => item.codigo_inscripcion).IsUnique();
        });

        modelBuilder.Entity<RubricaCompetenciaAcademica>(entity =>
        {
            entity.ToTable("rubrica_competencia_academica");
            entity.HasKey(item => item.Id).HasName("pk_rubrica_competencia_academica");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.Codigo).HasColumnName("codigo").HasMaxLength(50);
            entity.Property(item => item.Nombre).HasColumnName("nombre").HasMaxLength(200);
            entity.Property(item => item.Version).HasColumnName("version");
            entity.Property(item => item.PuntajeMinimo).HasColumnName("puntaje_minimo").HasPrecision(8, 4);
            entity.Property(item => item.Activa).HasColumnName("activa");
            entity.HasIndex(item => new { item.Codigo, item.Version }).IsUnique();
        });

        modelBuilder.Entity<RubricaCompetenciaAcademicaItem>(entity =>
        {
            entity.ToTable("rubrica_competencia_academica_item");
            entity.HasKey(item => item.Id).HasName("pk_rubrica_competencia_academica_item");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.RubricaId).HasColumnName("rubrica_id");
            entity.Property(item => item.Codigo).HasColumnName("codigo").HasMaxLength(50);
            entity.Property(item => item.Nombre).HasColumnName("nombre").HasMaxLength(200);
            entity.Property(item => item.Descripcion).HasColumnName("descripcion");
            entity.Property(item => item.Tipo).HasColumnName("tipo").HasMaxLength(30);
            entity.Property(item => item.Orden).HasColumnName("orden");
            entity.Property(item => item.Peso).HasColumnName("peso").HasPrecision(8, 4);
            entity.Property(item => item.ValorInferior).HasColumnName("valor_inferior");
            entity.Property(item => item.DescripcionInferior).HasColumnName("descripcion_inferior");
            entity.Property(item => item.ValorMedio).HasColumnName("valor_medio");
            entity.Property(item => item.DescripcionMedio).HasColumnName("descripcion_medio");
            entity.Property(item => item.ValorSuperior).HasColumnName("valor_superior");
            entity.Property(item => item.DescripcionSuperior).HasColumnName("descripcion_superior");
            entity.HasOne(item => item.Rubrica)
                .WithMany(item => item.Items)
                .HasForeignKey(item => item.RubricaId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.RubricaId, item.Codigo }).IsUnique();
            entity.HasIndex(item => new { item.RubricaId, item.Orden }).IsUnique();
        });

        modelBuilder.Entity<EvaluacionCompetenciaActa>(entity =>
        {
            entity.ToTable("evaluacion_competencia_acta");
            entity.HasKey(item => item.Id).HasName("pk_evaluacion_competencia_acta");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.EvaluacionId).HasColumnName("evaluacion_id");
            entity.Property(item => item.NombreOriginal).HasColumnName("nombre_original").HasMaxLength(255);
            entity.Property(item => item.NombreAlmacenado).HasColumnName("nombre_almacenado").HasMaxLength(255);
            entity.Property(item => item.RutaRelativa).HasColumnName("ruta_relativa").HasMaxLength(1000);
            entity.Property(item => item.TipoContenido).HasColumnName("tipo_contenido").HasMaxLength(100);
            entity.Property(item => item.Tamano).HasColumnName("tamano");
            entity.Property(item => item.HashSha256).HasColumnName("hash_sha256");
            entity.Property(item => item.UsuarioCargaId).HasColumnName("usuario_carga_id");
            entity.Property(item => item.FechaCarga).HasColumnName("fecha_carga");
            entity.HasOne(item => item.Evaluacion)
                .WithOne(item => item.Acta)
                .HasForeignKey<EvaluacionCompetenciaActa>(item => item.EvaluacionId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(item => item.EvaluacionId).IsUnique();
        });

        modelBuilder.Entity<Inscripcion_Convocatoria>()
            .HasMany(inscripcion => inscripcion.Documentos)
            .WithOne(documento => documento.Inscripcion_Convocatoria)
            .HasForeignKey(documento => documento.codigo_inscripcion)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<global::ConvocatoriaServices.Models.Convocatoria>()
            .HasOne(convocatoria => convocatoria.Inscripcion_Convocatoria)
            .WithOne(inscripcion => inscripcion.Convocatoria)
            .HasForeignKey<Inscripcion_Convocatoria>(inscripcion => inscripcion.codigo_convocatoria);

        modelBuilder.Entity<Participante>()
            .HasOne(participante => participante.Inscripcion_Convocatoria)
            .WithOne(inscripcion => inscripcion.Participante)
            .HasForeignKey<Inscripcion_Convocatoria>(inscripcion => inscripcion.identificacion_participante);

        modelBuilder.Entity<Perfil>()
            .HasOne(perfil => perfil.Inscripcion_Convocatoria)
            .WithOne(inscripcion => inscripcion.Perfil)
            .HasForeignKey<Inscripcion_Convocatoria>(inscripcion => inscripcion.codigo_perfil);

        modelBuilder.Entity<TipoEtapa>(entity =>
        {
            entity.ToTable("tipo_etapa");
            entity.HasKey(item => item.Codigo).HasName("pk_tipo_etapa");
            entity.Property(item => item.Codigo).HasColumnName("codigo").HasMaxLength(50);
            entity.Property(item => item.Nombre).HasColumnName("nombre").HasMaxLength(150).IsRequired();
            entity.Property(item => item.Descripcion).HasColumnName("descripcion");
            entity.Property(item => item.RequiereDecision).HasColumnName("requiere_decision");
            entity.Property(item => item.RequierePuntaje).HasColumnName("requiere_puntaje");
            entity.Property(item => item.RequiereActa).HasColumnName("requiere_acta");
            entity.Property(item => item.PermiteReclamacion).HasColumnName("permite_reclamacion");
        });

        modelBuilder.Entity<ConvocatoriaEtapa>(entity =>
        {
            entity.ToTable("convocatoria_etapa");
            entity.HasKey(item => item.Id).HasName("pk_convocatoria_etapa");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.CodigoConvocatoria).HasColumnName("codigo_convocatoria");
            entity.Property(item => item.CodigoTipoEtapa).HasColumnName("codigo_tipo_etapa").HasMaxLength(50);
            entity.Property(item => item.Orden).HasColumnName("orden");
            entity.Property(item => item.FechaInicio).HasColumnName("fecha_inicio");
            entity.Property(item => item.FechaFin).HasColumnName("fecha_fin");
            entity.Property(item => item.Activa).HasColumnName("activa");
            entity.Property(item => item.ResultadosPublicados).HasColumnName("resultados_publicados");
            entity.Property(item => item.ResultadosPosterioresPublicados).HasColumnName("resultados_posteriores_publicados");
            entity.Property(item => item.FechaPublicacionPosteriores).HasColumnName("fecha_publicacion_posteriores");
            entity.Property(item => item.FechaPublicacion).HasColumnName("fecha_publicacion");
            entity.Property(item => item.UsuarioPublicacionId).HasColumnName("usuario_publicacion_id");
            entity.Property(item => item.ReclamacionesHabilitadas).HasColumnName("reclamaciones_habilitadas");
            entity.Property(item => item.FechaInicioReclamaciones).HasColumnName("fecha_inicio_reclamaciones");
            entity.Property(item => item.FechaFinReclamaciones).HasColumnName("fecha_fin_reclamaciones");
            entity.Property(item => item.UsuarioConfiguracionReclamacionId).HasColumnName("usuario_configuracion_reclamacion_id");
            entity.Property(item => item.RubricaHojaVidaId).HasColumnName("rubrica_hoja_vida_id");
            entity.Property(item => item.RubricaCompetenciaId).HasColumnName("rubrica_competencia_id");
            entity.HasOne(item => item.TipoEtapa)
                .WithMany()
                .HasForeignKey(item => item.CodigoTipoEtapa)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(item => item.RubricaHojaVida)
                .WithMany()
                .HasForeignKey(item => item.RubricaHojaVidaId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(item => item.RubricaCompetencia)
                .WithMany()
                .HasForeignKey(item => item.RubricaCompetenciaId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.CodigoConvocatoria, item.CodigoTipoEtapa }).IsUnique();
            entity.HasIndex(item => new { item.CodigoConvocatoria, item.Orden }).IsUnique();
        });

        modelBuilder.Entity<ResultadoEtapa>(entity =>
        {
            entity.ToTable("resultado_etapa");
            entity.HasKey(item => item.Id).HasName("pk_resultado_etapa");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.ConvocatoriaEtapaId).HasColumnName("convocatoria_etapa_id");
            entity.Property(item => item.CodigoInscripcion).HasColumnName("codigo_inscripcion").HasMaxLength(100);
            entity.Property(item => item.Decision).HasColumnName("decision").HasMaxLength(20);
            entity.Property(item => item.Puntaje).HasColumnName("puntaje").HasPrecision(12, 4);
            entity.Property(item => item.Justificacion).HasColumnName("justificacion");
            entity.Property(item => item.UsuarioEvaluadorId).HasColumnName("usuario_evaluador_id");
            entity.Property(item => item.FechaResultado).HasColumnName("fecha_resultado");
            entity.Property(item => item.FechaActualizacion).HasColumnName("fecha_actualizacion");
            entity.HasOne(item => item.ConvocatoriaEtapa)
                .WithMany()
                .HasForeignKey(item => item.ConvocatoriaEtapaId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.ConvocatoriaEtapaId, item.CodigoInscripcion }).IsUnique();
        });

        modelBuilder.Entity<ResultadoEtapaActa>(entity =>
        {
            entity.ToTable("resultado_etapa_acta");
            entity.HasKey(item => item.Id).HasName("pk_resultado_etapa_acta");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.ResultadoEtapaId).HasColumnName("resultado_etapa_id");
            entity.Property(item => item.NombreOriginal).HasColumnName("nombre_original").HasMaxLength(255);
            entity.Property(item => item.NombreAlmacenado).HasColumnName("nombre_almacenado").HasMaxLength(255);
            entity.Property(item => item.RutaRelativa).HasColumnName("ruta_relativa").HasMaxLength(1000);
            entity.Property(item => item.TipoContenido).HasColumnName("tipo_contenido").HasMaxLength(100);
            entity.Property(item => item.Tamano).HasColumnName("tamano");
            entity.Property(item => item.HashSha256).HasColumnName("hash_sha256").HasMaxLength(64);
            entity.Property(item => item.UsuarioCargaId).HasColumnName("usuario_carga_id");
            entity.Property(item => item.FechaCarga).HasColumnName("fecha_carga");
            entity.HasOne(item => item.ResultadoEtapa)
                .WithOne(item => item.Acta)
                .HasForeignKey<ResultadoEtapaActa>(item => item.ResultadoEtapaId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(item => item.ResultadoEtapaId).IsUnique();
        });

        modelBuilder.Entity<DocumentoPublicacionEtapa>(entity =>
        {
            entity.Property(item => item.ResultadosFinalesJson).HasColumnName("resultados_finales_json").HasColumnType("jsonb");
            entity.ToTable("documento_publicacion_etapa");
            entity.Property(item => item.EsPosteriorReclamaciones).HasColumnName("es_posterior_reclamaciones");
            entity.HasKey(item => item.Id).HasName("pk_documento_publicacion_etapa");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.ConvocatoriaEtapaId).HasColumnName("convocatoria_etapa_id");
            entity.Property(item => item.NombreOriginal).HasColumnName("nombre_original").HasMaxLength(255);
            entity.Property(item => item.NombreAlmacenado).HasColumnName("nombre_almacenado").HasMaxLength(255);
            entity.Property(item => item.RutaRelativa).HasColumnName("ruta_relativa").HasMaxLength(1000);
            entity.Property(item => item.TipoContenido).HasColumnName("tipo_contenido").HasMaxLength(100);
            entity.Property(item => item.Tamano).HasColumnName("tamano");
            entity.Property(item => item.HashSha256).HasColumnName("hash_sha256").HasMaxLength(64);
            entity.Property(item => item.Version).HasColumnName("version");
            entity.Property(item => item.Activo).HasColumnName("activo");
            entity.Property(item => item.UsuarioCargaId).HasColumnName("usuario_carga_id");
            entity.Property(item => item.FechaCarga).HasColumnName("fecha_carga");
            entity.HasOne(item => item.ConvocatoriaEtapa)
                .WithMany()
                .HasForeignKey(item => item.ConvocatoriaEtapaId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.ConvocatoriaEtapaId, item.Version }).IsUnique();
            entity.HasIndex(item => new { item.ConvocatoriaEtapaId, item.EsPosteriorReclamaciones })
                .HasDatabaseName("ux_documento_publicacion_etapa_activo_tipo")
                .HasFilter("activo = true")
                .IsUnique();
        });

        modelBuilder.Entity<Reclamacion>(entity =>
        {
            entity.ToTable("reclamacion");
            entity.HasKey(item => item.Id).HasName("pk_reclamacion");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.Radicado).HasColumnName("radicado").HasMaxLength(40);
            entity.Property(item => item.ConvocatoriaEtapaId).HasColumnName("convocatoria_etapa_id");
            entity.Property(item => item.CodigoInscripcion).HasColumnName("codigo_inscripcion").HasMaxLength(100);
            entity.Property(item => item.Argumentacion).HasColumnName("argumentacion").HasMaxLength(5000);
            entity.Property(item => item.AdjuntoNombreOriginal).HasColumnName("adjunto_nombre_original").HasMaxLength(255);
            entity.Property(item => item.AdjuntoNombreAlmacenado).HasColumnName("adjunto_nombre_almacenado").HasMaxLength(255);
            entity.Property(item => item.AdjuntoRutaRelativa).HasColumnName("adjunto_ruta_relativa").HasMaxLength(1000);
            entity.Property(item => item.AdjuntoTipoContenido).HasColumnName("adjunto_tipo_contenido").HasMaxLength(100);
            entity.Property(item => item.AdjuntoTamano).HasColumnName("adjunto_tamano");
            entity.Property(item => item.AdjuntoHashSha256).HasColumnName("adjunto_hash_sha256").HasMaxLength(64);
            entity.Property(item => item.Estado).HasColumnName("estado").HasMaxLength(20);
            entity.Property(item => item.SentidoRespuesta).HasColumnName("sentido_respuesta").HasMaxLength(30);
            entity.Property(item => item.ObservacionRespuesta).HasColumnName("observacion_respuesta").HasMaxLength(2000);
            entity.Property(item => item.UsuarioDecisionRespuestaId).HasColumnName("usuario_decision_respuesta_id");
            entity.Property(item => item.FechaDecisionRespuesta).HasColumnName("fecha_decision_respuesta");
            entity.Property(item => item.FechaRadicacion).HasColumnName("fecha_radicacion");
            entity.Property(item => item.FechaActualizacion).HasColumnName("fecha_actualizacion");
            entity.HasOne(item => item.ConvocatoriaEtapa)
                .WithMany()
                .HasForeignKey(item => item.ConvocatoriaEtapaId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => item.Radicado).IsUnique();
            entity.HasIndex(item => new { item.ConvocatoriaEtapaId, item.CodigoInscripcion }).IsUnique();
        });

        modelBuilder.Entity<RespuestaReclamacion>(entity =>
        {
            entity.ToTable("respuesta_reclamacion");
            entity.HasKey(item => item.Id).HasName("pk_respuesta_reclamacion");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.ReclamacionId).HasColumnName("reclamacion_id");
            entity.Property(item => item.NombreOriginal).HasColumnName("nombre_original").HasMaxLength(255);
            entity.Property(item => item.NombreAlmacenado).HasColumnName("nombre_almacenado").HasMaxLength(255);
            entity.Property(item => item.RutaRelativa).HasColumnName("ruta_relativa").HasMaxLength(1000);
            entity.Property(item => item.TipoContenido).HasColumnName("tipo_contenido").HasMaxLength(100);
            entity.Property(item => item.Tamano).HasColumnName("tamano");
            entity.Property(item => item.HashSha256).HasColumnName("hash_sha256").HasMaxLength(64);
            entity.Property(item => item.UsuarioRespuestaId).HasColumnName("usuario_respuesta_id");
            entity.Property(item => item.FechaRespuesta).HasColumnName("fecha_respuesta");
            entity.Property(item => item.Publicada).HasColumnName("publicada");
            entity.Property(item => item.FechaPublicacion).HasColumnName("fecha_publicacion");
            entity.HasOne(item => item.Reclamacion)
                .WithOne(item => item.Respuesta)
                .HasForeignKey<RespuestaReclamacion>(item => item.ReclamacionId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(item => item.ReclamacionId).IsUnique();
        });

        modelBuilder.Entity<AutorizacionRectificacionResultado>(entity =>
        {
            entity.ToTable("autorizacion_rectificacion_resultado");
            entity.HasKey(item => item.Id).HasName("pk_autorizacion_rectificacion_resultado");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.ReclamacionId).HasColumnName("reclamacion_id");
            entity.Property(item => item.Estado).HasColumnName("estado").HasMaxLength(20);
            entity.Property(item => item.UsuarioAutorizacionId).HasColumnName("usuario_autorizacion_id");
            entity.Property(item => item.FechaAutorizacion).HasColumnName("fecha_autorizacion");
            entity.Property(item => item.UsuarioUsoId).HasColumnName("usuario_uso_id");
            entity.Property(item => item.FechaUso).HasColumnName("fecha_uso");
            entity.HasOne(item => item.Reclamacion)
                .WithOne(item => item.AutorizacionRectificacion)
                .HasForeignKey<AutorizacionRectificacionResultado>(item => item.ReclamacionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => item.ReclamacionId).IsUnique();
        });

        modelBuilder.Entity<RectificacionResultadoEtapa>(entity =>
        {
            entity.ToTable("rectificacion_resultado_etapa");
            entity.Property(item => item.EvaluacionOriginalJson).HasColumnName("evaluacion_original_json");
            entity.Property(item => item.EvaluacionCorregidaJson).HasColumnName("evaluacion_corregida_json");
            entity.HasKey(item => item.Id).HasName("pk_rectificacion_resultado_etapa");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.ResultadoEtapaId).HasColumnName("resultado_etapa_id");
            entity.Property(item => item.ReclamacionId).HasColumnName("reclamacion_id");
            entity.Property(item => item.DecisionOriginal).HasColumnName("decision_original").HasMaxLength(20);
            entity.Property(item => item.PuntajeOriginal).HasColumnName("puntaje_original").HasPrecision(12, 4);
            entity.Property(item => item.JustificacionOriginal).HasColumnName("justificacion_original");
            entity.Property(item => item.DecisionNueva).HasColumnName("decision_nueva").HasMaxLength(20);
            entity.Property(item => item.PuntajeNuevo).HasColumnName("puntaje_nuevo").HasPrecision(12, 4);
            entity.Property(item => item.ObservacionRectificacion).HasColumnName("observacion_rectificacion").HasMaxLength(2000);
            entity.Property(item => item.UsuarioRectificacionId).HasColumnName("usuario_rectificacion_id");
            entity.Property(item => item.FechaRectificacion).HasColumnName("fecha_rectificacion");
            entity.HasOne(item => item.ResultadoEtapa)
                .WithOne(item => item.Rectificacion)
                .HasForeignKey<RectificacionResultadoEtapa>(item => item.ResultadoEtapaId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(item => item.Reclamacion)
                .WithOne(item => item.Rectificacion)
                .HasForeignKey<RectificacionResultadoEtapa>(item => item.ReclamacionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => item.ResultadoEtapaId).IsUnique();
            entity.HasIndex(item => item.ReclamacionId).IsUnique();
        });

        modelBuilder.Entity<ActaConsolidadaEtapa>(entity =>
        {
            entity.ToTable("acta_consolidada_etapa");
            entity.Property(item => item.EsDefinitiva).HasColumnName("es_definitiva");
            entity.HasKey(item => item.Id).HasName("pk_acta_consolidada_etapa");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.ConvocatoriaEtapaId).HasColumnName("convocatoria_etapa_id");
            entity.Property(item => item.Version).HasColumnName("version");
            entity.Property(item => item.NombreGenerado).HasColumnName("nombre_generado").HasMaxLength(255);
            entity.Property(item => item.RutaGenerada).HasColumnName("ruta_generada").HasMaxLength(1000);
            entity.Property(item => item.TamanoGenerado).HasColumnName("tamano_generado");
            entity.Property(item => item.HashGenerado).HasColumnName("hash_generado").HasMaxLength(64);
            entity.Property(item => item.HashFuente).HasColumnName("hash_fuente").HasMaxLength(64);
            entity.Property(item => item.CantidadResultados).HasColumnName("cantidad_resultados");
            entity.Property(item => item.CantidadPendientes).HasColumnName("cantidad_pendientes");
            entity.Property(item => item.UsuarioGeneracionId).HasColumnName("usuario_generacion_id");
            entity.Property(item => item.FechaGeneracion).HasColumnName("fecha_generacion");
            entity.Property(item => item.NombreFirmado).HasColumnName("nombre_firmado").HasMaxLength(255);
            entity.Property(item => item.RutaFirmada).HasColumnName("ruta_firmada").HasMaxLength(1000);
            entity.Property(item => item.TamanoFirmado).HasColumnName("tamano_firmado");
            entity.Property(item => item.HashFirmado).HasColumnName("hash_firmado").HasMaxLength(64);
            entity.Property(item => item.UsuarioCargaFirmadoId).HasColumnName("usuario_carga_firmado_id");
            entity.Property(item => item.FechaCargaFirmado).HasColumnName("fecha_carga_firmado");
            entity.HasOne(item => item.ConvocatoriaEtapa)
                .WithMany()
                .HasForeignKey(item => item.ConvocatoriaEtapaId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.ConvocatoriaEtapaId, item.Version }).IsUnique();
        });

        modelBuilder.Entity<ActaConsolidadaEtapaDetalle>(entity =>
        {
            entity.ToTable("acta_consolidada_etapa_detalle");
            entity.HasKey(item => item.Id).HasName("pk_acta_consolidada_etapa_detalle");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.ActaConsolidadaEtapaId).HasColumnName("acta_consolidada_etapa_id");
            entity.Property(item => item.ResultadoEtapaId).HasColumnName("resultado_etapa_id");
            entity.Property(item => item.Orden).HasColumnName("orden");
            entity.Property(item => item.CodigoPerfil).HasColumnName("codigo_perfil").HasMaxLength(100);
            entity.Property(item => item.CodigoInscripcion).HasColumnName("codigo_inscripcion").HasMaxLength(100);
            entity.Property(item => item.Identificacion).HasColumnName("identificacion").HasMaxLength(100);
            entity.Property(item => item.Facultad).HasColumnName("facultad").HasMaxLength(300);
            entity.Property(item => item.Programa).HasColumnName("programa").HasMaxLength(300);
            entity.Property(item => item.Resultado).HasColumnName("resultado").HasMaxLength(30);
            entity.Property(item => item.Puntaje).HasColumnName("puntaje").HasPrecision(12, 4);
            entity.HasOne(item => item.ActaConsolidadaEtapa)
                .WithMany(item => item.Detalles)
                .HasForeignKey(item => item.ActaConsolidadaEtapaId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.ResultadoEtapa)
                .WithMany()
                .HasForeignKey(item => item.ResultadoEtapaId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.ActaConsolidadaEtapaId, item.Orden }).IsUnique();
        });

        modelBuilder.Entity<AuditoriaPublicacionEtapa>(entity =>
        {
            entity.ToTable("auditoria_publicacion_etapa");
            entity.HasKey(item => item.Id).HasName("pk_auditoria_publicacion_etapa");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.ConvocatoriaEtapaId).HasColumnName("convocatoria_etapa_id");
            entity.Property(item => item.Accion).HasColumnName("accion").HasMaxLength(50);
            entity.Property(item => item.Detalle).HasColumnName("detalle").HasMaxLength(2000);
            entity.Property(item => item.UsuarioId).HasColumnName("usuario_id");
            entity.Property(item => item.Fecha).HasColumnName("fecha");
            entity.HasIndex(item => new { item.ConvocatoriaEtapaId, item.Fecha });
        });

        modelBuilder.Entity<RubricaHojaVida>(entity =>
        {
            entity.ToTable("rubrica_hoja_vida");
            entity.HasKey(item => item.Id).HasName("pk_rubrica_hoja_vida");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.Codigo).HasColumnName("codigo").HasMaxLength(50).IsRequired();
            entity.Property(item => item.Nombre).HasColumnName("nombre").HasMaxLength(200).IsRequired();
            entity.Property(item => item.Version).HasColumnName("version");
            entity.Property(item => item.PuntajeMinimo).HasColumnName("puntaje_minimo").HasPrecision(8, 2);
            entity.Property(item => item.Activa).HasColumnName("activa");
            entity.HasIndex(item => item.Codigo).IsUnique();
        });

        modelBuilder.Entity<RubricaHojaVidaAspecto>(entity =>
        {
            entity.ToTable("rubrica_hoja_vida_aspecto");
            entity.HasKey(item => item.Id).HasName("pk_rubrica_hoja_vida_aspecto");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.RubricaId).HasColumnName("rubrica_id");
            entity.Property(item => item.Codigo).HasColumnName("codigo").HasMaxLength(50).IsRequired();
            entity.Property(item => item.Nombre).HasColumnName("nombre").HasMaxLength(300).IsRequired();
            entity.Property(item => item.Orden).HasColumnName("orden");
            entity.Property(item => item.PuntajeMaximo).HasColumnName("puntaje_maximo").HasPrecision(8, 2);
            entity.HasOne(item => item.Rubrica)
                .WithMany(item => item.Aspectos)
                .HasForeignKey(item => item.RubricaId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(item => new { item.RubricaId, item.Codigo }).IsUnique();
            entity.HasIndex(item => new { item.RubricaId, item.Orden }).IsUnique();
        });

        modelBuilder.Entity<RubricaHojaVidaCategoria>(entity =>
        {
            entity.ToTable("rubrica_hoja_vida_categoria");
            entity.HasKey(item => item.Id).HasName("pk_rubrica_hoja_vida_categoria");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.AspectoId).HasColumnName("aspecto_id");
            entity.Property(item => item.Codigo).HasColumnName("codigo").HasMaxLength(50).IsRequired();
            entity.Property(item => item.Nombre).HasColumnName("nombre").HasMaxLength(500).IsRequired();
            entity.Property(item => item.Orden).HasColumnName("orden");
            entity.Property(item => item.PuntajeMaximoCategoria).HasColumnName("puntaje_maximo_categoria").HasPrecision(8, 2);
            entity.Property(item => item.ModoSeleccion).HasColumnName("modo_seleccion").HasMaxLength(30).IsRequired();
            entity.Property(item => item.CantidadMaximaProductos).HasColumnName("cantidad_maxima_productos");
            entity.Property(item => item.RequiereNombreProducto).HasColumnName("requiere_nombre_producto");
            entity.HasOne(item => item.Aspecto)
                .WithMany(item => item.Categorias)
                .HasForeignKey(item => item.AspectoId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(item => new { item.AspectoId, item.Codigo }).IsUnique();
            entity.HasIndex(item => new { item.AspectoId, item.Orden }).IsUnique();
        });

        modelBuilder.Entity<RubricaHojaVidaCriterio>(entity =>
        {
            entity.ToTable("rubrica_hoja_vida_criterio");
            entity.HasKey(item => item.Id).HasName("pk_rubrica_hoja_vida_criterio");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.CategoriaId).HasColumnName("categoria_id");
            entity.Property(item => item.Codigo).HasColumnName("codigo").HasMaxLength(80).IsRequired();
            entity.Property(item => item.Nombre).HasColumnName("nombre").HasMaxLength(500).IsRequired();
            entity.Property(item => item.Orden).HasColumnName("orden");
            entity.Property(item => item.PuntajePorProducto).HasColumnName("puntaje_por_producto").HasPrecision(8, 2);
            entity.HasOne(item => item.Categoria)
                .WithMany(item => item.Criterios)
                .HasForeignKey(item => item.CategoriaId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(item => new { item.CategoriaId, item.Codigo }).IsUnique();
            entity.HasIndex(item => new { item.CategoriaId, item.Orden }).IsUnique();
        });

        modelBuilder.Entity<RubricaHojaVidaCriterioCampo>(entity =>
        {
            entity.ToTable("rubrica_hoja_vida_criterio_campo");
            entity.HasKey(item => item.Id).HasName("pk_rubrica_hv_criterio_campo");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.CriterioId).HasColumnName("criterio_id");
            entity.Property(item => item.Codigo).HasColumnName("codigo").HasMaxLength(80).IsRequired();
            entity.Property(item => item.Etiqueta).HasColumnName("etiqueta").HasMaxLength(200).IsRequired();
            entity.Property(item => item.Tipo).HasColumnName("tipo").HasMaxLength(20).IsRequired();
            entity.Property(item => item.Requerido).HasColumnName("requerido");
            entity.Property(item => item.Orden).HasColumnName("orden");
            entity.Property(item => item.TextoAyuda).HasColumnName("texto_ayuda").HasMaxLength(300);
            entity.Property(item => item.ReemplazaNombreProducto).HasColumnName("reemplaza_nombre_producto");
            entity.Property(item => item.Activo).HasColumnName("activo");
            entity.HasOne(item => item.Criterio)
                .WithMany(item => item.Campos)
                .HasForeignKey(item => item.CriterioId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(item => new { item.CriterioId, item.Codigo }).IsUnique();
            entity.HasIndex(item => new { item.CriterioId, item.Orden }).IsUnique();
        });

        modelBuilder.Entity<RubricaHojaVidaCriterioCampoOpcion>(entity =>
        {
            entity.ToTable("rubrica_hoja_vida_criterio_campo_opcion");
            entity.HasKey(item => item.Id).HasName("pk_rubrica_hv_campo_opcion");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.CampoId).HasColumnName("campo_id");
            entity.Property(item => item.Codigo).HasColumnName("codigo").HasMaxLength(100).IsRequired();
            entity.Property(item => item.Nombre).HasColumnName("nombre").HasMaxLength(300).IsRequired();
            entity.Property(item => item.Orden).HasColumnName("orden");
            entity.Property(item => item.Activa).HasColumnName("activa");
            entity.HasOne(item => item.Campo)
                .WithMany(item => item.Opciones)
                .HasForeignKey(item => item.CampoId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(item => new { item.CampoId, item.Codigo }).IsUnique();
            entity.HasIndex(item => new { item.CampoId, item.Orden }).IsUnique();
        });

        modelBuilder.Entity<EvaluacionHojaVida>(entity =>
        {
            entity.ToTable("evaluacion_hoja_vida");
            entity.HasKey(item => item.Id).HasName("pk_evaluacion_hoja_vida");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.CodigoInscripcion).HasColumnName("codigo_inscripcion").HasMaxLength(100).IsRequired();
            entity.Property(item => item.RubricaId).HasColumnName("rubrica_id");
            entity.Property(item => item.PuntajeTotal).HasColumnName("puntaje_total").HasPrecision(8, 2);
            entity.Property(item => item.Elegible).HasColumnName("elegible");
            entity.Property(item => item.ObservacionGeneral).HasColumnName("observacion_general");
            entity.Property(item => item.UsuarioEvaluadorId).HasColumnName("usuario_evaluador_id");
            entity.Property(item => item.FechaCreacion).HasColumnName("fecha_creacion");
            entity.Property(item => item.FechaActualizacion).HasColumnName("fecha_actualizacion");
            entity.HasOne(item => item.Rubrica)
                .WithMany()
                .HasForeignKey(item => item.RubricaId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => item.CodigoInscripcion).IsUnique();
        });

        modelBuilder.Entity<EvaluacionHojaVidaDetalle>(entity =>
        {
            entity.ToTable("evaluacion_hoja_vida_detalle");
            entity.HasKey(item => item.Id).HasName("pk_evaluacion_hoja_vida_detalle");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.EvaluacionId).HasColumnName("evaluacion_id");
            entity.Property(item => item.CategoriaId).HasColumnName("categoria_id");
            entity.Property(item => item.CriterioId).HasColumnName("criterio_id");
            entity.Property(item => item.NumeroProducto).HasColumnName("numero_producto");
            entity.Property(item => item.NombreProducto).HasColumnName("nombre_producto").HasMaxLength(500);
            entity.Property(item => item.PuntajeAsignado).HasColumnName("puntaje_asignado").HasPrecision(8, 2);
            entity.HasOne(item => item.Evaluacion)
                .WithMany(item => item.Detalles)
                .HasForeignKey(item => item.EvaluacionId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.Categoria)
                .WithMany()
                .HasForeignKey(item => item.CategoriaId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(item => item.Criterio)
                .WithMany()
                .HasForeignKey(item => item.CriterioId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.EvaluacionId, item.CategoriaId, item.NumeroProducto }).IsUnique();
        });

        modelBuilder.Entity<EvaluacionHojaVidaDetalleCampo>(entity =>
        {
            entity.ToTable("evaluacion_hoja_vida_detalle_campo");
            entity.HasKey(item => item.Id).HasName("pk_evaluacion_hv_detalle_campo");
            entity.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(item => item.DetalleId).HasColumnName("detalle_id");
            entity.Property(item => item.CampoId).HasColumnName("campo_id");
            entity.Property(item => item.Valor).HasColumnName("valor").HasMaxLength(500).IsRequired();
            entity.Property(item => item.TextoMostrado).HasColumnName("texto_mostrado").HasMaxLength(500).IsRequired();
            entity.HasOne(item => item.Detalle)
                .WithMany(item => item.Campos)
                .HasForeignKey(item => item.DetalleId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.Campo)
                .WithMany()
                .HasForeignKey(item => item.CampoId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.DetalleId, item.CampoId }).IsUnique();
        });
    }
}
