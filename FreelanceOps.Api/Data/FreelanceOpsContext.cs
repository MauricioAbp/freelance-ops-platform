using System;
using System.Collections.Generic;
using FreelanceOps.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FreelanceOps.Api.Data;

public partial class FreelanceOpsContext : DbContext
{
    public FreelanceOpsContext(DbContextOptions<FreelanceOpsContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Actividad> Actividades { get; set; }

    public virtual DbSet<Cliente> Clientes { get; set; }

    public virtual DbSet<Cotizacion> Cotizacions { get; set; }

    public virtual DbSet<CotizacionDetalle> CotizacionDetalles { get; set; }

    public virtual DbSet<Mantenimiento> Mantenimientos { get; set; }

    public virtual DbSet<Pago> Pagos { get; set; }

    public virtual DbSet<Proyecto> Proyectos { get; set; }

    public virtual DbSet<Servicio> Servicios { get; set; }

    public virtual DbSet<Vencimiento> Vencimientos { get; set; }

    public virtual DbSet<Usuario> Usuarios { get; set; }

    public virtual DbSet<VwCotizacionesResuman> VwCotizacionesResumen { get; set; }

    public virtual DbSet<VwIngresosPorMe> VwIngresosPorMes { get; set; }

    public virtual DbSet<VwSaldosPendiente> VwSaldosPendientes { get; set; }

    public virtual DbSet<VwTasaConversion> VwTasaConversions { get; set; }

    public virtual DbSet<VwVentasPorServicio> VwVentasPorServicios { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Cliente__3214EC074875F6B4");

            // EF necesita saber que hay un trigger: sin esto SaveChanges falla en SQL Server
            entity.ToTable("Cliente", t => t.HasTrigger("trg_Cliente_Etapa"));

            entity.Property(e => e.Activo).HasDefaultValue(true);
            entity.Property(e => e.Email)
                .HasMaxLength(120)
                .IsUnicode(false);
            entity.Property(e => e.Empresa).HasMaxLength(150);
            entity.Property(e => e.FechaRegistro).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Nombre).HasMaxLength(120);
            entity.Property(e => e.Notas).HasMaxLength(500);
            entity.Property(e => e.Origen)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.Rubro).HasMaxLength(80);
            // Token de concurrencia: evita pisar una conversión hecha mientras se editaba
            entity.Property(e => e.Etapa)
                .HasMaxLength(12)
                .IsUnicode(false)
                .HasDefaultValue("CLIENTE")
                .IsConcurrencyToken();
            entity.Property(e => e.PresupuestoEstimado).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.MotivoDescarte).HasMaxLength(300);
            entity.HasOne<Servicio>().WithMany().HasForeignKey(e => e.ServicioInteresId);
            entity.Property(e => e.Telefono)
                .HasMaxLength(15)
                .IsUnicode(false);
        });

        modelBuilder.Entity<Cotizacion>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Cotizaci__3214EC07B17E891A");

            entity.ToTable("Cotizacion");

            entity.HasIndex(e => e.ClienteId, "IX_Cotizacion_Cliente");

            entity.HasIndex(e => new { e.Estado, e.FechaValidez }, "IX_Cotizacion_Estado");

            entity.Property(e => e.Codigo)
                .HasMaxLength(9)
                .IsUnicode(false)
                .HasComputedColumnSql("('COT-'+right('00000'+CONVERT([varchar](10),[Id]),(5)))", true);
            entity.Property(e => e.Descuento).HasColumnType("decimal(10, 2)");
            // Token de concurrencia: si la cotización cambia de estado mientras se edita, no se guarda
            entity.Property(e => e.Estado)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("BORRADOR")
                .IsConcurrencyToken();
            entity.Property(e => e.Fecha).HasDefaultValueSql("(CONVERT([date],getdate()))");
            entity.Property(e => e.FechaValidez).HasDefaultValueSql("(dateadd(day,(15),CONVERT([date],getdate())))");
            entity.Property(e => e.MotivoRechazo)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.NotaRespuesta).HasMaxLength(300);
            entity.Property(e => e.Observaciones).HasMaxLength(1000);

            entity.HasOne(d => d.Cliente).WithMany(p => p.Cotizacions)
                .HasForeignKey(d => d.ClienteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Cotizacio__Clien__4222D4EF");
        });

        modelBuilder.Entity<CotizacionDetalle>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Cotizaci__3214EC073D90EBBB");

            entity.ToTable("CotizacionDetalle");

            entity.HasIndex(e => e.CotizacionId, "IX_Detalle_Cotizacion");

            entity.Property(e => e.Cantidad).HasDefaultValue(1);
            entity.Property(e => e.Descripcion).HasMaxLength(300);
            entity.Property(e => e.PrecioUnitario).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.Subtotal)
                .HasComputedColumnSql("([Cantidad]*[PrecioUnitario])", true)
                .HasColumnType("decimal(21, 2)");

            entity.HasOne(d => d.Cotizacion).WithMany(p => p.CotizacionDetalles)
                .HasForeignKey(d => d.CotizacionId)
                .HasConstraintName("FK__Cotizacio__Cotiz__4AB81AF0");

            entity.HasOne(d => d.Servicio).WithMany(p => p.CotizacionDetalles)
                .HasForeignKey(d => d.ServicioId)
                .HasConstraintName("FK__Cotizacio__Servi__4BAC3F29");
        });

        modelBuilder.Entity<Mantenimiento>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Mantenim__3214EC0757E7A202");

            entity.ToTable("Mantenimiento");

            entity.HasIndex(e => e.ProyectoId, "UQ__Mantenim__CF241D6444B1EFA8").IsUnique();

            entity.Property(e => e.Activo).HasDefaultValue(true);
            entity.Property(e => e.CuotaMensual).HasColumnType("decimal(10, 2)");

            entity.HasOne(d => d.Proyecto).WithOne(p => p.Mantenimiento)
                .HasForeignKey<Mantenimiento>(d => d.ProyectoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Mantenimi__Proye__619B8048");
        });

        modelBuilder.Entity<Pago>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Pago__3214EC0772B1A362");

            entity.ToTable("Pago");

            entity.HasIndex(e => e.Fecha, "IX_Pago_Fecha");

            entity.HasIndex(e => e.ProyectoId, "IX_Pago_Proyecto");

            entity.Property(e => e.Concepto)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.Fecha).HasDefaultValueSql("(CONVERT([date],getdate()))");
            entity.Property(e => e.Metodo)
                .HasMaxLength(15)
                .IsUnicode(false);
            entity.Property(e => e.Monto).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.Nota).HasMaxLength(300);
            entity.Property(e => e.MotivoAnulacion).HasMaxLength(300);

            entity.HasOne(d => d.Proyecto).WithMany(p => p.Pagos)
                .HasForeignKey(d => d.ProyectoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Pago__ProyectoId__59FA5E80");
        });

        modelBuilder.Entity<Proyecto>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Proyecto__3214EC07745EC197");

            entity.ToTable("Proyecto");

            entity.HasIndex(e => e.ClienteId, "IX_Proyecto_Cliente");

            entity.HasIndex(e => e.CotizacionId, "UQ__Proyecto__30443A78256D07D4").IsUnique();

            entity.Property(e => e.Estado)
                .HasMaxLength(25)
                .IsUnicode(false)
                .HasDefaultValue("ESPERANDO_CONTENIDO");
            entity.Property(e => e.FechaInicio).HasDefaultValueSql("(CONVERT([date],getdate()))");
            entity.Property(e => e.MontoTotal).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.Nombre).HasMaxLength(150);
            entity.Property(e => e.Notas).HasMaxLength(1000);
            entity.Property(e => e.UrlProduccion)
                .HasMaxLength(250)
                .IsUnicode(false);

            entity.HasOne(d => d.Cliente).WithMany(p => p.Proyectos)
                .HasForeignKey(d => d.ClienteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Proyecto__Client__534D60F1");

            entity.HasOne(d => d.Cotizacion).WithOne(p => p.Proyecto)
                .HasForeignKey<Proyecto>(d => d.CotizacionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Proyecto__Cotiza__52593CB8");
        });

        modelBuilder.Entity<Servicio>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Servicio__3214EC07366D2E1E");

            entity.ToTable("Servicio");

            entity.HasIndex(e => e.Nombre, "UQ__Servicio__75E3EFCFC9155306").IsUnique();

            entity.Property(e => e.Activo).HasDefaultValue(true);
            entity.Property(e => e.Descripcion).HasMaxLength(300);
            entity.Property(e => e.Nombre).HasMaxLength(100);
            entity.Property(e => e.PrecioBase).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.Tipo)
                .HasMaxLength(10)
                .IsUnicode(false);
        });

        modelBuilder.Entity<Vencimiento>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Vencimie__3214EC079B1BD534");

            entity.ToTable("Vencimiento");

            entity.HasIndex(e => new { e.Renovado, e.FechaVencimiento }, "IX_Vencimiento_Fecha");

            entity.Property(e => e.Descripcion).HasMaxLength(200);
            entity.Property(e => e.Monto).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.PagaCliente).HasDefaultValue(true);
            entity.Property(e => e.Tipo)
                .HasMaxLength(10)
                .IsUnicode(false);

            entity.HasOne(d => d.Proyecto).WithMany(p => p.Vencimientos)
                .HasForeignKey(d => d.ProyectoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Vencimien__Proye__6754599E");
        });

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("Usuario");
            entity.HasIndex(e => e.NombreUsuario, "UQ_Usuario_Nombre").IsUnique();
            entity.Property(e => e.NombreUsuario).HasMaxLength(50);
            entity.Property(e => e.PasswordHash).HasMaxLength(200).IsUnicode(false);
            entity.Property(e => e.FechaCreacion).HasDefaultValueSql("(sysdatetime())");
        });

        modelBuilder.Entity<Actividad>(entity =>
        {
            entity.ToTable("Actividad");

            entity.HasIndex(e => new { e.ClienteId, e.Fecha }, "IX_Actividad_Cliente");

            entity.HasIndex(e => new { e.Completada, e.ProximaAccionFecha }, "IX_Actividad_Seguimiento");

            entity.Property(e => e.Nota).HasMaxLength(500);
            entity.Property(e => e.ProximaAccion).HasMaxLength(200);
            entity.Property(e => e.Tipo)
                .HasMaxLength(10)
                .IsUnicode(false);

            // Sin propiedades de navegación: solo se declara la relación con la llave foránea
            entity.HasOne<Cliente>().WithMany().HasForeignKey(e => e.ClienteId);
            entity.HasOne<Cotizacion>().WithMany().HasForeignKey(e => e.CotizacionId);
        });

        modelBuilder.Entity<VwCotizacionesResuman>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_CotizacionesResumen");

            entity.Property(e => e.Cliente).HasMaxLength(120);
            entity.Property(e => e.Codigo)
                .HasMaxLength(9)
                .IsUnicode(false);
            entity.Property(e => e.Descuento).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.Empresa).HasMaxLength(150);
            entity.Property(e => e.Estado)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.MotivoRechazo)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.Subtotal).HasColumnType("decimal(38, 2)");
            entity.Property(e => e.Total).HasColumnType("decimal(38, 2)");
        });

        modelBuilder.Entity<VwIngresosPorMe>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_IngresosPorMes");

            entity.Property(e => e.Total).HasColumnType("decimal(38, 2)");
        });

        modelBuilder.Entity<VwSaldosPendiente>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_SaldosPendientes");

            entity.Property(e => e.Cliente).HasMaxLength(120);
            entity.Property(e => e.Estado)
                .HasMaxLength(25)
                .IsUnicode(false);
            entity.Property(e => e.LinkWhatsApp)
                .HasMaxLength(31)
                .IsUnicode(false);
            entity.Property(e => e.MontoTotal).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.Pagado).HasColumnType("decimal(38, 2)");
            entity.Property(e => e.Proyecto).HasMaxLength(150);
            entity.Property(e => e.Saldo).HasColumnType("decimal(38, 2)");
            entity.Property(e => e.Telefono)
                .HasMaxLength(15)
                .IsUnicode(false);
        });

        modelBuilder.Entity<VwTasaConversion>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_TasaConversion");

            entity.Property(e => e.TasaPct).HasColumnType("decimal(5, 2)");
        });

        modelBuilder.Entity<VwVentasPorServicio>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_VentasPorServicio");

            entity.Property(e => e.MontoVendido).HasColumnType("decimal(38, 2)");
            entity.Property(e => e.Servicio).HasMaxLength(100);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
