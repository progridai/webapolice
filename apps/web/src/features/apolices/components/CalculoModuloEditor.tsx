import { useCallback, useEffect, useRef, useState } from 'react';
import {
  Alert,
  Button,
  FormField,
  Input,
  Select,
} from '../../../components/ui';
import { useConsulta } from '../../../shared/hooks/useConsulta';
import type { CoberturaModulo } from '../api/planoModulo.api';
import {
  baixarModeloFaixas,
  calculoModuloApi,
  lerPlanilhaFaixas,
} from '../api/calculoModulo.api';
import type { ConfiguracaoCalculoModulo } from '../api/calculoModulo.api';
import {
  calculoModuloSchema,
  formularioCalculo,
} from '../schemas/calculoModulo.schema';
import type { CalculoModuloFormulario } from '../schemas/calculoModulo.schema';

interface Props {
  apolicePublicId: string;
  moduloPublicId: string;
  coberturas: CoberturaModulo[];
  podeAlterar: boolean;
}
const mensagem = (erro: unknown) =>
  erro instanceof Error
    ? erro.message
    : 'Não foi possível concluir a operação.';
type CoberturaFormulario = CalculoModuloFormulario['coberturas'][number];

export function CalculoModuloEditor(props: Props) {
  const { apolicePublicId, moduloPublicId } = props;
  const carregar = useCallback(
    (signal: AbortSignal) =>
      calculoModuloApi.obter(apolicePublicId, moduloPublicId, signal),
    [apolicePublicId, moduloPublicId],
  );
  const consulta = useConsulta(
    carregar,
    'Não foi possível carregar as regras de cálculo.',
  );
  if (consulta.isLoading)
    return <p role="status">Carregando regras de capital e taxas...</p>;
  if (consulta.error)
    return (
      <Alert variant="error" title="Erro ao carregar regras">
        <p>{consulta.error.message}</p>
        <Button onClick={() => void consulta.refetch()}>
          Tentar novamente
        </Button>
      </Alert>
    );
  if (!consulta.data) return <p>Nenhuma configuração disponível.</p>;
  return (
    <CalculoFormulario
      key={`${apolicePublicId}:${moduloPublicId}:${consulta.data.dados.revisao}`}
      {...props}
      inicial={consulta.data}
      onRecarregar={() => void consulta.refetch()}
    />
  );
}

