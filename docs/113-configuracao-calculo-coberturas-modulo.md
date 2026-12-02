# Configuração de cálculo das Coberturas do Módulo

Escopo aprovado em 30/11/2026: preparar as condições do pacote no Módulo da
Apólice. Não calcular propostas, alterar snapshots ou modificar faturamento.
Complementa o documento 22, preservando os prêmios monetários existentes.

## Regras e modelagem

O Plano contextual recebe `tipo_taxa` (GLOBAL/COBERTURA, nullable no legado) e
`revisao_calculo` técnico. Cada associação `apolice_modulo_cobertura` recebe
`basica_calculo`, `tipo_capital` (BASICA/PERCENTUAL/FIXO), capital mínimo,
máximo, passo, percentual da básica, capital fixo e sorteios por mês opcionais.
As taxas por idade e as opções explícitas de capital são tabelas relacionais
filhas da associação: `apolice_modulo_cobertura_faixa` e
`apolice_modulo_cobertura_capital`. Nenhuma informação é armazenada em JSON.
Todos os novos campos são técnicos; Nome continua no cadastro compartilhado.
As classificações humanas C#/TypeScript/SQL não mudam e não há novos triggers
de Title Case. A evidência de auditoria existente não é reprocessada.

Uma configuração completa exige exatamente uma básica ativa no Módulo. O índice
único parcial impede duas básicas ativas mesmo via SQL. A básica define mínimo,
máximo e passo positivos, com valores monetários de até 2 casas e compatíveis
com os limites. Opções explícitas de capital são únicas, estão no intervalo e
respeitam o passo. Sem opções explícitas, a venda futura usará o intervalo e o
passo, sem materializar uma lista potencialmente enorme.

Complementares escolhem percentual positivo da básica (até 4 casas) ou capital
fixo positivo. Capital e precificação são independentes. Em GLOBAL, somente a
básica recebe taxas do pacote; em COBERTURA, cada cobertura recebe suas taxas.
Cada faixa usa idades inteiras inclusivas entre 0 e 120 e taxa por mil não
negativa com até 8 casas. Aceita faixa de uma única idade e lacunas; recusa
sobreposição. Uma lacuna não significa taxa zero. O cálculo da proposta e a
data de referência da idade serão implementados na etapa seguinte.

Sorteios mensais são opcionais e inteiros positivos quando informados;
não são inferidos pelo nome da Cobertura. Não há cadastro de cônjuge nesta
etapa: os prêmios antigos são preservados, e as novas faixas referem-se ao
segurado titular. Assistências podem usar capital fixo, sem inferir sua cobrança.

## Operação e contratos

A configuração é salva atomicamente por Módulo, exigindo todos os vínculos
ativos configurados e uma básica. A tela permite montar os cartões antes de
salvar o conjunto. A troca de básica exige ajustar as regras dependentes no
mesmo formulário. Vínculos legados não recebem básica ou taxa presumida.
Ao adicionar/remover/inativar vínculos, a configuração pode voltar a pendente;
o estado de prontidão é calculado sobre os vínculos atuais, sem bloquear o
cadastro progressivo nem alterar propostas existentes.
Uma básica com complementares percentuais ativas não pode ser excluída ou
inativada antes de trocar a básica ou ajustar as dependentes.

GET/PUT `.../plano/calculo` consultam/salvam as regras. O PUT exige a revisão
retornada pelo GET e os UUIDs dos vínculos atuais; serializa pela Apólice e pelo
Módulo na mesma transação auditada. Valores decimais novos trafegam como strings
canônicas, sem perder centavos por conversão em JavaScript. Permissões existentes:
`apolices.visualizar` e `apolices.modulos.alterar`. Nenhuma permissão é concedida.

Modelo e importação de faixas usam `.xlsx`, sem nova dependência. Importar apenas
preenche o formulário; a gravação continua explícita. O modelo tem colunas
Idade De, Idade Até e Taxa Por Mil. A API valida contexto, tamanho, conteúdo,
faixas e precisão, recusando fórmulas e sobreposições. Não envia arquivos para
serviços externos. Os limites de arquivos/linhas protegem leitura e memória.

## Validação e implantação

