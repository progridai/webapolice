# Exibição do Subgrupo por Nome e Código

## Decisão e escopo

Continuidade do [documento 112](112-codigo-subgrupo.md). A identificação visual
é `Nome (Código)`, ou somente nome quando o legado não possui código. Cadastro
e edição do próprio Subgrupo mantêm inputs e payloads brutos separados. Não há
nova rota, request, dependência, migration ou descrição concatenada persistida.

Nas propostas, a apresentação usa nome e código ATUAIS do Subgrupo vinculado
à proposta, inclusive quando suas condições são próprias e diferentes da Vida.
`subgrupoNomeRegistrado` permanece snapshot bruto, sem regravação. Somente na
ausência de vínculo disponível a apresentação recorre ao nome histórico, sem
inventar código ou misturar nome histórico com código atual.

## Contratos de leitura

- Subgrupos, lista e detalhe: preservam `nome`/`codigo`; acrescentam `nomeExibicao`.
- Vidas, lista e detalhe: preservam `subgrupoNome`; acrescentam `subgrupoCodigo`
  e `subgrupoExibicao` anuláveis do vínculo atual.
- Detalhe de Proposta: acrescenta `subgrupoExibicao` anulável, preservando todos
  os snapshots e as regras existentes.
- Opções de condições: Subgrupos usam `OpcaoSubgrupoCondicoes`, com `publicId`,
  `nome`, `codigo` anulável e `nomeExibicao`; Módulos continuam usando
  `OpcaoCondicoes`, sem campos adicionais.
- Comparação: `atual`, `modulo` e `mantendoAjustes` apresentam
  `subgrupoExibicao`. Atual usa o vínculo da proposta; os destinos usam o
  Subgrupo selecionado. Sem identificação, a propriedade visual é omitida.

A composição está centralizada em `Application/SubgrupoExibicaoFormatter.cs`.
Remove apenas espaços nas extremidades para apresentação, trata código vazio
ou whitespace como ausente e retorna null quando não há nome. Não converte o
código para número, não aplica Title Case ao composto e preserva códigos longos.
Os campos visuais são derivados de leitura, não novos campos humanos de entrada
ou persistência; não modificam classificações, normalizadores ou triggers.

As consultas reutilizam os carregamentos existentes: Vidas já carregam os
Subgrupos em lote; detalhe de Proposta projeta nome/código no mesmo SELECT,
formatando após materializar. Comparação/opções reutilizam entidades já obtidas.
Não são introduzidas consultas por linha ou chamadas extras para o campo visual.

## Preservação canônica, token e auditoria

`CondicoesRegistradas.SubgrupoExibicao` é uma propriedade `init` opcional com
`JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)`. As construções
canônicas `Atual` e `Destino` deixam o campo nulo. Assim, a serialização usada
por SHA-256, diferenças de negócio e auditoria continua sem a nova propriedade,
inclusive com as opções padrão de `JsonSerializer` (PascalCase).

Somente `CompararCondicoesHandler`, após `CompararAsync` calcular token e flags,
produz cópias com `with` preenchendo a apresentação. Não altera as instâncias
canônicas nem introduz campo visual em `CompararAsync` ou `AplicarCondicoesHandler`.
A aplicação continua recalculando o canônico sob as proteções anteriores e
registrando antes/depois sem o campo visual. Alterar apenas código não invalida
comparação nem cria diferenças; mudanças de nome que já participavam do
canônico continuam sujeitas às regras existentes.

## Consumidores e implantação

A matriz aprovada inclui listagem e confirmações de Subgrupos, Vidas, seleção
de Vida na criação de proposta, detalhe e revisão de condições. O formulário
do próprio Subgrupo é exceção e continua separado. Os consumidores React usam
os campos de apresentação da API, sem duplicar a regra de concatenação.

`cadastro.subgrupo`, apresentado em ClienteVinculosSection, pertence a outro
domínio e não tem Código. Permanece somente nome, sem associação inventada com
`seguro.apolice_subgrupo`. Fallbacks frontend para API antiga podem usar nome
bruto; a apresentação completa requer publicar backend antes do frontend.

## Testes e evidências

Baseline: `7597cf86cf35405bf8791797f98f46aac7cfb9f2`, branch
`feat/subgrupo-nome-codigo-exibicao`.

Antes da implementação, 14 casos backend `SubgrupoExibicao_` compilaram e
falharam por ausência das novas propriedades JSON. As regressões frontend
exercitam listas, seletores, confirmações, propostas, três temas e a preservação
dos campos brutos no cadastro.

Além dos testes de contrato e componentes, foram acrescentados:

- `SubgrupoExibicaoFormatterTests`: whitespace, nome ausente, código longo e
  preservação de zeros no formatter; serialização canônica exatamente igual
  ao contrato anterior com opções padrão/Web e cópia visual sem mutação.
- `PropostasSubgrupoExibicaoAuditoriaTests`: aplicação de comparação após alterar
  somente código, em MANTER/MODULO, e comparação estrutural do JSONB auditado
  contra condições canônicas sem propriedade visual.

Validação local do candidato: build backend sem erros/avisos e 910 testes
aprovados, nenhum ignorado; frontend com 1.580 testes aprovados e os seis gates
obrigatórios aprovados (formatação, tipos, lint sem avisos, design system,
testes e build). Auditoria npm incluindo desenvolvimento sem vulnerabilidades.

Testes de componentes parametrizados por tema não substituem homologação
visual autenticada em navegador. Revisão independente, CI remoto e autorização
de merge são etapas distintas; esta documentação não autoriza implantação.
