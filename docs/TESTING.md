# Como validar o AetherDesktop

## Repetir a suíte

Requer uma sessão gráfica Windows x64 com DWM ativo, WPF e SDK .NET 10. Na raiz, siga os comandos do [README](../README.md). A solução usa xUnit v3 com Microsoft.Testing.Platform. Para separar os grupos após compilar:

```powershell
dotnet test --project tests/AetherDesktop.Core.Tests -c Release --no-build
dotnet test --project tests/AetherDesktop.Integration.Tests -c Release --no-build
```

Na 0.2.0, a suíte básica reunia 44 casos, incluindo agrupamento, diferenças de caminho, duplicatas, ordem, limite de fixações, migração e recuperação do dock. Cria diretórios temporários para valores iniciais, seleção por cultura, leitura e gravação, backup, dados inválidos, migração, esquema futuro, concorrência e cancelamento. A suíte de integração abre uma janela fora da área visível numa thread STA com Dispatcher. Carrega os recursos e os controles reais, navega entre telas, troca idioma, tema e cor, altera rapidamente a opacidade, lê o JSON e valida o fechamento imediato após restaurar os padrões.

Para capturar as renderizações, defina a variável de processo AETHER_PREVIEWS com o caminho de uma pasta existente antes da suíte WPF. Os arquivos aether-dark.png, aether-light.png, aether-dock-settings.png e aether-dock.png são substituídos nessa pasta. Sem a variável, os bitmaps ficam na memória. A janela de teste usa um armazenamento temporário. A inicialização de produção é verificada separadamente pelo executável.

## Verificação do executável

1. Em um perfil de avaliação, abra AetherDesktop.exe como usuário comum. Confira se a janela responde, se a barra original continua disponível e se o processo não exige elevação.
2. Abra uma segunda cópia na mesma sessão. A segunda deve terminar sem abrir outra janela. Feche a primeira normalmente e confirme código 0, configurações e log de inicialização.
3. Abra novamente, escolha outro tema e idioma e feche imediatamente. Ao reabrir, confira as últimas preferências. Verifique restauração dos padrões.
4. Para avaliar falhas, use apenas um perfil descartável. Após duas gravações distintas, feche o app, guarde uma cópia externa do arquivo e substitua o JSON principal por um documento truncado. Na abertura, confira aviso, recuperação e preservação do backup.
5. Teste arquivo futuro, pasta sem permissão, espaço insuficiente e falha de escrita sem modificar permissões do sistema real. Confirme que a saída com perda de alterações requer escolha explícita.
6. Repetir em 100%, 125%, 150% e 200%, inclusive movendo a janela entre telas. Verificar ícones, foco, teclado, Narrador, bordas, alto contraste, maximização e legibilidade da prévia entre 10 e 95%.
7. Para avaliar desempenho em fase posterior, registre equipamento, resolução, escala, versão, condições de inicialização fria/quente e amostras de CPU, memória privada e quadros por segundo. Separe os resultados das metas.

A execução automatizada e os resultados observados estão em [PROGRESS.md](PROGRESS.md). Não simule falhas do Explorer na 0.0.1.

## Validação do dock

A integração WPF usa três executáveis locais para extração de ícones, uma lista de janelas isolada, o dock invisível durante o teste e um perfil temporário. Verifica visibilidade, posição, reordenação, remoção, adição e reabertura do JSON. O teste não executa os aplicativos fixados.

No ensaio nativo separado, um utilitário temporário do ambiente de desenvolvimento abriu duas janelas WPF próprias por sete segundos. O serviço de produção registrou hooks, lançou o processo, recebeu eventos, detectou duas janelas em um grupo, minimizou, restaurou, selecionou a outra janela e rejeitou o identificador após o encerramento. O utilitário não faz parte do produto.

Para repetir a validação interativa, use uma sessão de teste e dois documentos em branco de um editor local de múltiplas janelas. Confira o ponto e o contador, selecione cada título pelo menu, feche uma janela e teste o clique na restante. Use o botão do meio, arraste um ícone temporário entre fixados, solte um fixado longe do dock e reabra o programa. Confirme a ordem. Repita com as setas e Desafixar. Teste rolagem, cancelamento do seletor e falhas de abertura. Observe a barra original antes, durante e após a saída. Não use documentos pessoais nas capturas.

