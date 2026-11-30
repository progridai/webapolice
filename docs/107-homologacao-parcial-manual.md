# Homologação Parcial do Manual e Correções de Cadastros

Execuções em 25/11/2026. Registro consolidado em 26/11/2026, antes do commit solicitado pelo responsável. Continuidade do [roteiro 105](105-roteiro-homologacao-antes-manual.md) e do [índice funcional 106](106-indice-funcional-atual.md).

## Ambiente e Alcance

A conexão de navegador foi estabelecida por Playwright MCP no Codex do VS Code. O responsável realizou o login na interface. O frontend local foi acessado em `http://127.0.0.1:5173/`; a API foi conferida em `Development`, com banco `webapolice_teste`. Foram utilizados cadastros fictícios identificados como Homologação Manual, preservando os dados existentes e a Auditoria.

A homologação está em andamento. Este registro não aprova todos os cenários H01–H15 nem transforma o manual em uma edição final homologada.

## Correções Encontradas e Aplicadas

### Datas Civis do Estipulante

Ao cadastrar início em 01/01/2026 e fim em 31/12/2027, os detalhes mostraram 31/12/2025 e 30/12/2027. A resposta da API preservava `2026-01-01` e `2027-12-31`; a divergência estava na conversão local de `new Date(...).toLocaleDateString(...)` em um fuso negativo.

A tela passou a reutilizar `formatarDataOuVazio`. O teste de regressão reproduziu a falha no fuso `America/Sao_Paulo` antes da correção e passou depois. As datas corretas foram conferidas novamente no navegador. Não houve transformação de datas gravadas ou reprocessamento do histórico.

### Grupo nas Consultas de Estipulantes

A coluna Grupo ainda aparecia na listagem, embora o campo já tivesse sido retirado dos formulários e detalhes. Foram removidas a coluna desktop e a apresentação móvel. Os contratos necessários à preservação dos vínculos históricos foram mantidos. Testes nos três temas verificam que o registro continua apresentado sem expor o Grupo.

### Busca de Seguradora pelo Nome

Buscar `icatu` não retornava o cadastro `Icatu`, embora ele aparecesse na consulta sem filtro. A consulta comparava a busca em minúsculas com uma chave de nome que pode estar em maiúsculas. A comparação passou a considerar a caixa de forma consistente e também o nome cadastrado, inclusive quando a chave normalizada estiver ausente.

Oito testes em PostgreSQL efêmero cobrem diferentes caixas, acento, chave ausente, código, SUSEP, documento, situação, exclusão, paginação e preservação da chave original. Após a ativação local da API corrigida, a pesquisa pela interface retornou HTTP 200 e um resultado para `icatu`. Não foram alteradas chaves normalizadas, classificação de campos humanos, tabelas ou migrations.

## Evidências Obtidas

| Área | Conferência executada | Alcance restante |
| --- | --- | --- |
| Início e menu | Temas claro, escuro e sistema em desktop; abertura/cancelamento da personalização; menu móvel em 390 × 844 abre, navega para Ramos e fecha sem transbordamento horizontal | Persistência de novas preferências e comparação com Perfil restrito |
| Ramos | Visualizar abre o registro correto, exibe dados e ações e permite voltar; conferência nos três temas | Acesso restrito e demais combinações de dispositivo |
| Estipulantes | Criação fictícia com Seguradora; nome padronizado; remoção salva e confirmada; troca de Seguradora salva e confirmada; datas corretas após a correção | Busca corrigida no seletor após a ativação e cenário com Perfil sem consulta |
| Clientes | Criação de Cliente fictícia, nome padronizado e nascimento apresentado corretamente; salvamento do vínculo com matrícula | Reabrir e conferir a matrícula após a recarga; investigar a observação preenchida que não apareceu nos detalhes |
| Apólices | Criação de Apólice fictícia, abertura dos detalhes e acesso à aba Módulos | Vincular Módulo, preparar Plano/Coberturas e Vida e executar Propostas/financeiro |
| Falha e nova tentativa | Uma falha de conexão foi exibida nos detalhes do Estipulante; Tentar novamente recuperou o cadastro e mostrou a Seguradora salva | Falhas controladas e concorrência dos demais fluxos |
| Manual HTML | Visualização desktop e móvel; busca por MATRÍCULA sem acento/caixa encontrou 17 seções; link levou à seção e recebeu foco; menu móvel abriu e fechou após navegar; sem transbordamento horizontal nas larguras conferidas | Impressão paginada e tecnologia assistiva |