function CalculoFormulario({
  apolicePublicId,
  moduloPublicId,
  coberturas,
  podeAlterar,
  inicial,
  onRecarregar,
}: Props & { inicial: ConfiguracaoCalculoModulo; onRecarregar: () => void }) {
  const [dados, setDados] = useState(() => formularioCalculo(inicial.dados));
  const [erro, setErro] = useState('');
  const [aviso, setAviso] = useState('');
  const [completa, setCompleta] = useState(inicial.completa);
  const [operacao, setOperacao] = useState<string | null>(null);
  const [planosAbertos, setPlanosAbertos] = useState<string[]>([]);
  const controller = useRef<AbortController | null>(null);
  useEffect(() => () => controller.current?.abort(), []);
  const iniciar = (nome: string) => {
    controller.current?.abort();
    const atual = new AbortController();
    controller.current = atual;
    setOperacao(nome);
    setErro('');
    setAviso('');
    return atual;
  };
  function alterar(index: number, valor: Partial<CoberturaFormulario>) {
    setDados((d) => ({
      ...d,
      coberturas: d.coberturas.map((c, i) =>
        i === index ? { ...c, ...valor } : c,
      ),
    }));
    setCompleta(false);
    setAviso('');
  }
  function tornarBasica(index: number) {
    setDados((d) => ({
      ...d,
      coberturas: d.coberturas.map((c, i) => {
        if (i === index)
          return {
            ...c,
            basica: true,
            tipoCapital: 'BASICA',
            percentualBasica: '',
            capitalFixo: '',
          };
        if (!c.basica) return c;
        return {
          ...c,
          basica: false,
          tipoCapital: 'PERCENTUAL',
          capitalMinimo: '',
          capitalMaximo: '',
          passoCapital: '',
          capitais: [],
          faixas: d.tipoTaxa === 'GLOBAL' ? [] : c.faixas,
        };
      }),
    }));
    setCompleta(false);
    setAviso('Revise os capitais e as taxas após trocar a Cobertura básica.');
  }
  async function salvar(event: React.FormEvent) {
    event.preventDefault();
    setErro('');
    const validado = calculoModuloSchema.safeParse(dados);
    if (!validado.success) {
      setErro(
        validado.error.issues[0]?.message ??
          'Confira os campos da configuração.',
      );
      return;
    }
    const atual = iniciar('salvar');
    try {
      const salvo = await calculoModuloApi.salvar(
        apolicePublicId,
        moduloPublicId,
        validado.data,
        atual.signal,
      );
      if (!atual.signal.aborted) {
        setDados(formularioCalculo(salvo.dados));
        setCompleta(salvo.completa);
        setAviso('Configuração de coberturas salva.');
      }
    } catch (e) {
      if (!atual.signal.aborted) setErro(mensagem(e));
    } finally {
      if (!atual.signal.aborted) setOperacao(null);
    }
  }
  async function importar(file: File, index: number) {
    const atual = iniciar('importar');
    try {
      const base64 = await lerPlanilhaFaixas(file, atual.signal);
      const faixas = await calculoModuloApi.importarFaixas(
        apolicePublicId,
        moduloPublicId,
        base64,
        atual.signal,
      );
      if (!atual.signal.aborted) {
        alterar(index, {
          faixas: faixas.map((f) => ({
            ...f,
            idadeDe: String(f.idadeDe),
            idadeAte: String(f.idadeAte),
          })),
        });
        setAviso(
          'Faixas importadas para conferência. Salve a configuração para gravar.',
        );
      }
    } catch (e) {
      if (!atual.signal.aborted) setErro(mensagem(e));
    } finally {
      if (!atual.signal.aborted) setOperacao(null);
    }
  }
  async function modelo() {
    const atual = iniciar('modelo');
    try {
      const arquivo = await calculoModuloApi.modelo(
        apolicePublicId,
        moduloPublicId,
        atual.signal,
      );
      if (!atual.signal.aborted) baixarModeloFaixas(arquivo.arquivoBase64);
    } catch (e) {
      if (!atual.signal.aborted) setErro(mensagem(e));
    } finally {
      if (!atual.signal.aborted) setOperacao(null);
    }
  }
  if (dados.coberturas.length === 0)
    return (
      <p>
        Vincule e ative as Coberturas do Módulo antes de configurar o cálculo.
      </p>
    );
  return (
    <form
      onSubmit={(e) => void salvar(e)}
      className="flex flex-col gap-3"
      aria-label="Regras de capital e taxas do Módulo"
    >
      <h4 className="font-semibold">Regras de capital e taxas</h4>
      <p className="text-sm text-texto-secundario">
        Escolha uma única básica. Configure o capital de cada cobertura e as
        taxas por idade do segurado titular.
      </p>
      <p role="status">
        {completa
          ? 'Configuração completa e salva.'
          : 'Configuração pendente ou com alterações não salvas.'}
      </p>
      {erro && (
        <Alert variant="error" title="Não foi possível salvar as regras">
          <p>{erro}</p>
          <Button
            variant="secondary"
            disabled={!!operacao}
            onClick={onRecarregar}
          >
            Recarregar configuração
          </Button>
        </Alert>
      )}
      {aviso && <p role="status">{aviso}</p>}
      <fieldset
        disabled={!podeAlterar || !!operacao}
        className="flex flex-col gap-3"
      >
        <FormField label="Tipo de taxa" required>
          <Select
            value={dados.tipoTaxa}
            options={[
              { value: 'GLOBAL', label: 'Taxa global do pacote' },
              { value: 'COBERTURA', label: 'Taxa individual por cobertura' },
            ]}
            onChange={(e) => {
              const tipoTaxa =
                e.target.value === 'COBERTURA' ? 'COBERTURA' : 'GLOBAL';
              setDados((d) => ({
                ...d,
                tipoTaxa,
                coberturas: d.coberturas.map((c) => ({
                  ...c,
                  faixas: tipoTaxa === 'GLOBAL' && !c.basica ? [] : c.faixas,
                })),
              }));
              setCompleta(false);
              setAviso(
                'Confira as tabelas após mudar o tipo de taxa. Na taxa global, as tabelas individuais das complementares são removidas ao salvar.',
              );
            }}
          />
        </FormField>
        <p className="text-sm text-texto-secundario">
          {dados.tipoTaxa === 'GLOBAL'
            ? 'A taxa da básica vale para o pacote inteiro. As demais coberturas definem seus capitais.'
            : 'Cada cobertura tem sua própria tabela de taxas. O capital pode ser fixo ou derivado da básica.'}{' '}
          Idades inicial e final são inclusivas; faixas não podem se sobrepor.
        </p>
        {dados.coberturas.map((c, index) => {
          const nome =
            coberturas.find((v) => v.publicId === c.vinculoPublicId)?.nome ??
            'Cobertura';
          const planos = planosAbertos.includes(c.vinculoPublicId);
          return (
            <fieldset
              key={c.vinculoPublicId}
              className="border border-borda rounded p-3 flex flex-col gap-3"
            >
              <legend className="font-semibold">
                {nome}
                {c.basica ? ' — Básica' : ''}
              </legend>
              {!c.basica && (
                <div>
                  <Button
                    size="small"
                    variant="secondary"
                    onClick={() => tornarBasica(index)}
                  >
                    Tornar básica: {nome}
                  </Button>
                </div>
              )}
              {c.basica ? (
                <>
                  <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                    <CampoDecimal
                      label={`Capital mínimo de ${nome} (R$)`}
                      valor={c.capitalMinimo}
                      alterar={(v) => alterar(index, { capitalMinimo: v })}
                    />
                    <CampoDecimal
                      label={`Capital máximo de ${nome} (R$)`}
                      valor={c.capitalMaximo}
                      alterar={(v) => alterar(index, { capitalMaximo: v })}
                    />
                    <CampoDecimal
                      label={`Passo de capital de ${nome} (R$)`}
                      valor={c.passoCapital}
                      alterar={(v) => alterar(index, { passoCapital: v })}
                    />
                  </div>
                  <p className="text-sm text-texto-secundario">
                    Sem planos de capital explícitos, serão utilizados o mínimo,
                    o máximo e o passo.
                  </p>
                  <div>
                    <Button
                      variant="secondary"
                      size="small"
                      aria-expanded={planos}
                      onClick={() =>
                        setPlanosAbertos((p) =>
                          planos
                            ? p.filter((id) => id !== c.vinculoPublicId)
                            : [...p, c.vinculoPublicId],
                        )
                      }
                    >
                      Definir/editar planos de capital
                    </Button>
                  </div>
                  {(planos || !podeAlterar) && (
                    <div className="flex flex-col gap-2">
                      {c.capitais.map((capital, i) => (
                        <div key={i} className="flex items-end gap-2">
                          <CampoDecimal
                            label={`Opção de capital ${i + 1} de ${nome} (R$)`}
                            valor={capital.valor}
                            alterar={(valor) =>
                              alterar(index, {
                                capitais: c.capitais.map((v, j) =>
                                  j === i ? { valor } : v,
                                ),
                              })
                            }
                          />
                          <Button
                            variant="secondary"
                            size="small"
                            onClick={() =>
                              alterar(index, {
                                capitais: c.capitais.filter((_, j) => j !== i),
                              })
                            }
                          >
                            Remover opção {i + 1}
                          </Button>
                        </div>
                      ))}
                      <div>
                        <Button
                          variant="secondary"
                          size="small"
                          disabled={c.capitais.length >= 1000}
                          onClick={() =>
                            alterar(index, {
                              capitais: [...c.capitais, { valor: '' }],
                            })
                          }
                        >
                          Adicionar opção de capital
                        </Button>
                      </div>
                    </div>
                  )}
                </>
              ) : (
                <>
                  <FormField label={`Capital de ${nome}`} required>
                    <Select
                      value={c.tipoCapital}
                      options={[
                        { value: 'PERCENTUAL', label: 'Percentual da básica' },
                        { value: 'FIXO', label: 'Capital próprio fixo' },
                      ]}
                      onChange={(e) =>
                        alterar(index, {
                          tipoCapital:
                            e.target.value === 'FIXO' ? 'FIXO' : 'PERCENTUAL',
                          percentualBasica: '',
                          capitalFixo: '',
                        })
                      }
                    />
                  </FormField>
                  {c.tipoCapital === 'FIXO' ? (
                    <CampoDecimal
                      label={`Capital fixo de ${nome} (R$)`}
                      valor={c.capitalFixo}
                      alterar={(v) => alterar(index, { capitalFixo: v })}
                    />
                  ) : (
                    <CampoDecimal
                      label={`Percentual da básica para ${nome} (%)`}
                      valor={c.percentualBasica}
                      alterar={(v) => alterar(index, { percentualBasica: v })}
                    />
                  )}
                </>
              )}
              <FormField
                label={`Sorteios por mês de ${nome}`}
                hint="Preencha somente quando esta cobertura incluir sorteios."
              >
                <Input
                  type="number"
                  min={1}
                  step={1}
                  value={c.sorteiosMes}
                  onChange={(e) =>
                    alterar(index, { sorteiosMes: e.target.value })
                  }
                />
              </FormField>
              {(dados.tipoTaxa === 'COBERTURA' || c.basica) && (
                <>
                  <h5 className="font-medium">
                    {dados.tipoTaxa === 'GLOBAL'
                      ? 'Taxas do pacote por faixa etária (‰)'
                      : `Taxas de ${nome} por faixa etária (‰)`}
                  </h5>
                  {c.faixas.length === 0 && (
                    <p className="text-sm text-texto-secundario">
                      Nenhuma faixa informada. Adicione as faixas ou importe a
                      planilha.
                    </p>
                  )}
                  {c.faixas.map((f, i) => (
                    <div
                      key={i}
                      className="grid grid-cols-1 sm:grid-cols-4 gap-3 items-end"
                    >
                      <FormField
                        label={`Idade de — ${nome}, faixa ${i + 1}`}
                        required
                      >
                        <Input
                          type="number"
                          min={0}
                          max={120}
                          step={1}
                          required
                          value={f.idadeDe}
                          onChange={(e) =>
                            alterar(index, {
                              faixas: c.faixas.map((v, j) =>
                                j === i ? { ...v, idadeDe: e.target.value } : v,
                              ),
                            })
                          }
                        />
                      </FormField>
                      <FormField
                        label={`Idade até — ${nome}, faixa ${i + 1}`}
                        required
                      >
                        <Input
                          type="number"
                          min={0}
                          max={120}
                          step={1}
                          required
                          value={f.idadeAte}
                          onChange={(e) =>
                            alterar(index, {
                              faixas: c.faixas.map((v, j) =>
                                j === i
                                  ? { ...v, idadeAte: e.target.value }
                                  : v,
                              ),
                            })
                          }
                        />
                      </FormField>
                      <CampoDecimal
                        label={`Taxa por mil — ${nome}, faixa ${i + 1}`}
                        valor={f.taxaPorMil}
                        alterar={(taxaPorMil) =>
                          alterar(index, {
                            faixas: c.faixas.map((v, j) =>
                              j === i ? { ...v, taxaPorMil } : v,
                            ),
                          })
                        }
                      />
                      <Button
                        variant="secondary"
                        size="small"
                        onClick={() =>
                          alterar(index, {
                            faixas: c.faixas.filter((_, j) => j !== i),
                          })
                        }
                      >
                        Remover faixa {i + 1} de {nome}
                      </Button>
                    </div>
                  ))}
                  <div className="flex flex-wrap items-end gap-2">
                    <Button
                      variant="secondary"
                      size="small"
                      disabled={c.faixas.length >= 121}
                      onClick={() =>
                        alterar(index, {
                          faixas: [
                            ...c.faixas,
                            { idadeDe: '', idadeAte: '', taxaPorMil: '' },
                          ],
                        })
                      }
                    >
                      Adicionar faixa de {nome}
                    </Button>
                    <FormField
                      label={`Importar do Excel — ${nome}`}
                      hint=".xlsx, até 2 MB. A importação substitui as faixas deste cartão."
                    >
                      <Input
                        type="file"
                        accept=".xlsx"
                        onChange={(e) => {
                          const file = e.target.files?.[0];
                          e.target.value = '';
                          if (file) void importar(file, index);
                        }}
                      />
                    </FormField>
                    <Button
                      variant="secondary"
                      size="small"
                      onClick={() => void modelo()}
                    >
                      Modelo de faixas
                    </Button>
                  </div>
                </>
              )}
            </fieldset>
          );
        })}
      </fieldset>
      {podeAlterar && (
        <div className="flex justify-end">
          <Button
            type="submit"
            disabled={!!operacao}
            loading={operacao === 'salvar'}
          >
            Salvar configuração de coberturas
          </Button>
        </div>
      )}
      {operacao && (
        <p role="status">
          {operacao === 'salvar'
            ? 'Salvando configuração...'
            : operacao === 'importar'
              ? 'Lendo e validando planilha...'
              : 'Preparando modelo...'}
        </p>
      )}
    </form>
  );
}

function CampoDecimal({
  label,
  valor,
  alterar,
}: {
  label: string;
  valor: string;
  alterar: (valor: string) => void;
}) {
  return (
    <FormField label={label} required>
      <Input
        inputMode="decimal"
        required
        value={valor}
        onChange={(e) => alterar(e.target.value)}
      />
    </FormField>
  );
}
