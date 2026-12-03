# Atualização corretiva de segurança das dependências web

## Objetivo, autorização e base

Atualização aprovada por Rodrigo e coordenada por Kratos para corrigir a auditoria npm, sem trocar stack, funcionalidades ou major das dependências. Trabalho restrito a `apps/web/package.json`, `apps/web/package-lock.json` e este documento.

- Trabalho em worktree isolada, sem alterar a árvore principal.
- Branch verificada: `fix/auditoria-dependencias-web`.
- Base e HEAD verificados antes das alterações: `64f66ffeb9571ad7bff72690fc2b2de38848874e`.
- A worktree estava limpa. A correção de rollback contida na base foi preservada; sua integração não foi executada nesta tarefa.
- Documentos lidos: `AGENTS.md`, `AI_PROJECT_RULES.md`, `docs/26-padronizacao-title-case.md`, `docs/guias/guia-padroes-frontend.md` e `docs/adr/ADR-002-frontend-react-vite.md`, além do manifesto e dos trechos pertinentes do lock.

O ADR-002 estabelece a SPA React/TypeScript/Vite. Suas observações sobre ausência inicial de roteador e design system são históricas do bootstrap, não uma descrição do manifesto atual. Esta alteração não muda arquitetura, contratos HTTP, campos ou classificação de dados humanos.

## Antes e depois efetivamente observados

| Pacote | Caminho no lock | Antes | Depois | Primeiro corrigido indicado pela auditoria |
| --- | --- | --- | --- | --- |
| `cross-spawn` | Desenvolvimento, via `eslint@10.16.0` | `7.0.6` | `7.1.2` | `7.1.0` |
| `ws` | Desenvolvimento, via `jsdom@26.1.0` | `8.21.0` | `8.23.1` | `8.23.0` |
| `react-router-dom` | Dependência direta | `7.18.4` | `7.18.7` | `7.18.5` |
| `react-router` | Via `react-router-dom` | `7.18.4` | `7.18.7` | `7.18.5` |

O mínimo declarado de `react-router-dom` passou de `^7.18.1` para `^7.18.5`, também refletido na raiz do lock. A resolução direcionada do npm escolheu as versões corrigidas acima dentro das majors atuais e dos intervalos permitidos; não foram fixadas artificialmente as primeiras versões corrigidas. `cross-spawn@8` não foi adotado.

A auditoria inicial do lock retornou código 1: quatro pacotes sinalizados, sendo um crítico e três altos. `react-router-dom` aparece por propagação de `react-router`; a contagem de pacotes não representa quatro famílias independentes de falhas.

Após a atualização e a contenção de churn, a auditoria retornou código 0, `vulnerabilities: {}` e zero em todas as severidades. O relatório manteve `metadata.dependencies.total: 374`. Isso comprova o resultado da consulta ao registro naquele momento, não ausência universal de riscos.

## Famílias e alcance