As capturas publicadas no manual apresentam o Ramo e o Estipulante fictício. Imagens de trabalho e snapshots completos permanecem em `scratch/`, fora do versionamento. A geração HTML foi ajustada para renderizar links dentro de negrito e figuras com legenda e texto alternativo.

## Verificações Automatizadas

- Os seis checks obrigatórios do frontend passaram: formatação, tipos, lint sem erros/avisos, scanner sem ocorrências, 1.468 testes em 104 arquivos e build. Foi mantido o aviso preexistente de chunk acima de 500 kB.
- O conjunto direcionado de Estipulantes passou com 17 testes no fuso de São Paulo, incluindo regressão de datas e consultas sem Grupo nos três temas.
- Backend compilado com zero erros e avisos; 837 testes passaram: 6 Auditoria Unit, 2 Auditoria Integration, 73 Cadastro, 28 Arquitetura, 173 API e 555 Integration, sem testes ignorados.
- A primeira execução completa do backend encontrou restrições do sandbox para Docker e Event Log. A execução seguinte, com o acesso necessário, passou sem desativar verificações. A correção de tipos de uma propriedade indevida no novo teste móvel também precedeu a aprovação final dos checks.

Os resultados acima correspondem ao código conferido em 25/11/2026; as alterações posteriores até este registro foram documentais. Novas alterações de produto exigem novamente as verificações pertinentes.

## Ativação Local e Ponto de Retomada

A API corrigida foi publicada em `bin/ExecucaoHomologacao-20261125`, validada na porta 5008 e ativada na 5007. Os hashes de `appsettings.json` e `appsettings.Development.json` permaneceram iguais aos da publicação anterior. A saúde respondeu HTTP 200/Healthy e a instância temporária foi encerrada. Não houve implantação em produção.

A última tentativa de abrir Vincular Módulo não foi executada: a revisão automática atingiu o limite de uso, sem concluir a avaliação. Na retomada de 26/11, o navegador estava disponível, mas a sessão havia expirado; foi aberta a tela de login para o responsável. Antes de continuar, foi solicitado commit e push das alterações pendentes.

Retomar na Apólice fictícia, aba Módulos, depois do login. A rotina ainda não gerou Propostas, parcelas ou baixas fictícias nesta homologação. Os cenários financeiros e de transição continuam pendentes, assim como a conferência com Perfil restrito.

## Continuidade — 26/11/2026

Após o commit `eb52db5` e seu push na branch `feat/manual-usuario-e-ajustes-cadastros`, o responsável restabeleceu o login. Na Apólice fictícia, foi vinculado o cadastro existente `modolo 1`, sem alterar seu nome global, com vigência de 01/01/2026 a 31/12/2027. **Salvar vínculo e continuar** manteve o vínculo e abriu a configuração. Foi criado `Plano Homologação Manual 2611`, Ramo textual `AP`, Paga Sim, com a Cobertura existente Morte Acidental, prêmio titular R$ 10,00 e cônjuge R$ 0,00. A tabela apresentou os valores e a situação Ativo; Concluir fechou a edição. Essa configuração pertence somente ao contexto fictício da Apólice.

A investigação de Clientes identificou que `ConsultarClienteResult` e sua projeção não devolviam a observação já persistida. Foi acrescentada a propriedade opcional e a leitura de `Cliente.Observacao`, sem usar a observação da Pessoa compartilhada como substituta. O teste de regressão em PostgreSQL reproduziu o retorno nulo antes da correção. Na preparação do teste, foram corrigidos o acesso via porta pública do módulo e o ciclo de vida do contexto da fixture, sem ampliar a visibilidade da implementação. O alcance e o contrato estão documentados no [19](19-modulo-clientes-detalhes.md).

A suíte completa do backend passou com **839 testes**, sem falhas ou ignorados: 6 Auditoria Unit, 2 Auditoria Integration, 73 Cadastro, 28 Arquitetura, 173 API e 557 Integration. Nenhum arquivo do frontend foi alterado nesta continuidade. A publicação `ExecucaoHomologacao-20261126` preservou os hashes das configurações anteriores, respondeu Healthy na porta de validação e foi ativada localmente na 5007. A instância temporária foi encerrada; não houve implantação em produção ou migration. A tentativa inicial de saúde em `/health` recebeu 401; a rota correta `/api/health` respondeu Healthy.

No navegador, os detalhes da Cliente fictícia passaram a exibir **Pessoa Fictícia para Homologação do Manual.**, e a edição carregou exatamente a mesma observação. O formulário foi cancelado sem alterações. O vínculo **MANUAL-2511** e o Estipulante fictício também foram confirmados após a recarga. Ao reabrir Plano e Coberturas, os prêmios e a configuração permaneceram gravados. Esses resultados encerram as pendências específicas de observação e matrícula listadas acima; permanecem os demais cenários do roteiro.

