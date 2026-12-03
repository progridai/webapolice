export interface ApoliceListItem {
  publicId: string;
  numeroPrincipal: string;
  estipulanteNome: string;
  seguradoraNome: string;
  dataInicioVigencia: string; // Date string
  dataFimVigencia: string; // Date string
  status: string;
  ativo: boolean;
  quantidadeRamos: number;
  resumoRamos: string;
}

export interface ApolicesQuery {
  page?: number;
  pageSize?: number;
  busca?: string;
  status?: string;
  ativo?: boolean;
  estipulanteId?: string;
  seguradoraId?: string;
  tipoRamo?: string;
  vigenciaDataReferencia?: string;
}

/** Contrato atual de POST/PUT da base da Apólice; as referências ainda são numéricas. */
export interface SalvarApoliceRequest {
  estipulanteId: number;
  seguradoraId: number;
  corretoraId: number | null;
  nome: string;
  dataInicioVigencia: string;
  dataFimVigencia: string | null;
  dataAniversario: string | null;
  observacao?: string;
}

export type { PagedResult } from '../../../shared/types/pagination';

export interface ApoliceRamoResult {
  vinculoPublicId?: string;
  publicId: string;
  ramoCodigo: string;
  ramoNome: string;
  numeroApolice?: string;
  iofPercentual?: number;
  ativo: boolean;
}

export interface ApoliceDetalheResponse {
  publicId: string;
  nome: string;
  estipulanteId: number;
  estipulanteNome: string;
  seguradoraId: number;
  seguradoraNome: string;
  corretoraId?: number;
  corretoraNome?: string;
  dataInicioVigencia?: string;
  dataFimVigencia?: string;
  dataAniversario?: string;
  status: string;
  ativo: boolean;
  observacao?: string;
  ramos: ApoliceRamoResult[];
  configuracao?: {
    tipoAdesao?: string;
    custeio?: string;
    carenciaDias?: number;
    mesBaseReajuste?: number;
    indiceReajuste?: string;
    cobreConjuge: boolean;
    controlaExcedente: boolean;
    diaCorteFaturamento?: number;
    prazoAvisoSinistroDias?: number;
  };
}

export interface ApoliceVidaListItem {
  clienteVinculoPublicId?: string | null;
  vinculoMatricula?: string | null;
  possuiPropostas?: boolean;
  apoliceVidaPublicId: string;
  clientePublicId: string;
  clienteNome: string;
  clienteDocumentoMascarado?: string;
  apoliceSubgrupoPublicId?: string;
  subgrupoNome?: string;
  subgrupoCodigo?: string | null;
  subgrupoExibicao?: string | null;
  apoliceModuloPublicId?: string;
  moduloNome?: string;
  dataInicioVigencia?: string;
  dataFimVigencia?: string;
  ativo: boolean;
  status: string;
  observacao?: string;
}

export interface ApoliceVidaQuery {
  page?: number;
  pageSize?: number;
  busca?: string;
  status?: string;
  apoliceSubgrupoPublicId?: string;
  apoliceModuloPublicId?: string;
  vigenciaDataReferencia?: string;
}

export interface CriarApoliceVidaRequest {
  completarVinculoSemEstipulante?: boolean;
  clienteVinculoPublicId?: string | null;
  novaMatricula?: string | null;
  clientePublicId: string;
  apoliceSubgrupoPublicId?: string | null;
  apoliceModuloPublicId?: string | null;
  dataInicioVigencia?: string | null;
  dataFimVigencia?: string | null;
  observacao?: string | null;
}

export interface AlterarApoliceVidaRequest {
  completarVinculoSemEstipulante?: boolean;
  clienteVinculoPublicId?: string | null;
  novaMatricula?: string | null;
  dataInicioVigencia?: string | null;
  dataFimVigencia?: string | null;
  observacao?: string | null;
  apoliceSubgrupoPublicId?: string | null;
  apoliceModuloPublicId?: string | null;
}

export interface ApoliceSubestipulanteResult {
  vinculoPublicId?: string;
  subestipulantePublicId: string;
  nome: string;
  documento?: string;
  codigo?: string;
  dataInicio?: string;
  dataFim?: string;
  ativo: boolean;
}

export interface ApoliceCoberturaResult {
  coberturaIdInternal: number;
  ativo: boolean;
  importanciaSeguradaOverride?: number;
  premioOverride?: number;
  publicId?: string;
  nome?: string;
  premioTitularOverride?: number | null;
  premioConjugeOverride?: number | null;
  premioTitularPadrao?: number | null;
  premioConjugePadrao?: number | null;
  premioTitularEfetivo?: number | null;
  premioConjugeEfetivo?: number | null;
}

export interface ApolicePlanoResult {
  publicId?: string;
  nome?: string;
  planoIdInternal: number;
  tabelaPrecoIdInternal?: number;
  ativo: boolean;
  coberturas: ApoliceCoberturaResult[];
}

export interface ApoliceProdutoResult {
  publicId?: string;
  nome?: string | null;
  produtoIdInternal: number;
  ativo: boolean;
  planos: ApolicePlanoResult[];
}

export interface ApoliceUniversoPermitidoResult {
  produtos: ApoliceProdutoResult[];
}

export interface ApoliceHistoricoResult {
  acao: string;
  descricao?: string;
  usuarioPublicId?: string;
  dataAcao: string;
}

export interface ApoliceSubgrupoResult {
  codigo?: string | null;
  subgrupoPublicId: string;
  nome: string;
  nomeExibicao?: string;
  convenioCobrancaPublicId?: string | null;
  observacao?: string;
  ativo: boolean;
  convenioCobrancaNome?: string;
  convenioCobrancaAtivo?: boolean;
}

export interface CriarSubgrupoApoliceRequest {
  codigo: string;
  nome: string;
  convenioCobrancaPublicId?: string | null;
  observacao?: string | null;
}

export interface AlterarSubgrupoApoliceRequest {
  codigo: string;
  nome: string;
  convenioCobrancaPublicId?: string | null;
  observacao?: string | null;
}

// ── Módulos da Apólice ───────────────────────────────────────────────────────
// publicId  → apoliceModuloPublicId (seguro.apolice_modulo)
// moduloPublicId → publicId do cadastro global (cadastro.modulo)

export interface ApoliceModuloResult {
  publicId: string; // apoliceModuloPublicId — identificador do vínculo
  moduloPublicId: string; // publicId do cadastro.modulo
  nome: string;
  descricao?: string;
  dataInicio?: string;
  dataFim?: string;
  observacao?: string;
  ativo: boolean;
}

export interface CriarModuloApoliceRequest {
  moduloPublicId: string; // obrigatório — publicId do cadastro.modulo
  dataInicio?: string | null;
  dataFim?: string | null;
  observacao?: string | null;
}

export interface AlterarModuloApoliceRequest {
  dataInicio?: string | null;
  dataFim?: string | null;
  observacao?: string | null;
}
