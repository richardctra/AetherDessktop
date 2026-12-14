# Progresso · AetherDesktop 0.9.0

**13/12/2026 · Desempenho e acabamento em avaliação local.** Branch feature/performance-0.9.0, base fa98c20. O titular autorizou prosseguir para a 0.9.0 sem revisão intermediária após os dois ajustes no dock. A versão 0.8.0 original continua disponível no pacote local separado. A main publicada permanece na v0.7.0. Aguardar aprovação para publicar as alterações em avaliação e iniciar a 1.0.0.

## Estado da 0.9.0

- Dock alinhado ao limite inferior e painel Em segundo plano ao lado do botão de fixar. Foram lidos 13 itens locais. Ações de clique primário e secundário foram confirmadas usando um ícone temporário de teste.
- Modo gamer manual ou automático, leitura econômica dos sensores, ajustes de memória, economia de trabalho em janelas minimizadas, indicação de foco e atalhos no painel.
- Compilação Release sem avisos. 134 testes aprovados. A [bancada WPF](TESTING.md) mediu 1,784% de CPU com oito widgets e 0,052% no modo gamer. A meta de memória segue pendente. A 0.8.0 estava aberta durante o teste. Não extrapolar para o portátil isolado.
- Na sessão preexistente, a barra do Windows estava oculta sem auxiliar detectável. A restauração por comando retornou zero e a visibilidade foi confirmada. A causa inicial não foi determinada. Verificar em sessão descartável a perda do auxiliar e a posição física com ocultação. Não habilitar a ocultação por padrão.
- Pendências de compatibilidade, teste físico e distribuição em [BACKLOG](BACKLOG.md). Nenhum instalador foi gerado nesta etapa.

## Estado da 0.8.0

- Preferências com 17 seções, diagnósticos do processo, perfis locais e ativação temporária por executável. Temas, posições, tamanhos, movimento, imagens personalizadas, atalhos e fundos configuráveis.
- AetherDesktop.Wallpaper.exe é o terceiro executável do pacote. As três cenas foram exercitadas em prévia isolada. A integração opcional atrás dos ícones do Explorer e a troca de monitores físicos com DPI misto precisam de validação.
- Compilação Release sem avisos e 125 testes aprovados. A barra do Windows permaneceu visível e os arquivos JSON mantiveram os hashes. A amostra de CPU e memória excedeu as metas. Consulte [os resultados](TESTING.md) e [as pendências](BACKLOG.md).
- Na 0.9.0, medir CPU e memória por processo por períodos mais longos, revisar timers e alocações, implementar o modo de jogo completo e validar acessibilidade. Preservar os três executáveis no pacote.

## Publicação da 0.7.0