### Inclusão de Vida e Datas da Vigência

A Cliente fictícia foi encontrada pelo nome e incluída como Vida usando a matrícula existente `MANUAL-2511`, o Módulo vinculado e o período de 01/01/2026 a 31/12/2027. O POST retornou 201; a consulta seguinte retornou a participação `dd145d3e-cf8f-445e-a95a-523a7c40dbc0` com os mesmos UUIDs, matrícula e datas civis.

A tabela inicialmente apresentou 31/12/2025 até 30/12/2027, embora a resposta da API mantivesse `2026-01-01` e `2027-12-31`. `VidasTab` passou a reutilizar `formatarDataOuVazio`, mantendo o traço para os limites ausentes. Três regressões nos temas claro/escuro/sistema, executadas em `America/Sao_Paulo`, falharam antes da correção; após o ajuste, os 31 testes da aba passaram. A primeira aplicação do formatador alterava o texto de ausência para Não informado; o teste detectou a diferença e o traço original foi preservado. A conferência no navegador mostrou **01/01/2026 até 31/12/2027**. Não foram alterados payloads, datas persistidas ou classificações de texto.

Após essa alteração, os seis checks completos do frontend passaram novamente: formatação, tipos, lint sem erros/avisos, scanner sem ocorrências, **1.471 testes em 104 arquivos** no fuso de São Paulo e build. O aviso preexistente de chunk acima de 500 kB permaneceu, sem flexibilização de configurações.

### Pré Proposta Fictícia

**Criar pré proposta**, na linha da Vida, abriu a identificação correta sem repetir a seleção de Cliente/matrícula. A criação abriu o detalhe como Pré Proposta, versão 1, Sem vigência e sem condições financeiras ou parcelas; o Plano, a Cobertura e os prêmios foram copiados corretamente do Módulo. A exclusão da participação ficou indisponível após a existência da Proposta.

Em **Editar pré proposta**, foi informada contratação de cônjuge Não, observação fictícia e o beneficiário fictício `Bruno Homologação Manual 2611`, parentesco Filho, participação 100%. **Salvar pré proposta** apresentou confirmação de preenchimento salvo sem ativar a Proposta. Confirmação, revisão de condições, vigência e financeiro continuam como próximas etapas de conferência.

A Proposta criada é `d5309629-adfa-4ae5-8d5f-2cd346f012e4`. Ao reabri-la pela consulta da Vida, observação, contratação de cônjuge e beneficiário com 100% permaneceram gravados. A primeira abertura da simulação excedeu o tempo de resposta; **Tentar novamente** recuperou a consulta e informou corretamente que faltava Ramo ativo na mesma Apólice. Foi vinculado AP ao contexto fictício, com número técnico `MANUAL-AP-2611` e IOF de teste 0%, sem alterar o cadastro global. A consulta mostrou esses valores. A simulação passou a oferecer esse vínculo explicitamente, e **Calcular simulação** apresentou revisão 1, titular R$ 10,00, cônjuge considerado R$ 0,00 e IOF 0%. As condições financeiras persistidas continuaram Não informado e a Proposta permaneceu Sem vigência. O percentual é apenas um dado fictício de homologação, sem orientação tributária para operação real.

Ponto atual: detalhes dessa Pré Proposta pela Vida, com preenchimento e simulação conferidos. Próximas conferências: confirmação/ativação e parcelas, versões/agendamentos/cancelamento/reinclusão, Perfil restrito e acabamento visual/impressão do manual. A homologação integral permanece em andamento.

### Confirmação, Ativação e Ciclo Mensal — 26/11/2026

Na conferência da Proposta fictícia foram informados início em 26/11/2026, competência 202611, vencimento 30/11/2026 e o Ramo AP contextual com IOF fictício 0%. A composição apresentou líquido R$ 10,00, IOF R$ 0,00 e total mensal R$ 10,00. A primeira confirmação excedeu o tempo de resposta; o servidor registrou cancelamento HTTP 499. Antes de repetir, a Proposta foi reaberta e permaneceu Pré Proposta/Sem vigência, sem condições financeiras gravadas. Nova conferência e confirmação retornaram 200, situação Confirmada e Vigente desde 26/11/2026. O histórico apresentou uma única parcela nativa de novembro, número 1, total R$ 10,00 e vencimento 30/11/2026.