Implementação: `CalculoModuloEditor.tsx`, API e schema próprios no frontend;
`CalculoModuloDados`, `ValidacaoCalculoModulo`, repositório parcial e rotas no
controlador existente no backend; entidades/configurações EF, migrations e
testes de interface, validação, planilha e autorização. A escolha contextual da
básica é exibida no editor; o atributo legado do catálogo não é apresentado como
se fosse a básica deste Módulo. Nenhuma dependência foi adicionada.

Checks executados em 30/11/2026:

| Verificação | Resultado |
| --- | --- |
| typecheck | Aprovado |
| lint | Aprovado, sem avisos |
| lint:design-system | Aprovado, zero ocorrências |
| test:run -- --maxWorkers=2 | 1.499 testes aprovados em 106 arquivos |
| Testes direcionados de capital e taxas/Plano | 22 aprovados |
| build frontend | Aprovado; avisos preexistentes de tamanho de chunk e tempo de plugins |
| Prettier dos cinco arquivos frontend desta etapa | Aprovado |
| format:check global | Recusado: 27 arquivos preexistentes fora do escopo, os mesmos do documento 112 |
| Build API | Aprovado sem erros/avisos |
| Validação de regras e XLSX | 19 testes aprovados |
| Autenticação de catálogos/novas rotas | 16 testes aprovados |
| Arquitetura | 28 testes aprovados |

A primeira execução irrestrita do frontend sofreu timeouts sob carga e foi
interrompida. A suíte completa foi repetida limitando concorrência a dois workers,
sem alterar timeouts, regras ou configuração dos checks, e passou integralmente.

Os quatro cenários novos do repositório em `CalculoModuloTests` foram impedidos
na preparação pela indisponibilidade do Docker; não foram aprovados. O usuário
orientou explicitamente usar backend/frontend locais com o banco na nuvem.
A tentativa de Docker foi encerrada e não foi executada suíte com criação/limpeza
de bancos contra a base compartilhada.

## Aplicação na nuvem e execução local

Destino conferido: **webapolice_teste**, PostgreSQL 17.11, mesma conexão do backend
local. Backup custom do Seguro com catálogo conferido: 171.262 bytes, SHA-256
`28014EAB41190EB35EA27497AAF3183C2B802550888DAAE41B14F109BDB9313E`.
Evidências e backup permanecem ignorados pelo Git em
`scratch/calculo-modulo-20261130/`; não contêm material a ser publicado.

Aplicadas `20261130180622_AdicionarCodigoSubgrupo` (etapa anterior),
`20261130223532_ConfigurarCalculoCoberturasModulo` e
`20261130230240_PermitirQuantidadePositivaSorteios`. A última retira o limite
arbitrário de 31 sorteios; o campo aceita inteiros positivos dentro do tipo int.

As duas primeiras foram reunidas em uma transação com guarda de banco/baseline,
lock timeout de 10 s e statement timeout de 120 s. Assinaturas anteriores e
posteriores confirmaram **30 tabelas e 106 registros preservados**, excluindo
apenas as novas colunas técnicas e as entradas esperadas no histórico EF.
O ajuste de sorteios também conferiu os registros integralmente antes/depois.
Nenhum código de Subgrupo, básica, capital ou taxa foi presumido no legado.

Uma verificação SQL na mesma base conferiu capital percentual/fixo, taxas por
idade, sorteios positivos, bloqueio de duas básicas e bloqueio de faixa invertida.
Usou identificadores explícitos temporários, sem consumir sequências, em uma
transação terminada por **ROLLBACK**. Nova consulta confirmou zero registros
temporários remanescentes. Isso valida as constraints, sem substituir o teste
autenticado do repositório pelo fluxo da aplicação.

Frontend disponível em `http://127.0.0.1:5173` e backend em
`http://127.0.0.1:5007`, usando a configuração local existente. Frontend e saúde da
API retornaram HTTP 200, com PostgreSQL Healthy; a nova rota de cálculo retornou
401 sem token. O componente atualizado foi conferido no código servido pelo Vite.
Logs e PID do processo estão no mesmo diretório
de evidências. Produção, permissões e provedor de identidade não foram alterados.

Os testes DOM abrangem os temas claro, escuro e sistema, edição, falha de gravação,
cancelamento pendente, descarte de resposta antiga e importação sem gravação
automática. A homologação visual autenticada e responsiva permanece pendente:
o inventário não encontrou navegador conectado e informou indisponibilidade do
host de acesso. Não há aprovação integral do gate enquanto persistirem as
pendências globais de formatação e a conferência autenticada.