## Dock 0.2.0

Além dos 44 casos de núcleo e armazenamento, o teste de integração cobre o atraso, a persistência, a ocultação e o retorno da janela, o registro de uma miniatura DWM, a navegação entre páginas, uma janela minimizada, um identificador incompatível e 20 ciclos de registro e liberação.

Em ensaio de desenvolvimento separado, uma janela de teste de outro processo exibiu um fundo azul e depois verde. A cor lida no centro do cartão de prévia acompanhou a mudança. O ponteiro iniciou a ampliação para 1,34×, não abriu a prévia antes do atraso e manteve o painel ao entrar na miniatura. Os registros foram liberados após a saída. O ensaio ainda confirmou tela cheia, retorno à área de trabalho, recolhimento e revelação, estabilidade na borda por 1250 ms, sinal de atenção e limpeza do alerta por ativação. As janelas temporárias eram do próprio ensaio. O utilitário não é distribuído.

Para repetir manualmente, abra duas janelas de um editor em branco. Passe o mouse sobre o ícone, altere o conteúdo e verifique a atualização. Minimize uma delas e selecione seu cartão textual. Ative o recolhimento e aguarde um segundo fora do dock. Aproxime o ponteiro do centro inferior e mantenha-o parado. Teste a entrada e saída de tela cheia e alterne o controle correspondente. Confira a ordem dos fixados ao reabrir a versão.

## Amostras de desempenho · 12/12/2026

Windows 10 Home 22H2 x64, oito processadores lógicos. O ensaio mediu o tempo entre início do processo e detecção das duas janelas em verificações a cada 100 ms. Após três segundos de acomodação, coletou 12 amostras do conjunto de trabalho do processo com intervalo de um segundo. A porcentagem de CPU é a variação de TotalProcessorTime dividida pelo intervalo real e pelo número de processadores lógicos. Memória privada foi lida ao fim. As variantes têm o mesmo código e runtime.

| Compressão interna | Preferências | Abertura | Janela de medição | CPU média | Conjunto de trabalho médio | Privada final |
| --- | --- | --- | --- | --- | --- | --- |
| Sim | Abertas | 1,986 s | 12,158 s | 0,048% | 200,54 MiB | 107,05 MiB |
| Sim | Minimizadas | 1,539 s | 12,184 s | 0,032% | 200,25 MiB | 107,24 MiB |
| Não | Minimizadas | 1,324 s | 12,144 s | 0,016% | 103,69 MiB | 48,16 MiB |
| Não | Abertas | 1,328 s | 12,131 s | Abaixo da resolução da amostra | 103,17 MiB | 47,98 MiB |

Foi selecionada a variante sem compressão interna. O executável ocupa 140.545.817 bytes antes do ZIP. A amostra com preferências abertas registrou incremento zero no contador de CPU. Isso não permite concluir custo nulo. As execuções foram sequenciais, sem controle do cache do sistema, sob carga ambiente variável. Não constituem garantia de desempenho. Ainda faltam medições prolongadas, taxas de quadros e comparação em máquinas diferentes.

## 0.3.0 · 13/12/2026

A restauração bloqueada e o build Release passaram sem avisos. Foram aprovados 60 casos do núcleo e da persistência e um cenário integrado WPF com várias verificações, totalizando 61. Os testes cobrem taxas com tempo decorrido variável, reinício de contadores, intervalos, ordem, desligamento, backup, dados inválidos e proteção de versão futura.

O cenário gráfico verifica a ausência do antigo botão e menu, testa o fechamento automático e abre os oito painéis, seleciona uma data no calendário, lê valores reais de CPU e RAM, troca idioma, altera a ordem e confere o JSON. O perfil usado é temporário. Para verificar a reserva real do topo em sessão gráfica de teste, use os comandos abaixo depois do build. A reserva pode reposicionar janelas maximizadas por alguns segundos.

```powershell
$env:AETHER_TEST_APPBAR = '1'
try { dotnet test --solution AetherDesktop.sln -c Release --no-build }
finally { Remove-Item Env:AETHER_TEST_APPBAR }
```