Na aba Parcelas, a conferência de novembro identificou a parcela inicial como **Já gerada**. A geração do lote manteve apenas essa parcela, sem duplicar a mensalidade. O fechamento retornou 200 e preservou R$ 10,00 em aberto. A conferência de dezembro separou **R$ 10,00 de nova mensalidade**, **R$ 10,00 de saldo anterior** e **R$ 20,00 acumulados**.

A primeira tentativa de gerar dezembro não foi executada porque a revisão automática atingiu o limite de uso, sem avaliar a ação. Após nova solicitação de continuidade, a geração foi executada e retornou 200. Os detalhes mostraram duas parcelas independentes de R$ 10,00: novembro vencendo em 30/11 e dezembro em 30/12; a dívida anterior não foi incorporada ao valor da nova parcela.

Foi registrada uma baixa integral **somente de teste**, na parcela 1 (`92889a84-278f-4081-aa68-265f53678a0a`), com data 26/11/2026. A API retornou 200. A conferência de dezembro passou a apresentar saldo anterior R$ 0,00 e acumulado R$ 10,00, mantendo apenas a parcela 2 aberta. A baixa não reabriu novembro. Não houve movimentação bancária, pagamento real ou alteração em cadastros externos.

Essas execuções confirmam o caminho principal de H09, H11 e H12 no contexto fictício; não aprovam automaticamente variações de temas, concorrência e perfis restritos. Não houve mudança de código nesta etapa. Próximas verificações: persistência após nova consulta, versões/agendamentos/cancelamento/reinclusão e os demais itens visuais/de acesso ainda pendentes.

### Nova Versão, Início Futuro e Cancelamento do Agendamento

A nova consulta de novembro manteve a competência Fechada e apresentou acumulado R$ 0,00 após a baixa. A consulta das Propostas teve outro timeout; Tentar novamente recuperou a listagem. Foi criada a versão 2 fictícia, `fe6490d3-cec2-42f1-8a30-0af169d71358`, sem vigência e com histórico de Preparação de Nova Versão acessível. O formulário iniciou sem beneficiários; foi informado novamente o beneficiário fictício com participação de 100%, e o preenchimento foi salvo. O carregamento financeiro também teve timeout e foi recuperado pela nova tentativa, sem modificar limites de tempo ou validações.

A versão 2 foi conferida e confirmada para 01/12/2026, competência 202612 e vencimento 30/12, preservando a referência original do calendário de vencimentos. O resultado apresentou **Confirmada / Agendada**, com a orientação de que a anterior permanece vigente até a ativação. Em **Cancelar agendamento**, foi informada a justificativa `Cancelamento fictício do agendamento para homologação do manual.`. A ação retornou 200; a versão ficou **Cancelada / Cancelada sem vigência**, e o histórico preservou a preparação, a substituição agendada e a justificativa em Title Case.

**Consultar proposta anterior** reabriu a versão 1 como **Confirmada / Vigente**, iniciada em 26/11, sem data de substituição. O histórico financeiro manteve exatamente duas parcelas nativas da versão 1, novembro e dezembro, com R$ 10,00 cada. Não houve ativação ou parcela da versão 2. Esses resultados cobrem preparação de versão, agendamento e seu cancelamento no caminho principal de H10; não cobrem ainda reagendamento, efetivação do job, cancelamento de uma vigência ativa ou reinclusão.

Ponto de retomada: consulta da versão 1 vigente, com histórico financeiro aberto. Dezembro permanece gerado e aberto, com parcela 2 não paga. Novembro está fechado e sua parcela 1 recebeu baixa fictícia. Continuam pendentes os demais cenários de transição, Perfil restrito, comparação visual completa nos temas/dispositivos e impressão/acessibilidade do manual. Os timeouts recorrentes precisam de investigação de desempenho antes da homologação final; a recuperação por nova tentativa não comprova estabilidade do ambiente.

### Pedido de Cancelamento, Encerramento e Reinclusão — 26/11/2026

O responsável determinou preservar todos os registros gerados para teste, para sua validação e uso posterior. Não executar limpeza dos cadastros, propostas, versões, parcelas, baixas ou históricos desta homologação.

Na versão 1 fictícia, foi solicitado cancelamento para 28/11/2026. O resultado manteve a proposta vigente, exibiu a data como primeiro dia sem vigência e bloqueou novas versões. **Alterar pedido de cancelamento** aceitou 29/11 com justificativa; **Retirar pedido de cancelamento** preservou o histórico e devolveu a situação Vigente, sem pedido ativo. Cada ação utilizou justificativa fictícia própria.

