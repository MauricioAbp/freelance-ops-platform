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
export interface TasaConversion { anio: number; mes: number; enviadas: number; aceptadas: number; tasaPct: number }

// Mismos valores que los CHECK de la base de datos
export const ORIGENES = ['REFERIDO', 'FLYER', 'REDES', 'PORTAFOLIO', 'OTRO'] as const;
export const ESTADOS_COTIZACION = ['BORRADOR', 'ENVIADA', 'ACEPTADA', 'RECHAZADA', 'VENCIDA'] as const;
export const ESTADOS_PROYECTO = ['ESPERANDO_CONTENIDO', 'EN_DESARROLLO', 'EN_REVISION', 'ENTREGADO', 'CANCELADO'] as const;
// El endpoint PATCH /estado no permite ENTREGADO: para eso existe /entregar
export const ESTADOS_PROYECTO_CAMBIABLES = ['ESPERANDO_CONTENIDO', 'EN_DESARROLLO', 'EN_REVISION', 'CANCELADO'] as const;
export const METODOS_PAGO = ['YAPE', 'PLIN', 'TRANSFERENCIA', 'EFECTIVO', 'OTRO'] as const;
export const CONCEPTOS_PAGO = ['ADELANTO', 'PARCIAL', 'FINAL'] as const;
export const TIPOS_VENCIMIENTO = ['DOMINIO', 'HOSTING', 'OTRO'] as const;
export const MESES = ['Ene', 'Feb', 'Mar', 'Abr', 'May', 'Jun', 'Jul', 'Ago', 'Sep', 'Oct', 'Nov', 'Dic'];
