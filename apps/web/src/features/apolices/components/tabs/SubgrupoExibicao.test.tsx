import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  fireEvent,
  render,
  screen,
  waitFor,
  within,
} from '@testing-library/react';
import { SubgruposTab } from './SubgruposTab';
import { useApoliceSubgrupos } from '../../hooks/useApoliceSubgrupos';
import { useAuthorization } from '../../../../auth/AuthorizationProvider';
import { makeAuthorization } from '../../../../../tests/helpers/authorization';
import { ThemeProvider } from '../../../../shared/theme/ThemeContext';
import {
  alterarApoliceSubgrupo,
  criarApoliceSubgrupo,
  inativarApoliceSubgrupo,
} from '../../api/apolices.api';
import { excluirVinculoApolice } from '../../api/exclusaoVinculos.api';
import { catalogosApi } from '../../../cadastros-seguro/api/catalogos.api';

vi.mock('../../hooks/useApoliceSubgrupos');
vi.mock('../../../../auth/AuthorizationProvider');
vi.mock('../../api/apolices.api');
vi.mock('../../api/exclusaoVinculos.api', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../../api/exclusaoVinculos.api')>()),
  excluirVinculoApolice: vi.fn(),
}));
vi.mock('../../../cadastros-seguro/api/catalogos.api');

const subgrupo = {
  subgrupoPublicId: '81d1b3d1-eba7-4705-a662-03bfce8b1b08',
  nome: 'Matriz',
  codigo: '123456789012345678901234567890',
  nomeExibicao: 'Matriz (123456789012345678901234567890)',
  ativo: true,
};
const convenioPublicId = 'c1750f48-08b3-41bd-b653-774b62f24046';

beforeEach(() => {
  vi.clearAllMocks();
  vi.mocked(useAuthorization).mockReturnValue(
    makeAuthorization({
      permissoes: [
        'apolices.subgrupos.inserir',
        'apolices.subgrupos.alterar',
        'apolices.subgrupos.inativar',
        'apolices.subgrupos.excluir',
      ],
    }),
  );
  vi.mocked(useApoliceSubgrupos).mockReturnValue({
    data: [subgrupo],
    isLoading: false,
    error: null,
    refetch: vi.fn().mockResolvedValue(undefined),
  });
  vi.mocked(catalogosApi.conveniosSubgrupo).mockResolvedValue([
    { publicId: convenioPublicId, nome: 'Convênio A', ativo: true },
  ]);
  vi.mocked(alterarApoliceSubgrupo).mockResolvedValue(undefined);
  vi.mocked(criarApoliceSubgrupo).mockResolvedValue({
    subgrupoPublicId: 'novo',
  });
});
afterEach(() => {
  localStorage.removeItem('webapolice-tema');
  document.documentElement.removeAttribute('data-theme');
});

describe.each(['claro', 'escuro', 'sistema'])(
  'SubgrupoExibicao no tema %s',
  (tema) => {
    beforeEach(() => localStorage.setItem('webapolice-tema', tema));

    it('lista a identificação composta sem coluna de código separada', () => {
      render(
        <ThemeProvider>
          <SubgruposTab publicId="apolice" />
        </ThemeProvider>,
      );
      expect(
        screen.getByRole('cell', { name: subgrupo.nomeExibicao }),
      ).toBeTruthy();
      expect(
        screen.queryByRole('columnheader', { name: 'Código do Subgrupo' }),
      ).toBeNull();
      expect(document.documentElement.getAttribute('data-theme')).toBe(
        tema === 'escuro' ? 'dark' : 'light',
      );
    });

    it.each([null, '', '   '])(
      'mostra legado com código %j somente pelo nome',
      (codigo) => {
        const legado = { ...subgrupo, codigo, nomeExibicao: 'Matriz' };
        vi.mocked(useApoliceSubgrupos).mockReturnValue({
          data: [legado],
          isLoading: false,
          error: null,
          refetch: vi.fn().mockResolvedValue(undefined),
        });
        render(
          <ThemeProvider>
            <SubgruposTab publicId="apolice" />
          </ThemeProvider>,
        );
        expect(screen.getByRole('cell', { name: 'Matriz' })).toBeTruthy();
        expect(screen.queryByText(/Matriz\s*\(|null|undefined/)).toBeNull();
      },
    );

    it.each(['Inativar', 'Excluir'])(
      'identifica o Subgrupo ao confirmar %s sem mutação antecipada',
      (acao) => {
        render(
          <ThemeProvider>
            <SubgruposTab publicId="apolice" />
          </ThemeProvider>,
        );
        fireEvent.click(
          screen.getByRole('button', { name: new RegExp(`^${acao}`) }),
        );
        const dialogo = within(screen.getByRole('dialog'));
        expect(
          dialogo.getByText(subgrupo.nomeExibicao, { exact: false }),
        ).toBeTruthy();
        expect(inativarApoliceSubgrupo).not.toHaveBeenCalled();
        expect(excluirVinculoApolice).not.toHaveBeenCalled();
        fireEvent.click(dialogo.getByRole('button', { name: 'Cancelar' }));
        expect(screen.queryByRole('dialog')).toBeNull();
      },
    );

    it('edita a partir da lista formatada mantendo Nome e Código brutos no formulário e request', async () => {
      render(
        <ThemeProvider>
          <SubgruposTab publicId="apolice" />
        </ThemeProvider>,
      );
      fireEvent.click(screen.getByRole('button', { name: 'Editar' }));
      expect(screen.getByLabelText('Nome')).toHaveProperty(
        'value',
        subgrupo.nome,
      );
      expect(screen.getByLabelText('Código do Subgrupo')).toHaveProperty(
        'value',
        subgrupo.codigo,
      );
      await waitFor(() =>
        expect(screen.getByRole('button', { name: 'Salvar' })).toHaveProperty(
          'disabled',
          false,
        ),
      );
      fireEvent.click(screen.getByRole('button', { name: 'Salvar' }));
      await waitFor(() =>
        expect(alterarApoliceSubgrupo).toHaveBeenCalledWith(
          'apolice',
          subgrupo.subgrupoPublicId,
          {
            nome: 'Matriz',
            codigo: subgrupo.codigo,
            observacao: '',
            convenioCobrancaPublicId: null,
          },
        ),
      );
      expect(subgrupo.nome).toBe('Matriz');
      expect(subgrupo.nomeExibicao).toBe(
        'Matriz (123456789012345678901234567890)',
      );
    });

    it('cadastra Nome e Código em campos e payload separados', async () => {
      render(
        <ThemeProvider>
          <SubgruposTab publicId="apolice" />
        </ThemeProvider>,
      );
      fireEvent.click(
        screen.getByRole('button', { name: 'Adicionar Subgrupo' }),
      );
      await screen.findByRole('option', { name: 'Convênio A' });
      fireEvent.change(screen.getByLabelText('Nome'), {
        target: { value: 'Filial Norte' },
      });
      fireEvent.change(screen.getByLabelText('Código do Subgrupo'), {
        target: { value: '789' },
      });
      fireEvent.change(screen.getByLabelText('Convênio de Cobrança'), {
        target: { value: convenioPublicId },
      });
      fireEvent.click(screen.getByRole('button', { name: 'Salvar' }));
      await waitFor(() =>
        expect(criarApoliceSubgrupo).toHaveBeenCalledWith('apolice', {
          nome: 'Filial Norte',
          codigo: '789',
          observacao: '',
          convenioCobrancaPublicId: convenioPublicId,
        }),
      );
    });
  },
);
