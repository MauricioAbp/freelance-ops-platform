// Reflejan los DTOs de la API (ClienteDto y ClienteGuardarDto)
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

// Mismos valores que el CHECK CK_Cliente_Origen de la base de datos
export const ORIGENES = ['REFERIDO', 'FLYER', 'REDES', 'PORTAFOLIO', 'OTRO'] as const;