Em seguida foi solicitado encerramento imediato em 26/11/2026, data igual ao início e permitida pela regra documentada. A versão 1 ficou Cancelada/Vigência cancelada, com fim exclusivo 26/11 e histórico preservado. A versão 2 anteriormente cancelada não foi reativada.

**Preparar reinclusão**, com escolha explícita **Proposta anterior — preservar condições e ajustes**, criou a versão 3 sem vigência. Foram preservados o Plano, a Cobertura, os prêmios de R$ 10,00/R$ 0,00 e o beneficiário nativo com participação de 100% para revisão. A tela informou que a origem continua cancelada e que o novo início não pode anteceder 26/11.

A conferência para início 26/11 e competência 202611 foi bloqueada porque novembro já pertence a um ciclo fechado. A mensagem exigiu competência posterior ao último fechamento; a tentativa não confirmou a proposta. Mantido o início em 26/11, a competência 202612 e o vencimento 30/12 foram aceitos, preservando o calendário original. A confirmação apresentou **Reinclusão confirmada e vigente**, versão 3, com a origem cancelada. O histórico financeiro continuou com exatamente duas parcelas nativas da versão 1, R$ 10,00 cada, sem gerar outra parcela de dezembro.

Não houve alteração de código nesta etapa. Foi acrescentada ao capítulo financeiro do manual a orientação sobre competência inicial após fechamento. Esses resultados ampliam o caminho principal de H10; continuam pendentes reagendamento de início, execução futura do processador, reinclusão usando as condições atuais do Módulo, descarte e as variações visuais/de acesso. Todos os dados fictícios e sua auditoria foram mantidos.

A versão 3 é `91849fcf-ec82-4ef0-a924-f8f98e6a2afd`; criação retornou 201 e confirmação 200. A consulta da origem após a ativação da reinclusão confirmou a versão 1 ainda Cancelada, sem a ação de nova reinclusão enquanto a sucessora está vigente. Os três endpoints de pedido futuro/alteração/retirada e o encerramento imediato retornaram 200. O manual foi regenerado com 10 capítulos, 113 IDs e 187 links verificados; `git diff --check` passou. Esta rodada alterou somente documentação, sem exigir repetição dos checks do código já aprovado. Retomar a partir da versão 3 vigente; a preservação de todos os dados de teste permanece obrigatória.

### Descarte e Impressão do Manual — 26/11/2026

A partir da versão 3 foi criada a preparação fictícia de versão 4, sem preencher beneficiários ou confirmar vigência. **Descartar pré proposta**, com justificativa própria de homologação, apresentou **Descartada / Pré proposta descartada**, data de descarte 26/11 e confirmação de preservação dos dados e histórico. **Consultar proposta anterior** reabriu a versão 3 **Confirmada / Vigente**. Descartar é uma transição de situação; não foi executada limpeza ou exclusão dos registros de teste.

A impressão A4 do HTML foi conferida em PDF temporário, gerado pelo Chromium. A primeira saída tinha 52 páginas, incluindo páginas com poucas linhas e legenda separada da imagem. O CSS exclusivo de impressão passou a ajustar espaçamentos, escala das figuras, união de figura/legenda, margens A4, controle de linhas órfãs e numeração de páginas. A saída revisada tem **39 páginas**, todas com rodapé numerado, nenhuma página vazia e nenhum bloco de texto fora dos limites da página. As 39 páginas foram renderizadas por MuPDF e inspecionadas em folhas de contato. O PDF é uma evidência temporária de QA em `scratch/`; a versão distribuída continua sendo o HTML gerado.

Poppler não estava disponível; foram instalados MuPDF e pypdf somente em `scratch/ferramentas-pdf`, sem alterar dependências do aplicativo. A primeira leitura do resumo encontrou limitação de encoding do terminal, corrigida na execução usando UTF-8. A skill de PDF orientou a revisão visual. Não houve alteração de telas do produto nesta rodada.

No navegador do manual: o primeiro Tab selecionou **Ir para o conteúdo**, Enter transferiu foco ao elemento principal, os controles inspecionados possuíam nome acessível, nenhum link estava sem nome e as três imagens carregaram com texto alternativo. A largura 390 × 844 não apresentou transbordamento horizontal. Essa conferência não substitui avaliação com leitor de tela. A captura longa do formulário de Estipulante ainda precisa ser substituída para eliminar a sobreposição do cabeçalho já existente na imagem original.

Permanecem pendentes reagendamento de início, efetivação futura pelo processador, reinclusão com condições atuais do Módulo, revisão de condições, Perfil restrito, cobertura visual completa de temas/dispositivos e investigação dos timeouts. O manual permanece edição em homologação; não foi declarado integralmente aprovado.

