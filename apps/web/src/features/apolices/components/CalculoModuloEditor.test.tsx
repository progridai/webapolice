import {
  act,
  fireEvent,
  render,
  screen,
  waitFor,
  within,
} from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { CalculoModuloEditor } from './CalculoModuloEditor';
import { calculoModuloApi } from '../api/calculoModulo.api';
import type { ConfiguracaoCalculoModulo } from '../api/calculoModulo.api';
import type { CoberturaModulo } from '../api/planoModulo.api';

vi.mock('../api/calculoModulo.api', async (original) => {
  const actual = await original<typeof import('../api/calculoModulo.api')>();
  return {
    ...actual,
    calculoModuloApi: {
      obter: vi.fn(),
      salvar: vi.fn(),
      importarFaixas: vi.fn(),
      modelo: vi.fn(),
    },
  };
});

const coberturas: CoberturaModulo[] = ['Morte', 'Invalidez', 'Sorteio'].map(
  (nome, i) => ({
    publicId: `vinculo-${i}`,
    coberturaPublicId: `cobertura-${i}`,
    nome,
    nomeReduzido: null,
    basica: null,
    reajuste: null,
    coberturaAtiva: true,
    ativo: true,
    premioTitular: 1,
    premioConjuge: 0,
  }),
);
const configuracao = (): ConfiguracaoCalculoModulo => ({
  completa: true,
  dados: {
    revisao: 2,
    tipoTaxa: 'GLOBAL',
    coberturas: coberturas.map((c, i) => ({
      vinculoPublicId: c.publicId,
      basica: i === 0,
      tipoCapital: i === 0 ? 'BASICA' : i === 1 ? 'PERCENTUAL' : 'FIXO',
      capitalMinimo: i === 0 ? '50000.00' : null,
      capitalMaximo: i === 0 ? '200000.00' : null,
      passoCapital: i === 0 ? '10000.00' : null,
      percentualBasica: i === 1 ? '50.0000' : null,
      capitalFixo: i === 2 ? '5000.00' : null,
      sorteiosMes: i === 2 ? 4 : null,
      capitais: [],
      faixas:
        i === 0
          ? [{ idadeDe: 14, idadeAte: 80, taxaPorMil: '0.59750000' }]
          : [],
    })),
  },
});
const props = {
  apolicePublicId: 'apolice',
  moduloPublicId: 'modulo',
  coberturas,
  podeAlterar: true,
};
async function abrir(podeAlterar = true) {
  const view = render(
    <CalculoModuloEditor {...props} podeAlterar={podeAlterar} />,
  );
  await screen.findByRole('form', {
    name: 'Regras de capital e taxas do Módulo',
  });
  return view;
}

