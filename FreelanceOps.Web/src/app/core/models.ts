// Reflejan los DTOs de la API. Las fechas llegan como texto ISO ("2027-01-15" o "2027-01-15T00:00:00").

export interface Cliente {
  id: number;
  nombre: string;
  empresa: string | null;
  telefono: string | null;
  email: string | null;
  rubro: string | null;
  origen: string | null;
  notas: string | null;
}
export type ClienteGuardar = Omit<Cliente, 'id'>;

export interface Servicio {
  id: number;
  nombre: string;
  descripcion: string | null;
  tipo: string;
  precioBase: number;
}

export interface CotizacionResumen {
  id: number;
  codigo: string;
  cliente: string;
  empresa: string | null;
  fecha: string;
  fechaValidez: string;
  estado: string;
  subtotal: number;
  descuento: number;
  total: number;
  fechaEnvio: string | null;
  fechaRespuesta: string | null;
  motivoRechazo: string | null;
}
export interface CotizacionItemCrear {
  servicioId: number | null;
  descripcion: string | null;
  cantidad: number;
  precioUnitario: number | null;
}
export interface CotizacionCrear {
  clienteId: number;
  descuento: number;
  observaciones: string | null;
  items: CotizacionItemCrear[];
}
export interface AceptarCotizacion {
  nombreProyecto: string;
  fechaEntregaEstimada: string | null;
}
export interface EnviarCotizacion {
  fechaValidez: string | null;
  // 1 a 60: programa un recordatorio de seguimiento; null = sin recordatorio
  seguimientoDias?: number | null;
}
export interface EnviarCotizacionResultado {
  fechaEnvio: string;
  fechaValidez: string;
}
export interface RechazarCotizacion {
  motivo: string;
  nota: string | null;
}

export interface ProyectoResumen {
  id: number;
  nombre: string;
  cliente: string;
  estado: string;
  montoTotal: number;
  pagado: number;
  saldo: number;
  fechaInicio: string;
  fechaEntregaEstimada: string | null;
  fechaEntrega: string | null;
  urlProduccion: string | null;
}
export interface SaldoPendiente {
  proyectoId: number;
  proyecto: string;
  cliente: string;
  telefono: string | null;
  linkWhatsApp: string | null;
  estado: string;
  montoTotal: number;
  pagado: number;
  saldo: number;
}
export interface Pago {
  id: number;
  fecha: string;
  monto: number;
  metodo: string;
  concepto: string;
  nota: string | null;
}
export interface RegistrarPago {
  monto: number;
  metodo: string;
  concepto: string;
  fecha: string | null;
  nota: string | null;
}
export interface PagoResultado {
  pagoId: number;
  montoTotal: number;
  pagado: number;
  saldo: number;
}
export interface EntregarProyecto {
  urlProduccion: string | null;
  fechaEntrega: string | null;
  mesesGratis: number;
  cuotaMensual: number | null;
}

export interface VencimientoProximo {
  tipo: string;
  cliente: string;
  telefono: string | null;
  proyecto: string;
  descripcion: string;
  fecha: string;
  diasRestantes: number;
  monto: number | null;
}
export interface Vencimiento {
  id: number;
  proyectoId: number;
  tipo: string;
  descripcion: string;
  fechaVencimiento: string;
  monto: number | null;
  pagaCliente: boolean;
  renovado: boolean;
}
export interface CrearVencimiento {
  proyectoId: number;
  tipo: string;
  descripcion: string;
  fechaVencimiento: string;
  monto: number | null;
  pagaCliente: boolean;
}
export type ActualizarVencimiento = Omit<Vencimiento, 'id' | 'proyectoId'>;

export interface IngresoMensual { anio: number; mes: number; cantidadPagos: number; total: number }
export interface VentaPorServicio { servicio: string; vecesVendido: number; montoVendido: number }
export interface TasaConversion {
  anio: number;
  mes: number;
  enviadas: number;
  aceptadas: number;
  rechazadas: number;
  vencidas: number;
  abiertas: number;
  tasaPct: number | null; // null mientras no haya cotizaciones resueltas
}

// Mismos valores que los CHECK de la base de datos
export const ORIGENES = ['REFERIDO', 'FLYER', 'REDES', 'PORTAFOLIO', 'OTRO'] as const;
export const ESTADOS_COTIZACION = ['BORRADOR', 'ENVIADA', 'ACEPTADA', 'RECHAZADA', 'VENCIDA'] as const;
// Mismos valores que CK_Cotizacion_Motivo
export const MOTIVOS_RECHAZO = [
  { valor: 'PRECIO', etiqueta: 'Precio' },
  { valor: 'COMPETENCIA', etiqueta: 'Eligió a otro proveedor' },
  { valor: 'SIN_PRESUPUESTO', etiqueta: 'Sin presupuesto por ahora' },
  { valor: 'SIN_RESPUESTA', etiqueta: 'Dejó de responder' },
  { valor: 'OTRO', etiqueta: 'Otro' },
] as const;
export const ESTADOS_PROYECTO = ['ESPERANDO_CONTENIDO', 'EN_DESARROLLO', 'EN_REVISION', 'ENTREGADO', 'CANCELADO'] as const;
// El endpoint PATCH /estado no permite ENTREGADO: para eso existe /entregar
export const ESTADOS_PROYECTO_CAMBIABLES = ['ESPERANDO_CONTENIDO', 'EN_DESARROLLO', 'EN_REVISION', 'CANCELADO'] as const;
export const METODOS_PAGO = ['YAPE', 'PLIN', 'TRANSFERENCIA', 'EFECTIVO', 'OTRO'] as const;
export const CONCEPTOS_PAGO = ['ADELANTO', 'PARCIAL', 'FINAL'] as const;
export const TIPOS_VENCIMIENTO = ['DOMINIO', 'HOSTING', 'OTRO'] as const;
export const MESES = ['Ene', 'Feb', 'Mar', 'Abr', 'May', 'Jun', 'Jul', 'Ago', 'Sep', 'Oct', 'Nov', 'Dic'];

// ---------- Actividades, seguimientos e historial del cliente ----------
export const TIPOS_ACTIVIDAD = ['LLAMADA', 'WHATSAPP', 'CORREO', 'REUNION', 'NOTA'] as const;

export interface Actividad {
  id: number;
  clienteId: number;
  cotizacionId: number | null;
  tipo: string;
  fecha: string;
  nota: string;
  proximaAccionFecha: string | null;
  proximaAccion: string | null;
  completada: boolean;
}
export interface ActividadCrear {
  clienteId: number;
  cotizacionId: number | null;
  tipo: string;
  nota: string;
  fecha: string | null;
  proximaAccionFecha: string | null;
  proximaAccion: string | null;
}
// diasRestantes: 0 = hoy, negativo = atrasado
export interface SeguimientoPendiente {
  id: number;
  clienteId: number;
  cliente: string;
  empresa: string | null;
  telefono: string | null;
  linkWhatsApp: string | null;
  cotizacionId: number | null;
  cotizacionCodigo: string | null;
  tipo: string;
  nota: string;
  proximaAccion: string;
  proximaAccionFecha: string;
  diasRestantes: number;
}
export interface HistorialItem {
  fecha: string;
  categoria: string; // ACTIVIDAD | COTIZACION | PROYECTO | PAGO
  evento: string;
  titulo: string;
  detalle: string | null;
  monto: number | null;
  referenciaId: number;
}