### Revisão de Condições e Preparação do Reagendamento

O responsável informou não possuir conta restrita e decidiu deixar essa conferência pendente. Não foi criada conta nem alterada permissão para contornar H15.

A partir da versão 3 vigente foi criada a versão 5 fictícia (`71a1c7ae-f06a-420e-8003-3f1886beab2d`). **Revisar condições** carregou o Módulo contextual e Sem Subgrupo. A comparação apresentou Módulo/Subgrupo/Plano mantidos, nenhuma Cobertura incluída/removida e prêmios R$ 10,00/R$ 0,00. Foi escolhido explicitamente **Usar prêmios atuais do Módulo** e informada justificativa fictícia. A aplicação retornou 200 e apresentou Condições revisadas, preservando os vínculos da Vida; a versão continuou Pré Proposta/Sem vigência. Este ensaio não cobre troca para outro Módulo ou diferenças de Coberturas.

O beneficiário fictício foi informado novamente na versão 5, com participação de 100%; o preenchimento retornou 200. Foi conferido início futuro 01/12/2026, competência 202612, vencimento 30/12 e IOF fictício 0%. A conferência financeira retornou 200. A confirmação da versão 5 **ainda não foi executada**, e o reagendamento continua pendente.

Na retomada, o navegador estava no logout do Keycloak com HTTP 400 e **Invalid redirect uri**, após falha de renovação do token também com HTTP 400. O endereço local foi reaberto e foi solicitado novo login ao responsável. O cliente declara redirecionamentos pós saída em `infrastructure/keycloak`, mas a configuração efetiva do provedor externo não foi consultada nem alterada; não foi atribuída causa conclusiva à divergência.

O diagnóstico somente leitura do log da API encontrou variação relevante de duração: opções da revisão aproximadamente 23,5 s, comparação 9,6 s, aplicação 6,9 s e conferência financeira da versão 5 14 s. Esses dados confirmam lentidão observada, sem identificar isoladamente a causa. Não foram aumentados timeouts nem desativadas validações. Retomar após login consultando o estado da versão 5 antes de confirmar, preservando todas as versões e dados de teste.

### Reagendamento e Reconferência Financeira — 26/11/2026

Após o responsável realizar o login, a consulta confirmou a versão 5 ainda Pré Proposta/Sem vigência, com beneficiário fictício em 100% e revisão de condições preservada. Foi feita nova conferência e confirmação para 01/12/2026, competência 202612, vencimento 30/12 e IOF fictício 0%. A tela apresentou Confirmada/Agendada e total mensal R$ 10,00.

**Reagendar início** aceitou 02/12/2026 com a justificativa fictícia `Reagendamento fictício para homologação do manual.`. O resultado apresentou Início reagendado e manteve Confirmada/Agendada. O histórico preservou as duas datas e a justificativa padronizada, além da preparação, revisão de condições e substituição agendada anteriores.

Em **Conferir financeiro novamente**, o financeiro registrado informou explicitamente que precisava de nova conferência. A data de início estava desabilitada e já refletia 02/12; competência 202612, vencimento 30/12 e Ramo contextual foram mantidos. A tentativa de preencher a data desabilitada foi interrompida pela automação sem alterar o campo; após inspecionar os controles, a conferência prosseguiu pelos comandos habilitados. **Conferir primeira parcela** e **Salvar financeiro conferido** apresentaram Financeiro conferido, com líquido/total R$ 10,00 e IOF R$ 0,00. Não houve mudança de regras, limites de tempo ou código do produto nesta rodada.

O histórico financeiro apresentou exatamente duas parcelas nativas da versão 1: novembro e dezembro, R$ 10,00 cada, com vencimentos 30/11 e 30/12. Não foi criada parcela da versão 5 pelo reagendamento ou pela reconferência. **Consultar proposta anterior** reabriu a versão 3 Confirmada/Vigente desde 26/11, sem fim de vigência nem substituição registrada. Seu histórico também mostrou o reagendamento da sucessora.

O capítulo de Propostas recebeu passos explícitos para reagendar e salvar a nova conferência financeira. A versão 5 permanece agendada para 02/12/2026; sua ativação futura pelo processador não foi executada ou antecipada. Todos os dados de teste foram preservados. H15 continua pendente por decisão do responsável; também permanecem as variações de condições/reinclusão ainda não ensaiadas, acabamento visual, acessibilidade completa e investigação de lentidão/retorno de sessão. O manual continua em homologação.

### Captura do Formulário e Controles Nativos nos Temas — 26/11/2026