describe('Configuração de capital e taxas do Módulo', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(calculoModuloApi.obter).mockResolvedValue(configuracao());
    vi.mocked(calculoModuloApi.salvar).mockImplementation(
      async (_a, _m, dados) => ({
        completa: true,
        dados: { ...dados, revisao: dados.revisao + 1 },
      }),
    );
  });

  it.each(['light', 'dark', 'sistema'])(
    'exibe as regras cadastradas e salva decimais exatos no tema %s',
    async (tema) => {
      document.documentElement.dataset.theme = tema;
      await abrir();
      expect(
        screen.getByRole<HTMLInputElement>('textbox', {
          name: 'Percentual da básica para Invalidez (%)',
        }).value,
      ).toBe('50.0000');
      fireEvent.change(screen.getByLabelText('Taxa por mil — Morte, faixa 1'), {
        target: { value: '0,12345678' },
      });
      fireEvent.click(
        screen.getByRole('button', {
          name: 'Salvar configuração de coberturas',
        }),
      );
      await screen.findByText('Configuração de coberturas salva.');
      expect(calculoModuloApi.salvar).toHaveBeenCalledWith(
        'apolice',
        'modulo',
        expect.objectContaining({
          revisao: 2,
          tipoTaxa: 'GLOBAL',
          coberturas: expect.arrayContaining([
            expect.objectContaining({
              basica: true,
              faixas: [{ idadeDe: 14, idadeAte: 80, taxaPorMil: '0.12345678' }],
            }),
          ]),
        }),
        expect.any(AbortSignal),
      );
      delete document.documentElement.dataset.theme;
    },
  );

  it('troca a básica sem deixar duas básicas e mostra tabelas por cobertura', async () => {
    await abrir();
    fireEvent.click(
      screen.getByRole('button', { name: 'Tornar básica: Invalidez' }),
    );
    expect(screen.queryByText('Morte — Básica')).toBeNull();
    expect(screen.getByText('Invalidez — Básica')).toBeTruthy();
    expect(
      screen.getByLabelText('Capital mínimo de Invalidez (R$)'),
    ).toBeTruthy();
    fireEvent.change(screen.getByLabelText('Tipo de taxa'), {
      target: { value: 'COBERTURA' },
    });
    expect(
      screen.getByRole('button', { name: 'Adicionar faixa de Morte' }),
    ).toBeTruthy();
    expect(
      screen.getByRole('button', { name: 'Adicionar faixa de Sorteio' }),
    ).toBeTruthy();
  });

  it('permite editar opções de capital e remover faixas do formulário', async () => {
    await abrir();
    fireEvent.click(
      screen.getByRole('button', { name: 'Definir/editar planos de capital' }),
    );
    fireEvent.click(
      screen.getByRole('button', { name: 'Adicionar opção de capital' }),
    );
    fireEvent.change(
      screen.getByLabelText('Opção de capital 1 de Morte (R$)'),
      { target: { value: '100000' } },
    );
    fireEvent.click(
      screen.getByRole('button', { name: 'Adicionar faixa de Morte' }),
    );
    expect(screen.getByLabelText('Idade de — Morte, faixa 2')).toBeTruthy();
    fireEvent.click(
      screen.getByRole('button', { name: 'Remover faixa 2 de Morte' }),
    );
    fireEvent.click(
      screen.getByRole('button', { name: 'Salvar configuração de coberturas' }),
    );
    await screen.findByText('Configuração de coberturas salva.');
    expect(calculoModuloApi.salvar).toHaveBeenCalledWith(
      'apolice',
      'modulo',
      expect.objectContaining({
        coberturas: expect.arrayContaining([
          expect.objectContaining({ capitais: [{ valor: '100000' }] }),
        ]),
      }),
      expect.any(AbortSignal),
    );
  });

  it('mantém valores preenchidos quando o backend recusa sobreposição ou revisão', async () => {
    vi.mocked(calculoModuloApi.salvar).mockRejectedValueOnce(
      new Error('Faixas sobrepostas. Recarregue a configuração.'),
    );
    await abrir();
    fireEvent.click(
      screen.getByRole('button', { name: 'Salvar configuração de coberturas' }),
    );
    await screen.findByText('Faixas sobrepostas. Recarregue a configuração.');
    expect(
      screen.getByRole<HTMLInputElement>('textbox', {
        name: 'Capital mínimo de Morte (R$)',
      }).value,
    ).toBe('50000.00');
    expect(
      screen.getByRole('button', { name: 'Recarregar configuração' }),
    ).toBeTruthy();
  });

  it('carrega com cancelamento e permite tentar novamente após erro', async () => {
    vi.mocked(calculoModuloApi.obter).mockRejectedValueOnce(
      new Error('Falha de consulta'),
    );
    render(<CalculoModuloEditor {...props} />);
    fireEvent.click(
      await screen.findByRole('button', { name: 'Tentar novamente' }),
    );
    await screen.findByLabelText('Tipo de taxa');
    expect(calculoModuloApi.obter).toHaveBeenCalledTimes(2);
  });

  it('cancela consulta pendente ao trocar o Módulo e descarta resposta antiga', async () => {
    let resolver: ((c: ConfiguracaoCalculoModulo) => void) | undefined;
    vi.mocked(calculoModuloApi.obter).mockImplementationOnce(
      () =>
        new Promise((resolve) => {
          resolver = resolve;
        }),
    );
    const view = render(<CalculoModuloEditor {...props} />);
    const signal = vi.mocked(calculoModuloApi.obter).mock.calls[0]?.[2];
    view.rerender(<CalculoModuloEditor {...props} moduloPublicId="outro" />);
    await screen.findByLabelText('Tipo de taxa');
    expect(signal?.aborted).toBe(true);
    await act(async () => {
      resolver?.({
        completa: false,
        dados: { revisao: 99, tipoTaxa: null, coberturas: [] },
      });
    });
    expect(
      screen.queryByText(
        'Vincule e ative as Coberturas do Módulo antes de configurar o cálculo.',
      ),
    ).toBeNull();
  });

  it('oferece consulta dos mesmos campos sem permitir salvar sem permissão', async () => {
    await abrir(false);
    const form = screen.getByRole('form', {
      name: 'Regras de capital e taxas do Módulo',
    });
    expect(
      within(form).queryByRole('button', {
        name: 'Salvar configuração de coberturas',
      }),
    ).toBeNull();
    expect(
      screen
        .getByRole<HTMLInputElement>('textbox', {
          name: 'Capital mínimo de Morte (R$)',
        })
        .closest('fieldset:disabled'),
    ).not.toBeNull();
  });

  it('importa faixas para conferência sem persistir automaticamente', async () => {
    vi.mocked(calculoModuloApi.importarFaixas).mockResolvedValue([
      { idadeDe: 20, idadeAte: 40, taxaPorMil: '0.654321' },
    ]);
    await abrir();
    fireEvent.change(screen.getByLabelText('Importar do Excel — Morte'), {
      target: { files: [new File(['planilha'], 'faixas.xlsx')] },
    });
    await screen.findByText(
      'Faixas importadas para conferência. Salve a configuração para gravar.',
    );
    expect(
      screen.getByRole<HTMLInputElement>('spinbutton', {
        name: 'Idade de — Morte, faixa 1',
      }).value,
    ).toBe('20');
    expect(calculoModuloApi.salvar).not.toHaveBeenCalled();
    expect(calculoModuloApi.importarFaixas).toHaveBeenCalledWith(
      'apolice',
      'modulo',
      expect.any(String),
      expect.any(AbortSignal),
    );
  });

  it('recusa arquivo de outro formato antes de enviar para a API', async () => {
    await abrir();
    fireEvent.change(screen.getByLabelText('Importar do Excel — Morte'), {
      target: { files: [new File(['texto'], 'faixas.xls')] },
    });
    await screen.findByText('Selecione uma planilha .xlsx de até 2 MB.');
    expect(calculoModuloApi.importarFaixas).not.toHaveBeenCalled();
  });

  it('cancela gravação pendente quando o formulário é desmontado', async () => {
    let resolver: ((c: ConfiguracaoCalculoModulo) => void) | undefined;
    vi.mocked(calculoModuloApi.salvar).mockImplementationOnce(
      () =>
        new Promise((resolve) => {
          resolver = resolve;
        }),
    );
    const view = await abrir();
    fireEvent.click(
      screen.getByRole('button', { name: 'Salvar configuração de coberturas' }),
    );
    await waitFor(() => expect(calculoModuloApi.salvar).toHaveBeenCalledOnce());
    const signal = vi.mocked(calculoModuloApi.salvar).mock.calls[0]?.[3];
    view.unmount();
    expect(signal?.aborted).toBe(true);
    await act(async () => {
      resolver?.(configuracao());
    });
  });
});
