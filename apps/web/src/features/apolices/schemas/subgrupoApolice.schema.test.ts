import { describe, expect, it } from 'vitest';
import { subgrupoApoliceSchema } from './subgrupoApolice.schema';

describe('Código do Subgrupo', () => {
  it.each(['', '-1', '1.5', '1e3', 'abc', '１２', ' 1', '1'.repeat(31)])(
    'recusa código inválido %s',
    (codigo) => {
      expect(
        subgrupoApoliceSchema.safeParse({ nome: 'Matriz', codigo }).success,
      ).toBe(false);
    },
  );

  it.each(['0', '001', '123', '9'.repeat(30)])(
    'aceita dígitos %s',
    (codigo) => {
      expect(
        subgrupoApoliceSchema.safeParse({ nome: 'Matriz', codigo }).success,
      ).toBe(true);
    },
  );
});
