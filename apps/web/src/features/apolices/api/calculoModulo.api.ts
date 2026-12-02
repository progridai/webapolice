import { httpClient } from '../../../services/http/httpClient';

export interface FaixaEtaria {
  idadeDe: number;
  idadeAte: number;
  taxaPorMil: string;
}
export interface CoberturaCalculo {
  vinculoPublicId: string;
  basica: boolean;
  tipoCapital: string | null;
  capitalMinimo: string | null;
  capitalMaximo: string | null;
  passoCapital: string | null;
  percentualBasica: string | null;
  capitalFixo: string | null;
  sorteiosMes: number | null;
  faixas: FaixaEtaria[];
  capitais: { valor: string }[];
}
export interface CalculoModuloDados {
  revisao: number;
  tipoTaxa: string | null;
  coberturas: CoberturaCalculo[];
}
export interface ConfiguracaoCalculoModulo {
  dados: CalculoModuloDados;
  completa: boolean;
}
const caminho = (apolice: string, modulo: string) =>
  `/api/apolices/${apolice}/modulos/${modulo}/plano/calculo`;

export const calculoModuloApi = {
  obter: async (apolice: string, modulo: string, signal?: AbortSignal) =>
    (
      await httpClient.get<ConfiguracaoCalculoModulo>(
        caminho(apolice, modulo),
        { signal },
      )
    ).data,
  salvar: async (
    apolice: string,
    modulo: string,
    dados: CalculoModuloDados,
    signal?: AbortSignal,
  ) =>
    (
      await httpClient.put<ConfiguracaoCalculoModulo>(
        caminho(apolice, modulo),
        dados,
        { signal },
      )
    ).data,
  importarFaixas: async (
    apolice: string,
    modulo: string,
    arquivoBase64: string,
    signal?: AbortSignal,
  ) =>
    (
      await httpClient.post<FaixaEtaria[]>(
        `${caminho(apolice, modulo)}/importar-faixas`,
        { arquivoBase64 },
        { signal },
      )
    ).data,
  modelo: async (apolice: string, modulo: string, signal?: AbortSignal) =>
    (
      await httpClient.get<{ arquivoBase64: string }>(
        `${caminho(apolice, modulo)}/modelo-faixas`,
        { signal },
      )
    ).data,
};

export async function lerPlanilhaFaixas(
  file: File,
  signal: AbortSignal,
): Promise<string> {
  if (!file.name.toLowerCase().endsWith('.xlsx') || file.size > 2 * 1024 * 1024)
    throw new Error('Selecione uma planilha .xlsx de até 2 MB.');
  signal.throwIfAborted();
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    const abort = () => {
      reader.abort();
      reject(new DOMException('Leitura cancelada.', 'AbortError'));
    };
    const limpar = () => signal.removeEventListener('abort', abort);
    reader.onload = () => {
      limpar();
      if (typeof reader.result === 'string')
        resolve(reader.result.slice(reader.result.indexOf(',') + 1));
      else reject(new Error('Não foi possível ler a planilha.'));
    };
    reader.onerror = () => {
      limpar();
      reject(new Error('Não foi possível ler a planilha.'));
    };
    reader.onabort = limpar;
    signal.addEventListener('abort', abort, { once: true });
    reader.readAsDataURL(file);
  });
}

export function baixarModeloFaixas(base64: string) {
  const bytes = Uint8Array.from(atob(base64), (c) => c.charCodeAt(0));
  const url = URL.createObjectURL(
    new Blob([bytes], {
      type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
    }),
  );
  const a = document.createElement('a');
  a.href = url;
  a.download = 'modelo-faixas-etarias.xlsx';
  document.body.append(a);
  a.click();
  a.remove();
  URL.revokeObjectURL(url);
}