- `cross-spawn`: [GHSA-ghv9-86vm-4v8m](https://github.com/advisories/GHSA-ghv9-86vm-4v8m), injeção de comandos no Windows ao executar arquivos batch. O caminho observado é uma ferramenta de desenvolvimento, ESLint; não foi demonstrado exploit nem avaliada uma execução Windows com entrada controlada por atacante.
- `ws`: [GHSA-37g9-w4hg-h9qr](https://github.com/advisories/GHSA-37g9-w4hg-h9qr), exaustão de memória por respostas pong automáticas sem limite. O caminho observado é jsdom em desenvolvimento/testes. Não foi demonstrada uma conexão WebSocket explorável na aplicação ou nas ferramentas.
- React Router: [GHSA-2rq8-3rm6-2w8f](https://github.com/advisories/GHSA-2rq8-3rm6-2w8f), negação de serviço por expansão de caminhos do manifesto durante renderização SSR de documento, e [GHSA-qhgm-jj2j-75wj](https://github.com/advisories/GHSA-qhgm-jj2j-75wj), prototype pollution no desserializador turbo-stream incorporado. A arquitetura SPA descrita pelo ADR e o uso de HashRouter informado no contexto da tarefa não comprovam que exista um servidor SSR afetado, nem demonstram explorabilidade do desserializador no fluxo atual. Não foi feita análise dinâmica desses caminhos.

Ser dependência de desenvolvimento não elimina risco: ferramentas e testes também executam código. Da mesma forma, presença de uma versão vulnerável no lock não comprova exploração em produção. A correção atualiza os componentes sinalizados sem usar essas distinções como dispensa da atualização.

## Contenção do diff e compatibilidade declarada

A leitura integral do diff dos dois arquivos npm confirmou:

- Somente os quatro pacotes vulneráveis tiveram versões, URLs de tarball e integridades atualizadas.
- `react-router-dom` passou a depender exatamente de `react-router@7.18.7`.
- Os metadados publicados de `react-router` acrescentaram o peer opcional `@types/react >=18`; nenhum pacote adicional foi introduzido por isso.
- O npm também havia avançado incidentalmente `set-cookie-parser` de `2.7.2` para `2.7.3`. A entrada original completa foi restaurada para evitar churn não necessário. A auditoria foi repetida depois dessa restauração e permaneceu zerada.
- ESLint, jsdom e todos os demais pacotes permaneceram nas versões anteriores. Não houve adição ou remoção de entradas de pacotes no diff.
- O override existente `postcss-selector-parser: 7.1.6` foi preservado; não foram adicionados overrides.
- Os campos `engines` resolvidos no lock foram preservados, sem remoção ou relaxamento. As consultas ao registro para as versões finais retornaram Node `>= 8` em cross-spawn, `>=10.0.0` em ws e `>=20.0.0` nos dois pacotes React Router, compatíveis declarativamente com Node 24. Isso não substitui execução dos gates.
- Nenhuma alteração em código da aplicação, testes, configurações, workflows ou thresholds.

## Comandos e verificações executados

Os comandos npm foram executados em `apps/web`, selecionando Node 24.21.0 e npm 11.19.0 apenas no processo. Não houve alteração global do ambiente; `--include=dev` foi explícito na atualização e nas auditorias para evitar omissão de dependências de desenvolvimento por configurações herdadas do host.

Comandos npm efetivamente executados (sem repetir o prefixo de PATH):

```text
npm --version
npm view cross-spawn@7.1.0 version engines dependencies --json --registry=https://registry.npmjs.org
npm view ws@8.23.0 version engines --json --registry=https://registry.npmjs.org
npm view react-router-dom@7.18.5 version engines dependencies --json --registry=https://registry.npmjs.org
npm update cross-spawn ws react-router react-router-dom --package-lock-only --ignore-scripts --include=dev --registry=https://registry.npmjs.org
npm audit --package-lock-only --include=dev --ignore-scripts --registry=https://registry.npmjs.org --json
npm view cross-spawn@7.1.2 version engines --json --registry=https://registry.npmjs.org
npm view ws@8.23.1 version engines --json --registry=https://registry.npmjs.org
npm view react-router@7.18.7 version engines --json --registry=https://registry.npmjs.org
npm view react-router-dom@7.18.7 version engines --json --registry=https://registry.npmjs.org
```

A auditoria listada foi executada na base, após a resolução e novamente após restaurar set-cookie-parser. O update terminou com código 0 e informou zero vulnerabilidades. Não foi usado `npm update` global, `npm audit fix --force`, instalação limpa ou execução de scripts de ciclo de vida.

A inspeção Git usou `git status --short`, `git branch --show-current`, `git rev-parse HEAD`, `git diff --stat` e `git diff` dos arquivos npm. O fechamento exige também `git diff --check`, com o resultado registrado no handoff da tarefa.

## Limites do handoff inicial do implementador

Conforme a autorização desta tarefa, não foram executados os seis gates: `format:check`, `typecheck`, `lint`, `lint:design-system`, `test:run` e `build`. A instalação limpa e esses gates ficam para Kratos; não estão aprovados por este resultado de auditoria. Nenhuma falha foi dispensada e nenhum threshold foi reduzido.

Não foram exercitados navegador, autenticação, navegação HashRouter, temas, responsividade, acessibilidade, API real, SSR, execução Windows ou provas de exploração. A compatibilidade funcional permanece pendente de validação do candidato exato. Auditoria do lock não valida instalação nem substitui typecheck, testes, build ou homologação.

No handoff inicial não houve commit, push, PR, merge ou deploy. Essa etapa não autorizou integração: Kratos coordena e Rodrigo autoriza cada merge.

## Validação posterior por Kratos

Após a instalação limpa com `npm ci --include=dev`, os seis checks frontend foram executados e passaram: formatação, tipos, ESLint com zero warnings, scanner do design system, 1.499 testes em 106 arquivos e build. O aviso preexistente de tamanho de chunk permanece; não foram alterados limites para ocultá-lo.

`npm audit --include=dev --audit-level=low --json` e a variante `--omit=dev` retornaram código 0 e zero ocorrências reportadas. A árvore instalada confirmou as quatro versões da tabela. Isso não equivale a uma garantia universal de segurança.

O backend não foi modificado nesta tarefa. A suíte completa foi reexecutada em cópia com fonte/backend equivalente e PostgreSQL efêmero: 883 aprovados, zero falhos e zero ignorados. Não foram usados bancos reais. Evidências locais não substituem o CI do candidato nem a homologação autenticada/visual.

QA e revisão independentes conferem o candidato antes da publicação. Esta mudança depende da correção de isolamento de testes da base: é mantida em commit e revisão separados, sem integração automática à branch principal.
