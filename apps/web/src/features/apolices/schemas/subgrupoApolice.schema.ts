import { z } from 'zod';

export const subgrupoApoliceSchema = z.object({
  codigo: z
    .string()
    .min(1, 'O Código do Subgrupo é obrigatório.')
    .max(30, 'O código não pode exceder 30 dígitos.')
    .regex(/^[0-9]+$/, 'O código deve conter apenas números.'),
  nome: z
    .string()
    .trim()
    .min(1, 'O nome do Subgrupo é obrigatório.')
    .max(200, 'O nome não pode exceder 200 caracteres.'),
  convenioCobrancaPublicId: z
    .union([z.uuid(), z.literal('')])
    .nullable()
    .optional(),
  observacao: z.string().trim().nullable().optional(),
});

export type SubgrupoApoliceFormValues = z.infer<typeof subgrupoApoliceSchema>;