Com essa opção, a área útil diminuiu no topo, retornou às dimensões anteriores ao esconder a faixa, diminuiu novamente ao reativar e voltou ao retângulo original ao remover o registro. A barra de tarefas estava visível antes e depois. Os hashes dos arquivos JSON do perfil real permaneceram iguais. As imagens em docs/images foram renderizadas por WPF. A captura da faixa exclui a mídia para não registrar títulos pessoais.

### Correções de transparência e temperatura

- As verificações de renderização mediram o canal alfa em pixels livres do fundo para 0%, 75% e 100% de transparência. O teste também confirmou pixels opacos nos indicadores, a permanência dos coletores, os limites válidos e a leitura do formato anterior sem perder ordem ou interruptores.
- Em uma máquina com zonas térmicas, defina também `$env:AETHER_TEST_ZONES = '1'` antes da suíte para exigir a presença de um valor em graus Celsius no indicador e no painel. Remova a variável ao finalizar. O ensaio local passou com as duas opções ativadas. A sondagem nativa repetiu quatro medições espaçadas por três segundos. A temperatura da GPU estava disponível nas duas primeiras e o driver indicou repouso nas duas seguintes. As zonas TZS0 e TZS1 forneceram valores nas quatro medições.
- Execução local como primeira instância do pacote corrigido. As três janelas apareceram em aproximadamente 2,47 s por amostragem. A coordenada superior da área útil passou de 0 para 32 e retornou a 0 no encerramento normal com código 0. A barra do Windows estava visível antes, durante e depois. Os hashes dos JSON de configuração não mudaram.
- Com as preferências minimizadas e os oito widgets ativos, após quatro segundos de espera, o tempo de CPU do processo dividido pelo tempo de parede e pelo número de processadores lógicos resultou em 1,235% em 12 s. A memória residente ao fim foi 176,21 MiB. Os dois valores excedem as metas iniciais nessa amostra curta. Repetir em repouso prolongado e isolar o custo de cada coletor antes de tirar conclusões sobre a causa.

### Validações complementares

1. Em um aparelho com bateria, ligar e desligar a alimentação e verificar a taxa e a carga em até 30 segundos.
2. Com um player de teste e uma lista local, executar reprodução, pausa, próxima e anterior. Trocar o player ativo, encerrá-lo e verificar a remoção de metadados. Repetir com comandos bloqueados.
3. Comparar temperaturas com o provedor disponível, desligar Temperaturas e verificar o aviso nos detalhes da CPU e da GPU. Reativar e conferir nova amostra.
4. Verificar o calendário na passagem de mês e ano. Alterar tema, escala e resolução. Confirmar que as janelas maximizadas ficam acessíveis e que a faixa se recolhe diante de tela cheia.
5. Repetir as medições do pacote com widgets ligados e desligados. Os resultados de desempenho da 0.2.0 são específicos daquela versão.

## 0.4.0 · 13/12/2026

O build Release e a restauração bloqueada passaram sem avisos. A suíte passou com 87 casos de núcleo e persistência e um cenário integrado WPF, total de 88. A execução gráfica incluiu as opções AETHER_TEST_APPBAR e AETHER_TEST_ZONES. O teste verificou também que o botão removido não existe mais no topo e que o painel se fecha sem novo clique quando o mouse fica fora.

- Aritmética decimal, precedência, entradas inválidas, português e inglês, ranking, filtros, cancelamento, codificação da URL, comandos exatos, configurações futuras, limites e limpeza do histórico.
- A janela real percorreu as páginas de preferências. Houve busca de arquivo e pasta temporários, de Bluetooth e de uma expressão. O teste verificou a resposta à lupa, conflito de combinação, descarte de consulta anterior e a recusa de ação de energia sem confirmação.
- Uma sondagem separada do catálogo real encontrou 231 aplicativos e abriu uma janela vazia do Bloco de Notas. O encerramento normal atingiu apenas essa nova janela. Uma consulta ao índice local devolveu arquivos e pastas existentes. A validação da pesquisa web inspecionou a URL sem abrir o navegador.
- Em duas execuções do portátil, a entrega da mensagem WM_HOTKEY à janela de preferências abriu e ocultou a pesquisa. Não se simulou o teclado físico. Ao encerrar, a coordenada superior retornou de 32 para 0 e a barra nativa permaneceu visível nas três verificações. O código de saída foi 0 e os hashes das configurações permaneceram iguais.

