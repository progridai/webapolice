import { z } from 'zod';
import type { CalculoModuloDados } from '../api/calculoModulo.api';

const decimal = (inteiros: number, casas: number) =>
  z
    .string()
    .transform((v) => v.trim().replace(',', '.'))
    .refine(
      (v) =>
        v === '' ||
        new RegExp(`^\\d{1,${inteiros}}(?:\\.\\d{1,${casas}})?$`).test(v),
      `Informe um valor positivo com até ${casas} casas decimais, sem separador de milhar.`,
    )
    .transform((v) => (v === '' ? null : v));
const idade = z
  .string()
  .regex(/^\d{1,3}$/, 'Informe uma idade inteira entre 0 e 120.')
  .transform(Number)
  .pipe(z.number().int().min(0).max(120));
const taxa = decimal(10, 8)
  .refine((v) => v !== null, 'Informe a taxa por mil.')
  .transform((v) => v ?? '');
export const calculoModuloSchema = z
  .object({
    revisao: z.number().int().nonnegative(),
    tipoTaxa: z.enum(['GLOBAL', 'COBERTURA'], {
      error: 'Selecione o tipo de taxa.',
    }),
    coberturas: z
      .array(
        z.object({
          vinculoPublicId: z.string().min(1),
          basica: z.boolean(),
          tipoCapital: z.enum(['BASICA', 'PERCENTUAL', 'FIXO'], {
            error: 'Selecione a forma de capital de cada Cobertura.',
          }),
          capitalMinimo: decimal(16, 2),
          capitalMaximo: decimal(16, 2),
          passoCapital: decimal(16, 2),
          percentualBasica: decimal(5, 4),
          capitalFixo: decimal(16, 2),
          sorteiosMes: z
            .string()
            .refine(
              (v) => v === '' || /^\d{1,10}$/.test(v),
              'Informe a quantidade de sorteios.',
            )
            .transform((v) => (v === '' ? null : Number(v)))
            .pipe(z.number().int().min(1).max(2147483647).nullable()),
          capitais: z
            .array(
              z.object({
                valor: decimal(16, 2)
                  .refine((v) => v !== null, 'Informe a opção de capital.')
                  .transform((v) => v ?? ''),
              }),
            )
            .max(1000),
          faixas: z
            .array(
              z.object({ idadeDe: idade, idadeAte: idade, taxaPorMil: taxa }),
            )
            .max(121),
        }),
      )
      .min(1)
      .max(200),
  })
  .refine(
    (v) => v.coberturas.filter((c) => c.basica).length === 1,
    'Escolha exatamente uma Cobertura básica para o Módulo.',
  );

export type CalculoModuloFormulario = z.input<typeof calculoModuloSchema>;

export function formularioCalculo(
  dados: CalculoModuloDados,
): CalculoModuloFormulario {
  return {
    revisao: dados.revisao,
    tipoTaxa:
      dados.tipoTaxa === 'GLOBAL' || dados.tipoTaxa === 'COBERTURA'
        ? dados.tipoTaxa
        : 'GLOBAL',
    coberturas: dados.coberturas.map((c) => ({
      ...c,
      tipoCapital: c.basica
        ? 'BASICA'
        : c.tipoCapital === 'FIXO'
          ? 'FIXO'
          : 'PERCENTUAL',
      capitalMinimo: c.capitalMinimo ?? '',
      capitalMaximo: c.capitalMaximo ?? '',
      passoCapital: c.passoCapital ?? '',
      percentualBasica: c.percentualBasica ?? '',
      capitalFixo: c.capitalFixo ?? '',
      sorteiosMes: c.sorteiosMes == null ? '' : String(c.sorteiosMes),
      faixas: c.faixas.map((f) => ({
        ...f,
        idadeDe: String(f.idadeDe),
        idadeAte: String(f.idadeAte),
      })),
    })),
  };
}
