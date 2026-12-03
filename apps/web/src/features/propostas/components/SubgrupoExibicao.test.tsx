import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { render, screen, within } from '@testing-library/react';
import { ThemeProvider } from '../../../shared/theme/ThemeContext';
import { useAuthorization } from '../../../auth/AuthorizationProvider';
import { makeAuthorization } from '../../../../tests/helpers/authorization';
import { obterProposta, criarPropostaDaVida } from '../api/propostas.api';
import { PropostaDetalhes } from './PropostaDetalhes';
import { CriarPropostaDialog } from './CriarPropostaDialog';
import { detalhe } from './propostas.fixtures';

vi.mock('../../../auth/AuthorizationProvider');
vi.mock('../api/propostas.api');

beforeEach(() => {
  vi.clearAllMocks();
  vi.mocked(useAuthorization).mockReturnValue(
    makeAuthorization({
      permissoes: ['propostas.visualizar'],
      modulosHabilitados: ['APOLICES'],
      recursosHabilitados: ['PROPOSTAS'],
    }),
  );
});
afterEach(() => {
  localStorage.removeItem('webapolice-tema');
  document.documentElement.removeAttribute('data-theme');
});

describe.each(['claro', 'escuro', 'sistema'])(
  'SubgrupoExibicao em Propostas no tema %s',
  (tema) => {
    beforeEach(() => localStorage.setItem('webapolice-tema', tema));

    it.each([
      { nome: 'Matriz Atual', codigo: '987', exibicao: 'Matriz Atual (987)' },
      { nome: 'Matriz Legada', codigo: null, exibicao: 'Matriz Legada' },
      { nome: undefined, codigo: null, exibicao: null },
    ])(
      'confirma criação usando $exibicao da Vida sem alterar os valores brutos',
      (caso) => {
        const vida = {
          apoliceVidaPublicId: 'vida',
          clientePublicId: 'cliente',
          clienteNome: 'Cliente de Teste',
          ativo: true,
          status: 'ativa',
          subgrupoNome: caso.nome,
          subgrupoCodigo: caso.codigo,
          subgrupoExibicao: caso.exibicao,
        };
        render(
          <ThemeProvider>
            <CriarPropostaDialog
              apolicePublicId="apolice"
              vida={vida}
              onClose={vi.fn()}
              onCriada={vi.fn()}
            />
          </ThemeProvider>,
        );
        const label = within(screen.getByRole('dialog')).getByText('Subgrupo:');
        expect(label.nextElementSibling?.textContent).toBe(
          caso.exibicao ?? 'Não informado',
        );
        expect(label.nextElementSibling?.textContent).not.toMatch(
          /null|undefined|\(\s*\)/,
        );
        expect(vida.subgrupoNome).toBe(caso.nome);
        expect(criarPropostaDaVida).not.toHaveBeenCalled();
      },
    );

    it.each([
      {
        exibicao: 'Matriz Atual (987)',
        snapshot: 'Nome Histórico',
        esperado: 'Matriz Atual (987)',
      },
      {
        exibicao: 'Matriz Legada',
        snapshot: 'Nome Histórico',
        esperado: 'Matriz Legada',
      },
      {
        exibicao: 'Nome Histórico',
        snapshot: 'Nome Histórico',
        esperado: 'Nome Histórico',
      },
      { exibicao: null, snapshot: null, esperado: 'Não informado' },
    ])(
      'consulta detalhe com $esperado sem reescrever snapshot',
      async (caso) => {
        const resposta = {
          ...detalhe,
          subgrupoNomeRegistrado: caso.snapshot,
          subgrupoExibicao: caso.exibicao,
        };
        vi.mocked(obterProposta).mockResolvedValue(resposta);
        render(
          <ThemeProvider>
            <PropostaDetalhes
              publicId={detalhe.publicId}
              onVoltar={vi.fn()}
              onNovaVersao={vi.fn()}
            />
          </ThemeProvider>,
        );
        await screen.findByText('Plano da Adesão');
        const label = screen.getByText(
          /^Subgrupo(?:\s*\(cadastro atual\))?:$/i,
        );
        expect(label.nextElementSibling?.textContent).toBe(caso.esperado);
        expect(screen.queryByText('Subgrupo registrado:')).toBeNull();
        expect(resposta.subgrupoNomeRegistrado).toBe(caso.snapshot);
        expect(obterProposta).toHaveBeenCalledOnce();
      },
    );

    it('nova consulta reflete cadastro atual e preserva snapshot e histórico recebidos', async () => {
      const historico = [
        {
          dataAlteracao: '2026-11-11T10:00:00Z',
          motivo: 'Revisão',
          observacao: 'Subgrupo da Adesão',
          propostaAnteriorPublicId: null,
          versaoAnterior: 0,
          propostaNovaPublicId: detalhe.publicId,
          versaoNova: 1,
        },
      ];
      const primeira = {
        ...detalhe,
        historico,
        subgrupoExibicao: 'Matriz (7)',
      };
      const segunda = {
        ...detalhe,
        historico,
        subgrupoExibicao: 'Filial Atual (987)',
      };
      const snapshot = detalhe.subgrupoNomeRegistrado;
      const evidencia = JSON.stringify(historico);
      vi.mocked(obterProposta)
        .mockResolvedValueOnce(primeira)
        .mockResolvedValueOnce(segunda);
      const view = render(
        <ThemeProvider>
          <PropostaDetalhes
            publicId={detalhe.publicId}
            onVoltar={vi.fn()}
            onNovaVersao={vi.fn()}
          />
        </ThemeProvider>,
      );
      expect(await screen.findByText('Matriz (7)')).toBeTruthy();
      view.unmount();
      render(
        <ThemeProvider>
          <PropostaDetalhes
            publicId={detalhe.publicId}
            onVoltar={vi.fn()}
            onNovaVersao={vi.fn()}
          />
        </ThemeProvider>,
      );
      expect(await screen.findByText('Filial Atual (987)')).toBeTruthy();
      expect(screen.queryByText('Matriz (7)')).toBeNull();
      expect(segunda.subgrupoNomeRegistrado).toBe(snapshot);
      expect(JSON.stringify(segunda.historico)).toBe(evidencia);
      expect(obterProposta).toHaveBeenCalledTimes(2);
    });

    it('API antiga permite fallback no nome histórico sem inventar código', async () => {
      vi.mocked(obterProposta).mockResolvedValue(detalhe);
      render(
        <ThemeProvider>
          <PropostaDetalhes
            publicId={detalhe.publicId}
            onVoltar={vi.fn()}
            onNovaVersao={vi.fn()}
          />
        </ThemeProvider>,
      );
      expect(await screen.findByText('Subgrupo da Adesão')).toBeTruthy();
      expect(screen.queryByText(/Subgrupo da Adesão\s*\(/)).toBeNull();
      expect(criarPropostaDaVida).not.toHaveBeenCalled();
    });
  },
);