| Ensaio | Três janelas visíveis | CPU média | Memória residente ao final |
| --- | --- | --- | --- |
| 1 | 4,311 s | 2,244% | 190,64 MiB |
| 2 | 3,152 s | 1,154% | 187,26 MiB |

Abertura amostrada em intervalos de 120 ms. Após exibir e ocultar a pesquisa e minimizar as preferências, a medição aguardou quatro segundos e coletou tempo de CPU normalizado pelo número de processadores lógicos por 12 s. As duas amostras excederam as metas iniciais de abertura, CPU e memória. Repetir em sessões mais longas. Não foi medido FPS.

Para a validação manual, pressione Alt + Espaço com outro aplicativo em primeiro plano, altere o atalho em Pesquisa, confira a liberação do anterior, teste a navegação por setas e Enter e use Ctrl + Enter sobre um documento. Experimente a abertura de apps empacotados e pastas redirecionadas. Cancele a confirmação de energia sem interromper o computador. Não houve desligamento, reinício ou suspensão durante os testes.

## 0.5.0 · Launchpad em 13/12/2026

Compilação Release sem avisos. Foram aprovados 95 testes do núcleo e da infraestrutura e um cenário de integração WPF. Nenhuma falha ou caso ignorado. Para incluir os ensaios opcionais no Windows, use uma sessão de teste em pt-BR com os aplicativos nativos instalados. O cenário de AppBar reserva espaço temporariamente na tela.

```powershell
$env:AETHER_TEST_LAUNCHPAD = '1'
$env:AETHER_TEST_ZONES = '1'
$env:AETHER_TEST_APPBAR = '1'
dotnet test --solution AetherDesktop.sln -c Release --no-build
```

O cenário WPF usa um perfil temporário e filtra o catálogo real por uma lista de aplicativos do sistema. A amostra local reuniu 30 aplicativos. Exercitou paginação, reordenação, criação e renomeação da pasta Ferramentas, busca por Calculadora, fixação e remoção no dock, gravação, reabertura, extração e dissolução da pasta. Parte das operações usou o modelo de apresentação diretamente. O perfil de produção permaneceu inalterado nessa suíte.

No ensaio separado do portátil win-x64, a pesquisa abriu e fechou por mensagens WM_HOTKEY. A janela do Launchpad ficou visível 140 ms após a mensagem, com o catálogo já solicitado pela pesquisa. Essa medida exclui a conclusão da carga de ícones. O perfil registrou 231 itens em launchpad.json. O envio de Esc fechou o painel e restaurou o dock. A barra do Windows permaneceu visível. Ao sair, o limite superior da área útil voltou de 32 para 0 e o processo terminou com código 0. Os demais JSON de configuração mantiveram seus hashes.

| Medida do portátil | Uma execução |
| --- | ---: |
| Três janelas iniciais visíveis | 2,985 s |
| CPU média normalizada | 0,959% |
| Memória residente ao fim | 259,51 MiB |

Com as preferências minimizadas, houve quatro segundos de espera e 12 segundos de medição de CPU. A memória excedeu a meta de 150 MB. Uma amostra curta é insuficiente para certificar desempenho. Repetir com aberturas sucessivas e registrar FPS.

Verificar manualmente as teclas físicas, arraste entre páginas em escalas diferentes, abertura de aplicativos clássicos e empacotados pelo painel e fechamento automático depois do lançamento. Os testes com mensagens validam o tratamento pela janela e deixam pendente a combinação física com outro processo em primeiro plano.

## 0.6.0 · Central de controle em 13/12/2026

O build Release foi concluído com zero avisos e zero erros. A suíte reuniu 104 casos do núcleo e da persistência e um cenário WPF. Todos foram aprovados. Para incluir a leitura de hardware e o cenário da Central no ambiente de teste em pt-BR descrito na seção anterior, execute depois do build em uma sessão gráfica.