A captura `imagens/estipulante-cadastro.png` foi substituída por uma captura real do formulário do Estipulante fictício existente, em tema claro e viewport alto o suficiente para conter o formulário. A imagem de 848 × 1334 apresenta identificação, Seguradora Icatu, observações, endereço, contatos, vigência e comandos, sem a sobreposição do cabeçalho da captura anterior. Foi inspecionada após a gravação e seu carregamento no HTML foi confirmado. O formulário foi fechado por **Cancelar**, sem salvar ou excluir registros.

O formulário foi conferido em desktop 1440 px e celular 390 × 844, nos temas Claro, Escuro e Sistema. Não houve transbordamento horizontal nas combinações medidas. O modo Sistema foi exercitado com preferências clara e escura emuladas; os modos explícitos também foram exercitados com preferência oposta do navegador. A inspeção encontrou o ícone nativo do calendário preto sobre fundo escuro: os campos herdavam cores semânticas corretas, mas `color-scheme` permanecia `normal`.

Os seletores existentes de tema em `temas.css` passaram a declarar `color-scheme: light` e `color-scheme: dark`. A documentação do design system foi atualizada. A conferência real posterior mostrou ícone claro no fundo escuro, datas inalteradas e esquema efetivo coerente nas oito combinações de largura/tema/preferência. Não foram introduzidos filtros, cores locais, componentes, dependências, campos ou transformações de dados. As capturas de evidência ficam em `scratch/`; somente a imagem destinada ao manual é versionada. Essa revisão cobre este formulário, sem declarar aprovadas todas as telas, contraste integral ou tecnologia assistiva.

Os seis checks obrigatórios do frontend foram executados: formatação, tipos, lint sem erros/avisos, scanner sem ocorrências, 1.471 testes e build aprovados. O build manteve o aviso preexistente do chunk de 507,79 kB. O lançador inicial do PowerShell usou tratamento terminante de stderr e sinalizou esse aviso como erro, embora o Vite tivesse concluído; a execução separada confirmou código de saída zero, sem suprimir o aviso nem alterar configurações. Uma tentativa auxiliar de listar processos por CIM recebeu Acesso negado e não foi necessária para a conclusão. Os logs permanecem em `scratch/homologacao-20261125/frontend-temas-20261126.log` e `frontend-temas-build-20261126.log`.

A geração do manual verificou 10 capítulos, 113 IDs e 187 links, e `git diff --check` passou. Permanecem a nova revisão da paginação após a mudança de imagem/texto, demais telas e cenários funcionais, tecnologia assistiva, investigação de desempenho e retorno de sessão. O teste com conta restrita permanece adiado conforme a decisão do responsável. Nenhum dado de teste foi excluído e nenhuma ativação futura foi antecipada.

### Revalidação de Impressão e Recuperação de Consultas — 26/11/2026

O HTML atual, com a imagem nova e os passos ampliados de reagendamento, foi impresso novamente em A4. A primeira captura de automação herdou mídia de tela emulada e produziu 60 páginas com elementos de navegação visíveis; esse resultado foi rejeitado. A captura foi repetida com mídia `print` explícita, sem alterar o CSS do manual, e produziu **39 páginas**. Todas foram renderizadas por MuPDF e inspecionadas em cinco folhas de contato; a página 24, com os passos do reagendamento, também foi inspecionada individualmente. Não houve página vazia ou bloco de texto fora da página; as figuras mantiveram suas legendas e os rodapés mostraram numeração. A imagem nova de Estipulantes foi conferida na página 12. Essa evidência substitui a pendência de revisar novamente a paginação após as últimas alterações.

Na listagem de Clientes, com o filtro fictício `Ana Homologação Manual 2511`, foi abortada deliberadamente uma única consulta GET pelo navegador. A tela apresentou **Não foi possível carregar os clientes**, orientação de conexão e **Tentar novamente**. A nova tentativa consultou a API real, recuperou exatamente o Cliente fictício e preservou o filtro. Não foram fabricadas respostas de sucesso, interrompida a API, alteradas permissões ou executadas gravações no banco.

A busca fictícia `Sem Resultado Homologação Manual 2611` retornou o estado **Nenhum cliente encontrado**, com explicação de filtros e ação de limpeza, distinguindo ausência de dados de falha. Em outro ensaio, uma consulta GET com filtro fictício diferente foi retida no navegador; o filtro foi alterado para Ana antes de liberar a consulta anterior. Após a liberação, a tela exibiu o filtro atual e somente o resultado de Ana. Esse ensaio cobre troca com consulta pendente; não demonstra sozinho todas as ordens de chegada de respostas, trocas de registro ou concorrência de competências financeiras. A interceptação foi removida ao final.

