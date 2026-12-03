# Código do Subgrupo

O cadastro e a edição de Subgrupos da Apólice exigem Código do Subgrupo ao lado
do Nome. O código aceita de 1 a 30 dígitos ASCII, sem sinais, separadores ou
decimais. Zeros à esquerda são removidos ao salvar (`001` equivale a `1`).
O mesmo código pode existir em apólices diferentes, mas não em dois Subgrupos
da mesma Apólice, inclusive inativos. Registros excluídos logicamente liberam
o código. Editar o próprio registro mantendo seu código é permitido.

## Modelagem e contratos

`seguro.apolice_subgrupo.codigo` é varchar(30), nullable para preservar os
registros existentes sem inventar códigos. Novas gravações pelo cadastro exigem
o preenchimento; o legado permanece sem código até ser editado. O índice único
parcial `(apolice_id, codigo)` cobre registros não excluídos e códigos não nulos.
Uma constraint garante dígitos e representação canônica também em SQL direto.
A API valida antes de gravar e traduz colisões concorrentes em erro de negócio.
Código é identificador técnico, preservado pela política de Title Case; nenhuma
coluna humana ou lista de palavras muda, nem é necessário reinstalar triggers.

POST e PUT de Subgrupos passam a exigir `codigo` como string numérica; clientes
da API devem enviar esse campo. Consultas passam a devolver `codigo`, nulo para
legados. UUIDs e rotas permanecem os identificadores públicos dos recursos.
A lista de Subgrupos exibe o código para conferência.

## Implantação e validação

Aplicar a migration de Seguro antes de disponibilizar a nova API/interface.
Não reprocessar evidências históricas ou auditoria. Os testes funcionais cobrem
formato, preenchimento, edição, duplicidade por Apólice e proteção do banco.

Verificação local em 30/11/2026:

- Frontend: typecheck, lint (sem avisos), lint:design-system (zero ocorrências),
  105 arquivos/1.487 testes e build aprovados. O build mantém o aviso de chunk
  acima de 500 kB, sem falha.
- Prettier dos seis arquivos frontend desta entrega aprovado. O format:check
  global falha por 27 arquivos preexistentes sem relação com esta alteração
  (package-lock, autenticação, Vidas, Estipulantes, Propostas, Ramos, HTTP e temas).
  Não houve alteração de ignores/configurações ou formatação fora do escopo.
- Backend: build inicial sem erros/avisos, 37 testes de integração de Subgrupos
  e Catálogos aprovados em PostgreSQL 18.4 efêmero, e 28 testes de arquitetura
  aprovados após posicionar a validação do código em Application. Os 21 testes
  de Subgrupos foram recompilados e repetidos após esse ajuste, todos aprovados.
- Migration criada e exercitada nos contêineres de teste nessa etapa. Aplicada
  posteriormente em `webapolice_teste` na nuvem junto à entrega de configuração
  das coberturas; backup e preservação dos registros no [documento 113](113-configuracao-calculo-coberturas-modulo.md).
  Homologação visual/autenticada dos três temas não
  executada; o formulário reutiliza Input/FormField e tokens existentes, com
  Nome e Código lado a lado a partir de sm e empilhados em telas menores.

A entrega não recebe aprovação integral do gate enquanto as pendências globais
de formatação persistirem.

## Evolução — identificação visual composta

O [documento 115](115-exibicao-subgrupo-nome-codigo.md) descreve a apresentação
`Nome (Código)` nos contratos de leitura e consumidores visuais, preservando
campos brutos separados no cadastro/edição. Nas propostas, nome e código atuais
vêm juntos do vínculo da própria proposta; snapshot histórico é fallback apenas
quando não há vínculo disponível e não é regravado. Campos visuais não integram
o hash, diferenças ou payloads auditados da revisão de condições. Esta evolução
não exige nova migration, dependência ou alteração dos requests. Os resultados
de validação acima são históricos; a validação desta evolução cabe a Kratos,
sem build/testes executados pelo especialista nesta etapa.