```powershell
$env:AETHER_TEST_CENTER = '1'
$env:AETHER_TEST_LAUNCHPAD = '1'
$env:AETHER_TEST_ZONES = '1'
$env:AETHER_TEST_APPBAR = '1'
dotnet test --solution AetherDesktop.sln -c Release --no-build
```

- Verificadas conversões de volume, níveis de brilho, páginas permitidas, teclas reservadas, persistência do atalho e leitura de configurações anteriores.
- O cenário WPF testou agrupamento de movimentos, mudo e cancelamento com um dispositivo de teste em memória. Validou o botão da barra, o fechamento com o ponteiro fora do painel e do botão e a liberação do observador de mídia com a barra desligada.
- Nas leituras reais, houve resposta para volume, nome da saída, brilho, conectividade e mídia. Nenhum rádio foi enumerado. A Central registrou Ctrl + Alt + C. As imagens de documentação ocultam o nome do dispositivo e os metadados de mídia. Os JSON do usuário ficaram inalterados e a barra do Windows permaneceu visível.
- Para testar manualmente, abra pelo atalho com outro aplicativo em primeiro plano. Pressione Tab, ajuste um nível com as setas e restaure o valor original. Troque a saída pela página Som e confira o novo nome. Em uma bancada com Wi-Fi e Bluetooth disponíveis, teste permitir e negar acesso. Evite interromper a conexão de trabalho ou o teclado e o mouse em uso. Confira os ajustes de foco, os comandos de transporte, diferentes escalas de tela e o fechamento por perda de foco.

O teste do portátil enviou WM_HOTKEY à janela de preferências para abrir e fechar a pesquisa e abrir a Central. A tecla Esc foi enviada à janela da Central. A barra de tarefas permaneceu visível, o limite superior da área útil retornou de 32 a 0 e o programa encerrou com código 0. Os tempos são amostras de visibilidade das janelas. O tempo da Central exclui a leitura completa do hardware. A medição de CPU, normalizada pelos processadores lógicos, abrangeu 12 segundos após quatro segundos de espera com as preferências minimizadas.

| Portátil 0.6.0 | Inicialização | Central visível | CPU média | Memória residente |
| --- | ---: | ---: | ---: | ---: |
| Antes da revisão de texto da mídia | 2,523 s | 131 ms | 0,797% | 205,62 MiB |
| Compilação final | 2,608 s | 128 ms | 0,959% | 206,12 MiB |

Os arquivos JSON de configuração ficaram inalterados nos dois ensaios. A memória ficou acima da meta de 150 MB. Essas amostras curtas não certificam as metas de desempenho. FPS não foi medido. A abertura por mensagem não substitui a validação com teclado físico.

## 0.7.0 · Integração e recuperação em 13/12/2026

Na raiz da solução em uma sessão gráfica Windows x64, compile com os comandos do README. Para reproduzir a suíte ampliada na bancada em pt-BR, use um perfil de teste com os aplicativos nativos, sensores, AppBar e os atalhos disponíveis.

```powershell
$env:AETHER_TEST_RECOVERY = '1'
$env:AETHER_TEST_CENTER = '1'
$env:AETHER_TEST_LAUNCHPAD = '1'
$env:AETHER_TEST_ZONES = '1'
$env:AETHER_TEST_APPBAR = '1'
dotnet test --solution AetherDesktop.sln -c Release --no-build
dotnet restore tests/RecoveryLab --locked-mode
dotnet run --project tests/RecoveryLab -c Release --no-restore
```

O build Release terminou sem avisos nem erros. Foram aprovados 113 casos do núcleo e persistência e um cenário WPF. Este confirmou o auxiliar, a troca e restauração do atalho, a rejeição de conflito e a criação e retirada de um .lnk em pasta temporária. Um arquivo alheio de mesmo nome foi preservado. O perfil real permaneceu inalterado.

Antes da implementação da ocultação, o processo separado foi exercitado com a barra visível. Recusou o protocolo de ocultação antes de registrar a tecla. A saída normal, a desconexão do canal, a mensagem de emergência e a interrupção dos sinais produziram os códigos 0, 2, 4 e 3, respectivamente.

### Bancada de processos RecoveryLab