Uma segunda falha GET de uso único permitiu conferir o estado de erro nas larguras 1440 e 390 px, com temas Claro, Escuro e Sistema. O botão de nova tentativa permaneceu habilitado, recebeu foco e não houve transbordamento horizontal nas seis combinações medidas. Na largura móvel, Enter acionou a nova consulta e recuperou o Cliente fictício. O navegador voltou a 1440 × 1000 e modo Sistema. Os erros de console correspondentes aos abortos deliberados são evidência desses ensaios, sem representar indisponibilidade espontânea adicional do ambiente.

Esta rodada alterou somente documentação e evidências do manual. Os seis checks do frontend aprovados na correção de tema anterior continuam sendo a referência de código; não foram repetidos sem nova alteração de produto. Permanecem pendentes as variações funcionais de condições/reinclusão, a execução futura do processador, demais combinações de telas/temas/dispositivos, leitor de tela, concorrência de gravações e a investigação de desempenho/retorno de sessão. H15 continua adiado por decisão do responsável. Todos os dados de teste foram preservados.

### Integração para Fechamento da Feature — 30/11/2026

Por solicitação do responsável, as alterações posteriores ao primeiro push foram registradas em `294c828`, seguido de pull da branch `feat/manual-usuario-e-ajustes-cadastros` e integração da `origin/main` em `2255c27`, sem conflitos. Foram preservadas as mudanças de autenticação e do catálogo de segurança recebidas da main. O primeiro check de formatação encontrou dois arquivos de autenticação recebidos fora do padrão; foi aplicado somente o Prettier nesses arquivos, sem diferença funcional na comparação que ignora espaços.

O fechamento da feature corresponde à entrega do manual revisável e das correções registradas. Não representa aprovação integral dos cenários H01–H15, implantação em produção ou resolução das pendências de homologação descritas acima. Nenhum dado de teste foi excluído e nenhuma rotina financeira foi executada nesta integração. As migrations recebidas da main são verificadas em bases efêmeras pelos testes; não foram aplicadas nesta etapa à base usada nas conferências do manual.

Restore e build Release do backend foram aprovados, com saída isolada `bin/FechamentoManual/`, zero erros e zero avisos. Os 846 testes passaram sem ignorados: 6 Auditoria Unit, 2 Auditoria Integration, 73 Cadastro, 28 Arquitetura, 173 API e 564 Integration. Os relatórios TRX foram conferidos. A auditoria NuGet consultou 23 projetos sem vulnerabilidades apontadas, e o scanner local de segredos não encontrou ocorrências.

A auditoria npm inicial encontrou nove ocorrências moderadas na cadeia de lint por `minimatch`, conforme [GHSA-g3hv-75wg-m249](https://github.com/advisories/GHSA-g3hv-75wg-m249). A simulação de atualização geral foi descartada em favor de atualização limitada a `typescript-eslint`, `@eslint/config-array` e `eslint`, respeitando as faixas declaradas. A primeira atualização removeu sete ocorrências; as duas restantes estavam na dependência direta do ESLint sobre minimatch e foram resolvidas com sua atualização. O lockfile passou a resolver `typescript-eslint` 8.74.0, ESLint 10.16.0 e minimatch 11.0.9. A auditoria final retornou zero vulnerabilidades. Não foi usado `--force`, alterado o nível da auditoria ou acrescentada dependência direta de produto; o manifesto manteve suas faixas. A árvore transitiva foi atualizada pelo npm, sem permitir scripts de instalação adicionais.

A primeira execução do Vitest ficou sem progresso e foi interrompida, sem ser contada como aprovação. Os seis checks foram reiniciados com o acesso de execução necessário após a atualização de dependências. Os resultados devem ser considerados junto aos logs de fechamento em `scratch/qualidade/`, preservando as falhas e tentativas iniciais.

Na execução final, os seis checks do frontend passaram: formatação, tipos, lint sem erros/avisos, scanner do design system sem ocorrências, **1.472 testes em 104 arquivos** e build. A suíte completa levou aproximadamente 197 s. Os nove testes de autenticação recebidos da main também passaram isoladamente durante o diagnóstico da demora. A suíte terminou enquanto uma repetição diagnóstica detalhada era iniciada; essa repetição foi encerrada por ser redundante, e a aprovação corresponde ao log completo `fechamento-manual-final-test-run.log`. O build manteve o aviso preexistente de tamanho de chunk e apresentou informação de tempo de plugins, sem alteração de limites. A geração do manual verificou novamente 10 capítulos, 113 IDs e 187 links; scanner de segredos e `git diff --check` também passaram.