Foram conferidos os 158 arquivos, repetidos os 114 testes e validados cinco cenários de recuperação isolados. Commit [fa98c20](https://github.com/richardctra/AetherDessktop/commit/fa98c20064f21ab61d4ef821a86e218242a1f306) na branch feature/recovery-0.7.0, `feat: add independent taskbar recovery, safe mode and optional startup`. A main avançou diretamente. A publicação atômica da main e da tag v0.7.0 foi confirmada no remoto.

## Estado da 0.7.0

- Pacote com AetherDesktop.exe e AetherDesktop.Recovery.exe. O auxiliar monitora a interface por canal local, registra Ctrl + Alt + R e solicita restauração após oito segundos sem resposta. O cliente também reage à perda do auxiliar.
- Preferências de recuperação, modo seguro, restauração por linha de comando, preparação para remoção e início automático opcional com bloqueio de tentativas após falha. A ocultação é opcional e vale apenas pela sessão atual.
- Build Release sem avisos. 114 testes aprovados, cinco cenários adicionais entre processos e verificação dos executáveis. O atalho de inicialização foi criado e retirado apenas em pasta temporária. A barra real continuou visível.
- A bancada usa janelas descartáveis em vez do Explorer real. Ainda faltam validação em uma sessão Windows descartável com a barra real, múltiplos monitores, reinício efetivo do Shell, logon, logoff e teclado físico. Veja [medições e procedimentos](TESTING.md). CPU e memória excederam as metas na amostra curta.

## Publicação da 0.6.0

Foram conferidos os 139 arquivos e repetidos os 105 testes. Foi removido espaço em branco de uma linha vazia do XAML. Commit [00b12b2](https://github.com/richardctra/AetherDessktop/commit/00b12b2efce4dc33adff6a022b64b0b365544300) em feature/control-center-0.6.0, `feat: add Control Center with audio, brightness, connectivity and media controls`. A main avançou diretamente. O GitHub confirmou a main e a tag v0.6.0 no mesmo commit.

## Estado da 0.6.0

- Painel no canto superior direito, acessível pelo ícone de ajustes, por Ctrl + Alt + C ou pelas preferências. Atalho personalizável, salvo em settings.json.
- Controle de volume e mudo, brilho de tela compatível, sessão de mídia compartilhada, conectividade e acesso aos ajustes do Windows. Wi-Fi e Bluetooth tentam a troca direta apenas com um rádio compatível do tipo solicitado. A seleção da saída e o Assistente de foco usam as páginas do Windows.
- Build Release sem avisos e 105 testes aprovados. A leitura de áudio, brilho e mídia funcionou no ambiente local. O Windows não enumerou rádios nesta sessão. [Medições e validações pendentes](TESTING.md) incluem consumo, alterações físicas nos dispositivos e atalhos reais.
- Não foi adicionada dependência. O programa não altera o registro, a inicialização automática nem a barra de tarefas nativa nesta etapa.

## Publicação da 0.5.0

Foram comparados os 127 arquivos da entrega aprovada e repetidos os 96 testes com êxito. Commit [73279d5](https://github.com/richardctra/AetherDessktop/commit/73279d5acb1cbcd2e738760e49cee15b418db8dc) em feature/launchpad-0.5.0, `feat: add Launchpad with folders, search and dock pinning`. Avanço direto da main e envio atômico. GitHub confirmou main e v0.5.0 no mesmo commit.

## Estado da 0.5.0

- O Launchpad abre pelo dock, pelas preferências ou por Ctrl + Alt + L. Usa o catálogo compartilhado, busca enquanto se digita, grade paginada, pastas, arraste, organização por teclado e fixação no dock.
- O perfil local mantém a ordem, as pastas e o atalho. A barra de tarefas do Windows permanece visível. Nenhuma dependência nova.
- Build Release sem avisos. Passaram os 96 testes. O ensaio portátil exibiu a grade com um catálogo de 231 itens e confirmou o retorno do dock ao fechar com Esc. A memória ficou acima da meta. Consulte [medições e verificações pendentes](TESTING.md).

## Publicação das versões 0.3.0 e 0.4.0

O GitHub confirmou a main em 63d4cd5 e ambas as tags após o envio atômico. Os dois commits foram criados em feature/search-0.4.0. A branch local feature/menu-bar-0.3.0 aponta para o primeiro.

- [v0.3.0 · b0501e6](https://github.com/richardctra/AetherDessktop/commit/b0501e6a50077b468b018799746772767f9086d2) · feat: add a transparent menu bar with configurable system and media widgets
- [v0.4.0 · 63d4cd5](https://github.com/richardctra/AetherDessktop/commit/63d4cd56c5feba40b1aadb37fcb7c97c37836094) · feat: add Aether Search with local providers and a configurable shortcut

## Estado da 0.4.0

- Removido o acesso duplicado às preferências no topo. Os oito painéis fecham automaticamente ao sair do indicador e do painel. O acesso às preferências permanece no dock inferior. A edição 0.3.0 com essas correções foi empacotada separadamente antes de iniciar a pesquisa.
- Aether Search abre por Alt + Espaço, lupa no dock ou preferências. Há provedores para apps, arquivos e pastas, 20 páginas do Windows, calculadora e comandos. A consulta usa debounce, cancelamento, classificação por relevância e histórico local opcional com limpeza. Comandos de energia pedem confirmação. Nenhuma nova dependência NuGet.
- Build Release sem avisos, 88 testes aprovados. O ensaio real abriu o Bloco de Notas, consultou o índice, exibiu e ocultou a pesquisa via WM_HOTKEY e verificou a restauração da área útil. [Medições e pendências](TESTING.md) incluem consumo acima das metas, teclado físico, apps empacotados, acesso web e transições de energia.
- As entregas 0.3.0 e 0.4.0 foram verificadas separadamente antes da publicação. Passaram 61 e 88 testes, respectivamente.

## Histórico da 0.3.0

**13/12/2026 · Barra superior aprovada e publicada.** A etapa de pesquisa foi iniciada após os ajustes da barra, conforme autorização do titular.

## Estado da 0.3.0

- A versão 0.2.0 aprovada foi incorporada à main por avanço direto. GitHub confirmou main e v0.2.0 em 175343de911ade5da5f28f12ae973820f4022bcd. Mensagem do commit em feature/dock-0.2.0, `feat: add live dock previews, magnification and automatic hiding`.
- Retirado o botão de preferências no topo e implementado o fechamento automático ao sair do painel e do indicador. Implementados reserva temporária no topo do monitor principal, oito indicadores, painéis de detalhes e preferências de visibilidade e ordem. O esquema v1 de widgets.json tem backup e proteção para formatos futuros. A coleta é interrompida quando o usuário desativa o widget ou a barra.
- O build Release com SDK 10.0.405 e a restauração bloqueada passaram sem avisos. Foram aprovados 61 testes, incluindo WPF, miniaturas do dock, dados reais, abertura dos painéis, reordenação e devolução da área útil após ocultar ou remover a faixa. O perfil real manteve os mesmos hashes de configuração. Ver [TESTING.md](TESTING.md).
- A versão portátil foi publicada localmente em arquivo único. O teste de segunda instância encontrou a 0.2.0 aberta e saiu normalmente. Na revisão da transparência e dos sensores, a edição portátil abriu as três janelas como primeira instância, devolveu a área útil ao fechar e preservou as configurações. Com as preferências minimizadas, uma amostra de 12 segundos mediu 1,235% de CPU e 176,21 MiB residentes, acima das metas iniciais. Investigar em medições prolongadas.
- Revisão local da 0.3.0 com fundo independente de 0% a 100% de transparência, padrão de 55% e carregamento de layouts antigos. A janela agora permite composição real sobre a área de trabalho.
- Temperaturas disponíveis nas zonas TZS0 e TZS1 e na GPU ativa por NVAPI. A barra mostra a maior leitura de zona quando não há sensor identificado de CPU. A GPU em repouso recebe uma indicação específica. A máquina não reportou bateria ou temperatura dedicada de CPU. Foi detectada sessão de mídia, sem comandos de transporte durante o teste. Faltam testes desses recursos em hardware e player de referência. Ver [COMPATIBILITY.md](COMPATIBILITY.md).
- A barra de tarefas original continua visível. Não houve substituição do Explorer, instalação de driver ou ativação de inicialização automática.

## Histórico da 0.2.0

- Implementadas miniaturas DWM paginadas, ampliação dos ícones próximos, ocultação e revelação na borda, detecção de tela cheia no monitor primário, agrupamento com identidade por janela e sinalização de pedidos de atenção do Shell.
- Adicionados controles localizados e configurações persistentes. O teste da edição portátil migrou o dock real da v1 para a v2. Os três caminhos permaneceram na mesma ordem e o hash do backup coincidiu com o original. O Explorer e a barra original permaneceram disponíveis.
- Release sem erros nem avisos. 44 casos do núcleo e armazenamento e uma integração WPF passaram. O ensaio externo acompanhou a mudança de cor da janela na prévia, a liberação dos registros, o retorno pela borda, a ocultação em tela cheia e o ciclo do sinal de atenção. Ver [TESTING.md](TESTING.md).
- Corrigida a possível oscilação de visibilidade com o ponteiro parado na borda. O pacote final sem compressão interna mediu 103,69 MiB residentes e CPU média de 0,016% em amostra de 12,144 s com as preferências minimizadas. Abertura observada em cerca de 1,3 s. Não houve medição de FPS.
- Nenhuma nova dependência externa. Aplicações protegidas, jogos exclusivos, DPI misto, perfis reais de navegadores e estabilidade por longos períodos continuam pendentes. A página de compatibilidade explica os limites dos alertas e da identidade por janela.
- A etapa seguinte foi autorizada em 13/12/2026.

## Histórico da 0.1.0

Dock básico aprovado e publicado.

## Entrega do dock

- Novo projeto Windows e serviços de eventos, identificação, ações e ícones. Não há novos pacotes NuGet. O aplicativo continua com as permissões do usuário e sem modificar a barra.
- Dock WPF inferior centralizado, marca para recuperar preferências, botão +, agrupamento básico, indicadores, seleção, ações de janela, botão do meio e menus. Arraste interno e de arquivo .exe. A página Dock também controla ordem, remoção e visibilidade da sessão.
- Persistência local em config/dock.json com validação, migração de array, escrita atômica, último backup válido e leitura protegida de esquemas futuros. Preferências antigas são preservadas.
- Compilação Release e restauração bloqueada sem avisos ou erros. 30 casos de núcleo e armazenamento e uma integração WPF aprovados. Zero falhas e zero testes ignorados. Hashes dos dados reais idênticos antes e depois da suíte isolada.
- Ensaio nativo independente com duas janelas de teste. Abertura, eventos, grupo único, foco, minimização, restauração, escolha da segunda janela, detecção de saída, rejeição de identificador encerrado e bloqueio de autofixação verificados.
- No teste portátil, a janela do dock ficou visível e centralizada com diferença de 0,5 pixel e folga de 4 pixels na área útil. A barra original permaneceu visível antes, durante e depois. Três fixações foram salvas. Ambas as execuções terminaram com código zero.
- O primeiro ensaio de renderização do dock mediu uma janela ainda sem layout. O teste passou a criar a janela com opacidade zero, medir seu tamanho total e validar a posição. A marca foi substituída por desenho vetorial no dock para evitar a ampliação do quadro pequeno do ícone.

## Git e retomada

O titular confirmou [richardctra/AetherDessktop](https://github.com/richardctra/AetherDessktop). O Git local foi autenticado. As tags foram publicadas e verificadas. A main local e origin/main coincidem em 1c0b152, também marcado por v0.1.0. O conteúdo publicado foi conferido contra a árvore aprovada. A tag v0.0.1 aponta para o commit local original 037df70, publicado separadamente da sequência da main, onde a fundação foi incorporada em 92bfb92 sobre o commit inicial 7d8c693. Não alterar esses identificadores.

## Pendências da 0.1.0

Os gestos físicos de arraste, clique intermediário e seleção pelo menu não foram validados ponta a ponta. Também faltam aplicações protegidas, perfis de navegador, DPI misto, estabilidade prolongada e medições de desempenho. Consulte [TESTING.md](TESTING.md) e [BACKLOG.md](BACKLOG.md). Manter a barra do Windows visível.

## Histórico da 0.0.1

Fundação aprovada e publicada. Resultados da primeira etapa abaixo.

## Etapas concluídas

1. Inspeção do workspace vazio e do Windows 10 Home 22H2 x64. A instalação global não tinha SDK. Foi usado SDK 10.0.405 isolado em work/dotnet e cache de pacotes em work/packages, fora do repositório. Sem alterações permanentes no PATH. [Detalhes do ambiente](COMPATIBILITY.md).
2. Solução clássica .sln e cinco projetos em src e tests. MVVM, composição com DI, instância única, recursos de idiomas, temas dinâmicos, logs rotativos e armazenamento JSON. Dependências diretas revisadas e versões travadas.
3. Implementação da janela de preferências com identidade própria, ícone, relógio local, tonalidades, restaurar padrões e aviso de gravação. O efeito de vidro fica dentro da prévia.
4. Compilação Release e testes. O analisador xUnit1051 levou à propagação de CancellationToken. O teste WPF inicial disparou a inicialização normal e criou dados padrão e logs em LocalAppData. Foi corrigido para usar Application isolada. Os hashes dos arquivos reais permaneceram idênticos antes e depois da suíte final.
5. Publicação de avaliação local win-x64 com runtime embutido. Foram revisadas as imagens claro/escuro e corrigidos fundo e recorte do desfoque. A documentação inclui o plano do produto e os limites do protótipo.

## Evidências

| Verificação | Resultado |
| --- | --- |
| Restauração com --locked-mode e compilação Release | Êxito, zero erros e zero avisos |
| Testes do núcleo e armazenamento | 16 aprovados |
| Integração WPF | 1 aprovado com renderização, controles reais e salvamento ao fechar |
| Total | 17 aprovados, zero reprovados e zero ignorados |
| Executável portátil | Janela AetherDesktop respondeu. Segunda execução e encerramento normal retornaram 0. JSON pt-BR escuro, #818CF8 e 55%, log local verificado |

## Pendências e retomada

- Os testes manuais completos dos itens 3 a 7 em [TESTING.md](TESTING.md) estão pendentes. A edição Home 22H2 tem limite de suporte documentado. Nenhuma meta de desempenho foi certificada.
- Menu superior, atalhos globais, Recovery, inicialização com Windows e instalador continuam planejados para marcos posteriores.