Projeto separado da solução principal. Reutiliza os fontes do auxiliar, cliente, controle de visibilidade e restauração. A descoberta do Shell é substituída na compilação por localização restrita a duas janelas fora da tela do processo de teste, identificadas por GUID e PID. O executável do laboratório é exclusivo dos testes. Nunca o copie para a distribuição.

| Caso | Observação |
| --- | --- |
| Saída normal | As duas janelas ficaram ocultas e voltaram antes do fim da sessão. |
| Processo encerrado abruptamente | A saída com código 11 interrompeu o processo de teste sem executar a limpeza normal. O auxiliar restaurou as janelas. |
| Interface sem sinais | Após o limite de oito segundos, as duas janelas voltaram. |
| Emergência | A mensagem WM_HOTKEY foi enviada diretamente à thread do auxiliar e as duas janelas voltaram. |
| Janela primária recriada | O identificador mudou enquanto a secundária estava oculta. Ao fim as duas estavam visíveis. |

### Portátil

O processo principal exibiu as três janelas em 2,998 s, em amostragem a cada 120 ms. O auxiliar funcionou sem janela visível. Uma segunda instância terminou com código zero. Após minimizar as preferências, esperar quatro segundos e medir por 12 segundos, a CPU combinada normalizada foi 1,121%. Os conjuntos residentes foram 181,75 MiB do aplicativo e 24,37 MiB do auxiliar. A soma de 206,12 MiB pode conter páginas compartilhadas. CPU e memória excederam as metas nesta amostra.

A mensagem de emergência no auxiliar encerrou os dois processos. A área útil retornou de 32 para 0 no topo e os JSON de configuração conservaram os hashes. Ambos os comandos --restore-taskbar terminaram com código zero. O modo seguro exibiu somente a janela de recuperação e nenhum auxiliar. A barra real permaneceu visível.

### Validação pendente no Windows

Em uma sessão de teste descartável, verificar o teclado físico, o comportamento de ocultação e restauração das barras reais, alterações de monitores e a recuperação após uma recriação do Shell. Não encerrar o Explorer para simular uma interface alternativa. Validar logon com atalho consentido, logoff, suspensão, retomada, modo seguro após falha e remoção com --uninstall. Conferir que um atalho alheio e as configurações locais são preservados. A bancada não alterou a pasta Startup real.

## Personalização avançada · 0.8.0 · 13/12/2026

Compilação Release com restauração bloqueada, zero erros e zero avisos. Os 125 testes passaram com os cinco módulos opcionais de integração habilitados. Os cinco casos adicionais do RecoveryLab também passaram, com janelas de teste isoladas.

- O Core verifica os quatro presets, limites de posição, cenas inválidas, precedência das regras, preservação da privacidade na exportação e recuperação do armazenamento.
- A integração WPF salva Trabalho, aplica Minimalista, ativa Gamer temporariamente e retorna ao estado anterior. Substitui e recupera um ícone, ajusta posições e verifica a seleção na navegação. Compara os pixels em quadros separados por 230 ms, exigindo mudança em movimento e igualdade em pausa.
- O executável portátil de paisagens em modo de prévia fora da tela respondeu às três cenas, mudanças de velocidade, pausa e retomada. Fechar a entrada encerrou o auxiliar com código zero. O teste não anexou a janela ao Explorer.
- No portátil, as três janelas apareceram em 2,657 s com amostragem a cada 120 ms. A segunda instância saiu com código zero. A mensagem de emergência enviada ao auxiliar encerrou a sessão. O limite superior da área útil voltou de 32 para 0. Ambos os comandos de restauração retornaram zero. O modo seguro abriu somente a janela de recuperação. A barra original ficou visível e os hashes dos JSON do usuário permaneceram iguais.

### Amostra de desempenho

No Windows 10 Home 22H2 x64, com preferências minimizadas, fundo animado desligado e quatro segundos de espera, foram medidos 12 segundos. CPU combinada normalizada de 1,35%. Memória residente de 194,46 MiB na interface e 24,64 MiB no auxiliar de recuperação. A soma de 219,10 MiB pode contar páginas compartilhadas. Os valores ultrapassaram as metas de 1% e 150 MB. Repetir por períodos prolongados com os módulos ativados separadamente na 0.9.0.

### Conferência manual em sessão de teste

