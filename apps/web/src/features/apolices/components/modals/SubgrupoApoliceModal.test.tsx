import { beforeEach, describe, expect, it, vi } from 'vitest';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { SubgrupoApoliceModal } from './SubgrupoApoliceModal';
import {
  criarApoliceSubgrupo,
  alterarApoliceSubgrupo,
} from '../../api/apolices.api';
import { catalogosApi } from '../../../cadastros-seguro/api/catalogos.api';
import type { ApoliceSubgrupoResult } from '../../types/apolice.types';

vi.mock('../../api/apolices.api');
vi.mock('../../../cadastros-seguro/api/catalogos.api', () => ({
  catalogosApi: { conveniosSubgrupo: vi.fn() },
}));

const convenioId = '81d1b3d1-eba7-4705-a662-03bfce8b1b08';
function abrir(subgrupoEdicao?: ApoliceSubgrupoResult) {
  render(
    <SubgrupoApoliceModal
      aberto
      apolicePublicId="apolice"
      onClose={vi.fn()}
      onSucesso={vi.fn()}
      subgrupoEdicao={subgrupoEdicao}
    />,
  );
}
async function salvar(codigo = '123') {
  await waitFor(() =>
    expect((screen.getByText('Salvar') as HTMLButtonElement).disabled).toBe(
      false,
    ),
  );
  fireEvent.change(screen.getByLabelText('Código do Subgrupo'), {
    target: { value: codigo },
  });
  fireEvent.click(screen.getByText('Salvar'));
}

describe('Convênio do Subgrupo', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(catalogosApi.conveniosSubgrupo).mockResolvedValue([]);
    vi.mocked(criarApoliceSubgrupo).mockResolvedValue({
      subgrupoPublicId: 'novo',
    });
    vi.mocked(alterarApoliceSubgrupo).mockResolvedValue(undefined);
  });

  it('exige código ao editar um registro legado', async () => {
    abrir({ subgrupoPublicId: 'subgrupo', nome: 'Matriz', ativo: true });
    await salvar('');
    expect(alterarApoliceSubgrupo).not.toHaveBeenCalled();
    expect(
      screen.getByRole<HTMLInputElement>('textbox', {
        name: 'Código do Subgrupo',
      }).required,
    ).toBe(true);
  });

  it('remove caracteres não numéricos e envia o código na edição', async () => {
    abrir({
      subgrupoPublicId: 'subgrupo',
      nome: 'Matriz',
      ativo: true,
      codigo: '7',
    });
    expect(
      screen.getByRole<HTMLInputElement>('textbox', {
        name: 'Código do Subgrupo',
      }).value,
    ).toBe('7');
    await salvar('ab12-3x');
    await waitFor(() =>
      expect(alterarApoliceSubgrupo).toHaveBeenCalledWith(
        'apolice',
        'subgrupo',
        expect.objectContaining({ codigo: '123' }),
      ),
    );
    expect(
      screen.getByRole<HTMLInputElement>('textbox', {
        name: 'Código do Subgrupo',
      }).value,
    ).toBe('123');
  });

  it('mostra a recusa de código duplicado e mantém o formulário aberto', async () => {
    vi.mocked(alterarApoliceSubgrupo).mockRejectedValueOnce(
      new Error('Já existe um Subgrupo com este código nesta Apólice.'),
    );
    abrir({
      subgrupoPublicId: 'subgrupo',
      nome: 'Matriz',
      ativo: true,
      codigo: '7',
    });
    await salvar();
    expect(
      await screen.findByText(
        'Já existe um Subgrupo com este código nesta Apólice.',
      ),
    ).toBeTruthy();
    expect(
      screen.getByRole<HTMLInputElement>('textbox', {
        name: 'Código do Subgrupo',
      }).value,
    ).toBe('123');
  });

  it('exige escolher um Convênio para novo Subgrupo', async () => {
    abrir();
    fireEvent.change(screen.getByLabelText('Nome'), {
      target: { value: 'Matriz' },
    });
    await salvar();
    await screen.findByText('Selecione um Convênio de Cobrança.');
    expect(criarApoliceSubgrupo).not.toHaveBeenCalled();
  });

  it('permite editar Subgrupo legado ainda sem Convênio', async () => {
    abrir({ subgrupoPublicId: 'subgrupo', nome: 'Anterior', ativo: true });
    await salvar();
    await waitFor(() =>
      expect(alterarApoliceSubgrupo).toHaveBeenCalledWith(
        'apolice',
        'subgrupo',
        expect.objectContaining({ convenioCobrancaPublicId: null }),
      ),
    );
  });

  it('mantém o Convênio inativo já vinculado na edição', async () => {
    abrir({
      subgrupoPublicId: 'subgrupo',
      nome: 'Anterior',
      ativo: true,
      convenioCobrancaPublicId: convenioId,
      convenioCobrancaNome: 'Convênio anterior',
      convenioCobrancaAtivo: false,
    });
    expect(screen.getByText('Convênio anterior (inativo)')).toBeTruthy();
    await salvar();
    await waitFor(() =>
      expect(alterarApoliceSubgrupo).toHaveBeenCalledWith(
        'apolice',
        'subgrupo',
        expect.objectContaining({ convenioCobrancaPublicId: convenioId }),
      ),
    );
  });
});