1. Salvar um perfil, associar outro a um aplicativo comum, abrir e fechar esse aplicativo. Observar a troca e a restauração. Repetir com duas regras simultâneas e fechar na ordem inversa.
2. Conectar uma segunda tela à esquerda a 150%. Mover cada componente, maximizar uma janela, desconectar e reconectar a tela. Verificar a posição, a escala e a área reservada.
3. Aplicar cada cena à tela escolhida, testar seleção e abertura dos ícones da área de trabalho, pausa, retomada e saída. Verificar que o fundo original continua configurado e que o auxiliar termina.
4. Conferir o atalho físico do dock, o tratamento de conflito e a navegação pelo teclado nas duas traduções.

## Dock e desempenho · 0.9.0 · 13/12/2026

Foram aprovados 134 testes na compilação Release. Os testes de modo gamer cobrem as oito combinações de acionamento manual, automático e tela cheia, a preservação do estado visual, a suspensão de widgets e a restauração. Há um caso para a política de amostragem econômica e verificações na janela WPF. A suíte valida o alinhamento do dock com a base útil. O registro simultâneo de outra AppBar foi deixado de fora para preservar a instância já em uso.

### Painel Em segundo plano

Defina `AETHER_TEST_TRAY=1` para conferir a leitura e verificar que um nome desatualizado impede a ação. Na máquina de teste o Shell expôs 13 itens. Dois tinham imagens de executáveis correspondentes e o restante usou símbolos ou iniciais. A captura em AETHER_PREVIEWS é privada. Não a inclua na publicação do código.

Com `AETHER_TEST_TRAY_ACTIONS=1` também ativo, a suíte cria um ícone temporário com nome aleatório, verifica os eventos de clique e menu recebidos na própria janela de teste e remove o ícone em finally. Ambos chegaram no Windows 10 desta sessão. Conferir manualmente os comportamentos de aplicativos de terceiros, navegação por teclado, uso do Narrador, cliques com o dock auto-oculto e variação de DPI.

### Medição da bancada

Ative `AETHER_TEST_IDLE=1` e defina `AETHER_PREVIEWS` para uma pasta temporária existente. A integração minimiza as preferências, estabiliza por três segundos e calcula a variação de tempo de processador normalizada pelos processadores lógicos em duas janelas de 15 segundos. Grava o resultado em idle.txt.

| Condição | Widgets ativos | CPU | Memória residente |
| --- | ---: | ---: | ---: |
| Leitura econômica | 8 | 1,784% | 180,57 MiB |
| Modo gamer | 0 | 0,052% | 183,12 MiB |

O processo medido inclui o executor de testes e usa janelas isoladas, dock invisível e catálogo de teste. A 0.8.0 continuou aberta à parte. A meta de CPU de 1% foi excedida com os widgets e a de 150 MB foi excedida nas duas amostras. Repetir com os executáveis portáteis sozinhos, incluir auxiliares e medir tempo de abertura, tempo de quadro e uso prolongado.

### Recuperação da sessão

A primeira tentativa com a 0.8.0 em execução encontrou um conflito no registro do atalho de emergência. A suíte foi repetida em isolamento. Em verificação posterior, não havia auxiliar detectável e a barra do Windows estava oculta. O comando de recuperação da 0.8.0 devolveu visibilidade à barra. O teste da 0.9.0 com registro de emergência, mudança do atalho e inicialização em pasta temporária passou em seguida. O Explorer e os aplicativos existentes não foram encerrados. Os hashes dos JSON locais foram preservados.

### Bancada de recuperação e portátil

A simulação inicial de troca da janela primária indicou falha apesar de as duas janelas estarem visíveis no final. O teste media 1,7 s desde a criação do processo e podia trocar a janela durante a confirmação da proteção. O RecoveryLab passou a aguardar um sinal explícito do processo de teste. A nova execução passou nas cinco situações, inclusive na troca da janela com proteção confirmada. Essa sincronização se aplica apenas às janelas de teste.

A segunda instância da 0.9.0 portátil saiu com código zero e a 0.8.0 aberta seguiu ativa. O auxiliar de paisagens da 0.9.0 aceitou as três cenas, velocidade, pausa e retomada, e encerrou ao fechar o canal. A barra do Windows permaneceu visível nesses testes.
