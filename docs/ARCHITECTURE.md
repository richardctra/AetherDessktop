# Arquitetura · 0.9.0

## Limites dos projetos

| Projeto | Responsabilidade | Referências internas |
| --- | --- | --- |
| AetherDesktop.Core | Modelo imutável, validação, contrato e estados de carga | Nenhuma |
| AetherDesktop.Infrastructure | Persistência local e migração de documentos | Core |
| AetherDesktop.Windows | Janelas, Shell, ícones, sensores, contadores e mídia | Core |
| AetherDesktop.App | Composição, ciclo de vida, WPF, temas e MVVM | Core, Infrastructure e Windows |
| AetherDesktop.Recovery | Atalho, supervisão e restauração independente | Core e arquivos de integração com o Shell compartilhados na compilação |
| AetherDesktop.Core.Tests | Testes do núcleo e do armazenamento em diretórios temporários | Core e Infrastructure |
| AetherDesktop.Integration.Tests | Teste de janela real em STA com Dispatcher | App |

O monólito modular mantém os contratos do domínio portáveis. O projeto Windows isola as chamadas nativas e a conversão de ícones para imagens WPF. Recovery e Wallpaper terão processos próprios nas etapas correspondentes. Não há dependências circulares.

## Decisões

1. **Runtime.** SDK 10, net10.0 para bibliotecas e net10.0-windows10.0.19041.0 para WPF. O executável x64 foi testado no SO alvo. O manifesto define asInvoker e PerMonitorV2. Ver [compatibilidade](COMPATIBILITY.md).
2. **Composição.** App é a raiz de DI. Um mutex nomeado no escopo Local limita a execução à sessão Windows. Tentativas subsequentes saem sem ativar a janela anterior. O contêiner valida os serviços na inicialização. A janela principal só aparece após a leitura assíncrona.
3. **Apresentação.** SettingsViewModel usa ObservableObject e RelayCommand. A View cuida de comandos de janela, temporizador alinhado ao minuto, confirmação de descarte e apresentação. ThemeManager troca ResourceDictionary por idioma e tema, recalculando pincéis de destaque e do painel. A troca de idioma não muda a cultura global do Windows.
4. **E/S e concorrência.** A aplicação publica alterações visuais antes do salvamento. Cada edição cancela o atraso anterior de 300 ms e recebe uma revisão. A revisão impede que respostas antigas alterem o estado atual. O armazenamento serializa operações com SemaphoreSlim. O fechamento normal aguarda a escrita mais recente e tenta novamente em caso de falha. O usuário pode cancelar a saída se persistir o erro.
5. **Diagnóstico.** Serilog em arquivo local com rotação diária ou após atingir 512 KiB e retenção de cinco arquivos, em condições normais. Registra versão, estado de carga e tipos de falha. O buffer é descarregado periodicamente e na saída. Uma interrupção abrupta pode perder eventos recentes. Logs indisponíveis não devem impedir a abertura.
6. **Entrega.** A versão portátil inclui o runtime e extrai bibliotecas nativas sob demanda por meio do host .NET. Requer nova publicação para receber atualizações de runtime. A solução normal usa packages.lock.json. A publicação usa lock separado em obj para preservar a restauração de desenvolvimento.

## Contrato da configuração

Arquivo UTF-8 em `%LOCALAPPDATA%\AetherDesktop\config\settings.json`. Exemplo para um sistema em português:

```json
{
  "schemaVersion": 2,
  "language": "pt-BR",
  "theme": "Dark",
  "accent": "#818CF8",
  "opacity": 55
}
```

O esquema 1 de teste continha idioma, tema e opacidade. A migração para 2 adiciona a cor padrão. O contrato aceita pt-BR ou en-US, Dark ou Light, uma das seis cores do modelo e opacidade inteira entre 10 e 95. Documentos acima de 64 KiB são tratados como inválidos. Esquemas futuros reconhecíveis entram em modo de leitura.

A gravação cria um temporário na mesma pasta, escreve o documento validado e faz flush. A primeira persistência usa File.Move. As seguintes usam File.Replace com a cópia anterior em `backups\settings.json` se o conteúdo original for válido. Se a leitura falhar por formato, o arquivo principal inválido vai para `settings.json.corrupt` e o último backup válido tem prioridade sobre os padrões. Só uma cópia corrompida é conservada. Erros de permissão e de E/S na carga desativam a edição. A estratégia pressupõe armazenamento local e um escritor. Não há sincronização entre sessões remotas distintas do mesmo usuário.

## Fluxo do dock

A janela principal continua responsável pelo encerramento. Minimizar preferências mantém a janela flutuante. DockWindow usa WS_EX_NOACTIVATE e WS_EX_TOOLWINDOW para preservar a janela em primeiro plano durante o clique. A posição usa a área de trabalho disponível do monitor primário. Não há manipulação da barra de tarefas.

DesktopWindows captura janelas visíveis, sem as do próprio processo, auxiliares, ocultas pelo DWM ou sem título. A identidade prioriza AppUserModelID por janela, seguido do identificador do processo e do caminho completo em aplicativos Win32 comuns. Hosts compartilhados sem identidade segura mantêm janelas separadas. São lidos somente os metadados necessários para exibição. A ativação verifica o identificador do processo novamente. Não há injeção de teclas ou tentativa de contornar restrições de foco.

WindowEvents instala [SetWinEventHook](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-setwineventhook) na thread do Dispatcher, recebe eventos fora do processo, agrupa mudanças por 200 ms e remove os hooks ao sair. Se faltar algum registro, a atualização periódica de quatro segundos serve de alternativa. A ocultação pelo usuário pausa as atualizações. Enumeração, leitura de ícones e persistência ocorrem fora do Dispatcher. O cache de até 160 ícones converte HICON em BitmapSource congelado e libera cada handle conforme [SHGetFileInfoW](https://learn.microsoft.com/windows/win32/api/shellapi/nf-shellapi-shgetfileinfow).

DockLayout conserva a ordem dos fixados, deduplica janelas e ordena os demais grupos pelo nome. O catálogo mínimo é composto por executáveis padrão presentes, arquivos adicionados e janelas, sem indexar o computador. O JSON v2 contém schemaVersion, pins (até 64 caminhos locais únicos) e options. A v1 e o formato de array são migrados na leitura. A gravação serializa revisões, usa arquivo temporário, substituição atômica e backup. Um esquema futuro impede a edição. Uma lista vazia é válida. Títulos, PIDs e identificadores de janelas nunca entram no arquivo. Ao sair, as duas configurações são descarregadas e falhas exigem confirmação.

## Dock avançado · 0.2.0

- **Identidade.** WindowIdentity consulta [SHGetPropertyStoreForWindow](https://learn.microsoft.com/windows/win32/api/shellapi/nf-shellapi-shgetpropertystoreforwindow) e [System.AppUserModel.ID](https://learn.microsoft.com/windows/win32/properties/props-system-appusermodel-id). O PROPVARIANT e o objeto COM são liberados ao final. Na ausência desse valor, o serviço recorre à identidade de processo ou ao caminho. A fixação continua por executável. A associação por caminho exato tem precedência. Se só existirem grupos explícitos, o primeiro identificador em ordem estável recebe a fixação. Os demais grupos aparecem como temporários.
- **Prévia.** PreviewWindow é uma janela WPF opaca de nível superior sem ativação. ThumbnailService verifica identidade, minimização e afinidade reportada antes de registrar uma miniatura por cartão visível. Ajusta o retângulo ao DPI e preserva a proporção. O Windows compõe a miniatura. Não há captura em disco nem temporizador de quadros. A mudança de página, fechamento ou erro libera os registros.
- **Visibilidade.** A opção manual da sessão e a supressão em tela cheia têm precedência sobre a revelação por borda. Eventos de foco e posição acionam a avaliação do monitor primário. Suspende-se a enumeração periódica das janelas enquanto o dock está suprimido por tela cheia. O ponteiro é consultado a cada 120 ms apenas durante o recolhimento e novamente ao expirar o atraso de saída. O dock suspende o recolhimento sobre menus, durante arraste e com prévia aberta.
- **Atenção.** ShellAttention encapsula RegisterShellHookWindow e HSHELL_FLASH. A inscrição opcional fica associada ao HWND do dock. Não lê o conteúdo de notificações. Ao ativar ou fechar a janela, o identificador é removido da lista de alertas.
- **Desempenho.** Os cartões são reaproveitados quando mudam apenas títulos, minimização ou quantidade de janelas. A ampliação utiliza transformações de renderização. As alterações de atraso são agrupadas por 250 ms antes da escrita. O pacote win-x64 usa arquivo único sem compressão interna e ZIP externo.
- **Persistência.** O esquema 2 aceita o formato antigo em lista e o objeto da v1. Preserva os caminhos, valida o intervalo do atraso e acrescenta opções com os padrões abaixo. A visibilidade manual permanece exclusiva da sessão.

```json
{
  "schemaVersion": 2,
  "pins": [],
  "options": {
    "magnify": true,
    "previews": true,
    "autoHide": false,
    "hideFullscreen": true,
    "attention": true,
    "previewDelay": 500
  }
}
```

## 0.3.0 · Barra superior e monitoramento

O Core define o esquema lógico de oito widgets, as diferenças entre contadores e a cadência. O armazenamento serializa a visibilidade e uma lista ordenada de chaves únicas com estado de ativação. O documento versão 1 usa nomes de enumeração, arquivo temporário, substituição local e backup. A leitura impede gravações sobre esquemas futuros. Uma revisão mais nova pode substituir gravações que ainda estejam na fila. Os valores monitorados, nomes de músicas e interfaces não integram o JSON ou os logs.

A janela acompanha a posição do ponteiro apenas durante a exibição de um painel, em coordenadas de tela convertidas para cada janela. Com 180 ms fora das duas áreas, encerra o painel e o temporizador. A janela MenuBarWindow reserva uma faixa temporária pelo protocolo [AppBar do Shell](https://learn.microsoft.com/en-us/windows/win32/shell/application-desktop-toolbars). TopAppBar negocia dimensões em pixels físicos, reage a mensagens de reposicionamento, recriação da barra do Windows e tela cheia. Ao ocultar ou sair, remove o registro. Sem registro ela fica como janela comum, sem prioridade permanente sobre as demais. A aplicação não grava uma área de trabalho permanente.

MenuBarViewModel mantém uma tarefa cancelável por widget habilitado. O Dispatcher recebe apenas amostras que ainda pertencem a uma tarefa ativa. As métricas de temperatura são compartilhadas. Desligar o widget de temperatura suspende ambas as leituras, inclusive nos detalhes da CPU e da GPU. As janelas de preferências e a barra compartilham os mesmos modelos. Na saída o aplicativo conclui as gravações e aguarda até 1,5 s pelo encerramento dos coletores.

| Widget | Cadência | Origem |
| --- | --- | --- |
| CPU | 1 s | Diferença dos tempos de [GetSystemTimes](https://learn.microsoft.com/en-us/windows/desktop/api/processthreadsapi/nf-processthreadsapi-getsystemtimes), descontando o tempo ocioso. Média dos MHz reportados por [CallNtPowerInformation](https://learn.microsoft.com/en-us/windows/win32/api/powerbase/nf-powerbase-callntpowerinformation). |
| GPU | 2 s | [PDH](https://learn.microsoft.com/en-us/windows/win32/api/pdh/nf-pdh-pdhaddenglishcounterw) por motor, com soma entre processos. Sem taxa utilizável, tenta o primeiro dispositivo [NVML](https://docs.nvidia.com/deploy/nvml-api/latest/api/group__nvmlDeviceQueries.html). O painel informa a origem. |
| RAM | 2 s | Memória física total e disponível de GlobalMemoryStatusEx. |
| Rede | 2 s | Variação de bytes por interface IP ativa dividida pelo intervalo medido por Stopwatch. Ignora loopback, túneis e contadores reiniciados. |
| Sensores | 3 s | Zonas térmicas por PDH, NVAPI e NVML no diretório de sistema e consulta local a root\\LibreHardwareMonitor. Aguarda um minuto para tentar reencontrar um provedor WMI ausente. |
| Bateria | 30 s | GetSystemPowerStatus com distinção entre ausência de bateria e informação desconhecida. |
| Relógio | Virada de minuto | Hora local e formato do idioma escolhido. Calendário em memória. |
| Mídia | Eventos | [Sessão atual do Windows](https://learn.microsoft.com/en-us/uwp/api/windows.media.control.globalsystemmediatransportcontrolssessionmanager) e [capacidade de transporte do player](https://learn.microsoft.com/en-us/uwp/api/windows.media.control.globalsystemmediatransportcontrolssession). Uma fila de um elemento agrupa alterações rápidas. |

A correção da 0.3.0 elimina a base opaca da janela superior. Uma camada separada usa a opacidade complementar da transparência. A propriedade opcional transparency de widgets.json v1 recebe 55 ao abrir o formato anterior. A gravação aguarda 220 ms após o último movimento, sem reiniciar coletores.

PerformanceQuery compartilha o código PDH entre gráficos e sensores, com consultas isoladas para respeitar o ciclo de cada widget. Os [sensores térmicos do sistema](https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/thermal-management-in-windows) usam o contador de alta precisão em décimos de kelvin ou o contador em kelvin, com conversão para °C. A maior leitura válida aparece como Zona quando falta o sensor de CPU. NvidiaThermal resolve as [funções do driver](https://github.com/NVIDIA/nvapi/blob/main/nvapi_interface.h) em System32, consulta o alvo GPU e descarta leituras antigas quando o dispositivo entra em repouso.

O alvo dos projetos WPF agora é net10.0-windows10.0.19041.0, necessário para referenciar WinRT diretamente pelo SDK. Core e Infrastructure seguem em net10.0. Não há dependência de serviço remoto, instalação de driver ou privilégio administrativo.

## 0.4.0 · Aether Search

SearchViewModel separa a entrada dos provedores ISearchProvider. A cada alteração, cancela a consulta anterior, descarta a seleção e espera 180 ms. O motor trabalha fora da thread gráfica e ignora retornos antigos. Cada fonte lenta tem um semáforo para limitar o trabalho concorrente. Uma chamada COM síncrona que já começou pode terminar após o cancelamento. A interface não espera seu fim para receber outra consulta.

1. ApplicationCatalog enumera shell:AppsFolder sob demanda e reutiliza o catálogo por dois minutos. Se a pasta estiver vazia, consulta atalhos dos menus Iniciar do usuário e do sistema. O serviço singleton pode ser reutilizado pelo Launchpad. O dock continua usando suas identidades por janela para agrupar instâncias e ganha uma lupa.
2. FileSearch usa a [interface OLE DB do Windows Search](https://learn.microsoft.com/en-us/windows/win32/search/using-sql-and-aqs-to-query-the-index) via ADODB. A seleção usa até seis termos filtrados, sem interpretar SQL digitado, e lê até 100 endereços System.ItemUrl. O nome de exibição pode ser traduzido e não representar o caminho real. Verifica existência em disco, filtra por tipo e descarta endereços não locais. A alternativa local percorre até 5 mil entradas, até quatro subníveis de diretórios, com orçamento de 250 ms por consulta, sem seguir pontos de nova análise. Os limites são conferidos entre entradas. Não há indexador próprio.
3. SettingsProvider oferece 20 endereços da [lista de configurações do Windows](https://learn.microsoft.com/en-us/windows/uwp/launch-resume/launch-settings-app) e palavras-chave nos dois idiomas. CommandProvider produz ações tipadas. A calculadora usa um analisador de expressões decimais limitado a 256 caracteres. Não usa avaliação de código.
4. O motor compara nomes sem distinguir maiúsculas nem diacríticos, classifica correspondências por igualdade, prefixo, trecho e termos, limita o bônus de frequência e retorna até 40 itens distintos por tipo e destino. A contagem considera apenas lançamentos pela pesquisa com histórico ativado.
5. SearchHotkey usa [RegisterHotKey](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerhotkey) com MOD_NOREPEAT e tenta a nova combinação antes de liberar a anterior. O registro pertence à janela de preferências e termina junto com o processo.
6. SearchStore grava hotkeys.json e search.json em esquema v1 com troca atômica. O histórico não tem backup para permitir limpeza completa da cópia administrada pelo aplicativo. Desligar o recurso limpa consultas e contadores. Arquivos de esquema mais novo impedem edição. O texto digitado não é registrado nos logs.

Ações são selecionadas por enumeração. Web monta uma URL HTTPS com o termo codificado. Comandos exatos de energia exigem confirmação com resposta padrão negativa. O aplicativo usa um [executável de sistema com argumentos fixos](https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/shutdown) para desligar e reiniciar, sem forçar o fechamento, e [SetSuspendState](https://learn.microsoft.com/en-us/windows/win32/api/powrprof/nf-powrprof-setsuspendstate) para suspensão. O texto de busca nunca é passado a um interpretador de comandos.

## 0.5.0 · Launchpad e catálogo compartilhado

ApplicationCatalog é compartilhado pela pesquisa, pelo Launchpad e pelo dock. Consulta a pasta de aplicativos do Shell e usa atalhos do menu Iniciar como alternativa. Reaproveita o resultado por até dois minutos. Quando disponível, a propriedade [System.Link.TargetParsingPath](https://learn.microsoft.com/en-us/windows/win32/properties/props-system-link-targetparsingpath) ajuda a associar um atalho clássico ao executável. Aplicativos empacotados podem ser associados pelo AppUserModelID.

O Core gera a chave de cada aplicativo com SHA-256 a partir do destino normalizado. O Launchpad armazena chaves, ordem, pastas e atalho em config/launchpad.json. Para iniciar um aplicativo fixado pelo catálogo, o dock resolve a chave no catálogo local. Um identificador ausente não fornece um comando para execução. O formato 3 do dock é necessário apenas enquanto houver fixações desse tipo.

LaunchpadLayout preserva os lugares de aplicativos ausentes e acrescenta os novos em ordem alfabética. A grade filtra os ausentes antes de paginar. LaunchpadStore valida o esquema, a unicidade das chaves e os limites da estrutura. Grava com substituição atômica e backup em backups/launchpad.json. Isola dados inválidos em .corrupt e bloqueia a gravação diante de um esquema futuro.

A janela é criada sob demanda. O modelo cancela a leitura de imagens da página anterior, carrega até quatro por lote e inclui as miniaturas das pastas. LaunchpadIcons mantém até 160 imagens em memória. Para aplicativos empacotados, tenta [AppInfo.GetFromAppUserModelId](https://learn.microsoft.com/en-us/uwp/api/windows.applicationmodel.appinfo.getfromappusermodelid?view=winrt-28000) e o logotipo informado pelo pacote. Para ícones do Shell, usa [SHCreateItemFromParsingName](https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-shcreateitemfromparsingname) e [IShellItemImageFactory.GetImage](https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-ishellitemimagefactory-getimage), com liberação do bitmap nativo e da interface COM.

## 0.6.0 · Central de controle

ControlCenterWindow é criada sob demanda. A barra, as preferências e o registro de Ctrl + Alt + C usam a mesma instância. Os três atalhos têm identificadores distintos no gancho de mensagens. O registro anterior é preservado até que o Windows aceite a nova combinação. O campo opcional centerShortcut usa o esquema 2 existente de settings.json.

A janela cria um token por abertura. Ao fechar, cancela as consultas e libera o uso da sessão de mídia. MenuBarViewModel mantém um único observador de mídia enquanto o indicador ou o painel o requisita. O painel usa os comandos que a sessão anuncia como disponíveis.

- AudioService resolve o dispositivo padrão de reprodução a cada operação. Usa [IAudioEndpointVolume](https://learn.microsoft.com/en-us/windows/win32/api/endpointvolume/nn-endpointvolume-iaudioendpointvolume) para nível normalizado e mudo. Libera as interfaces COM na própria operação. AudioDeviceService consulta o nome da saída via WinRT.
- BrightnessService consulta WmiMonitorBrightness em root\\WMI. Aceita uma única tela ativa e procura a instância correspondente antes de solicitar [WmiSetBrightness](https://learn.microsoft.com/en-us/windows/win32/wmicoreprov/wmisetbrightness-method-in-class-wmimonitorbrightnessmethods) com o nível suportado mais próximo.
- Cada LevelControl serializa as operações do dispositivo, agrupa alterações rápidas por 70 ms e ignora leituras antigas. Abrir o painel e atualizar o valor visual não iniciam gravações. Os identificadores de hardware são transitórios.
- Connections consulta a classificação de conexão do Windows e [Radio.GetRadiosAsync](https://learn.microsoft.com/en-us/uwp/api/windows.devices.radios.radio.getradiosasync?view=winrt-26100). Para cada tipo, apenas um rádio com estado explícito ligado ou desligado permite a tentativa de troca. O clique solicita [permissão](https://learn.microsoft.com/en-us/uwp/api/windows.devices.radios.radio.requestaccessasync?view=winrt-26100) e o aplicativo verifica o estado após [SetStateAsync](https://learn.microsoft.com/en-us/uwp/api/windows.devices.radios.radio.setstateasync?view=winrt-26100).
- O Core restringe a navegação a uma lista de [páginas do Windows](https://learn.microsoft.com/en-us/windows/apps/develop/launch/launch-settings). A troca da saída padrão e a seleção do modo do Assistente de foco ocorrem nas páginas Som e Assistente de foco. O aplicativo mantém as configurações do Windows sob controle do usuário.

## 0.7.0 · Integração e recuperação

O cliente abre um canal nomeado com GUID aleatório e [PipeOptions.CurrentUserOnly](https://learn.microsoft.com/en-us/dotnet/api/system.io.pipes.pipeoptions?view=net-10.0). O cliente confirma o [PID do auxiliar](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-getnamedpipeclientprocessid). O auxiliar verifica o PID do servidor com [GetNamedPipeServerProcessId](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-getnamedpipeserverprocessid) e compara a sessão do processo com a própria. O protocolo recebe pacotes de três bytes com operação, modificadores e tecla. Não transporta caminhos, comandos de terminal nem identificadores de janelas.

O Dispatcher envia um sinal a cada segundo. AetherDesktop.Recovery.exe roda fora do WPF e registra [RegisterHotKey](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerhotkey) na própria thread. Aguarda leitura do canal e mensagens do teclado. Sem sinais por oito segundos, com saída inesperada, perda do canal ou mudança no conjunto protegido de janelas, encerra a supervisão e solicita a restauração. O cliente também observa o fim do auxiliar fora do Dispatcher e tenta restaurar as janelas quando detém a ocultação.

O aplicativo principal só aceita ocultação a pedido do usuário. Exige confirmação do auxiliar, registro do atalho, barra primária visível, barras secundárias visíveis e ocultação automática do Windows desligada. [EnumWindows](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-enumwindows) localiza as classes Shell_TrayWnd e Shell_SecondaryTrayWnd. O proprietário deve coincidir com o processo da [janela do Shell](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getshellwindow). O conjunto de identificadores e PIDs é comparado durante a supervisão. O controle usa [ShowWindowAsync](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-showwindowasync) e confere a visibilidade. A barra superior continua tratando TaskbarCreated para renovar a reserva de área útil.

A edição de desenvolvimento carrega o auxiliar da subpasta Recovery. A edição portátil da 0.7.0 usa dois executáveis independentes na mesma pasta. O modo seguro cria somente a janela de recuperação. O argumento de restauração é processado antes do mutex de instância única.

A inicialização automática usa um [atalho do Shell](https://learn.microsoft.com/en-us/windows/win32/shell/links) na pasta Startup do usuário. A gestão verifica a descrição e os argumentos do atalho. Uma sessão iniciada por --startup cria recovery/startup.pending no diretório local do aplicativo. A saída regular ou encerramento de sessão limpa o marcador. Se a sessão anterior falhar, a próxima tentativa automática termina e a abertura manual leva ao modo seguro. O usuário pode rearmar a inicialização pela interface.

## 0.8.0 · Personalização avançada

### Preferências e armazenamento

O StudioViewModel coordena o tema, o dock e os widgets. Visuals guarda dimensões, posições percentuais, movimento, fundo e imagens. StyleBook mantém até 32 perfis do usuário e 32 associações no arquivo local `config/styles.json`. O StyleStore serializa gravações, usa substituição com backup, trata arquivos inválidos e preserva versões futuras. A leitura limita o conjunto a 32 MiB e o perfil importado a 10 MiB. As regras de aplicativo e os atalhos permanecem locais. O ícone usa o hash SHA-256 da identidade local. Esse identificador serve para correspondência e pode mudar em outro computador.

A cada três segundos, quando há regras, a consulta filtra por nome, sessão e caminho do executável. A última correspondência vence. As alterações temporárias mantêm a configuração manual para restauração. A aplicação manual de um perfil usa os repositórios de cada módulo. Uma interrupção durante essa gravação pode salvar somente parte do conjunto.

### Telas

Displays usa [EnumDisplayMonitors](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-enumdisplaymonitors) e [GetMonitorInfoW](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getmonitorinfow) para obter limites físicos e área útil. Cada componente seleciona uma tela. Na falta do dispositivo, a posição é calculada na principal. A desconexão preserva o identificador escolhido. A reserva por [SHAppBarMessage](https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shappbarmessage) só se aplica nas bordas superior e inferior com largura total. Mudanças de cor ou de posição do dock preservam a reserva.

### Animação isolada

A interface pública [IDesktopWallpaper](https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nn-shobjidl_core-idesktopwallpaper) controla imagens e apresentações de slides. Para desenhar continuamente atrás dos ícones, o auxiliar WPF usa uma janela filha da camada WorkerW do Explorer. A busca pela janela e a mensagem 0x052C são uma [convenção não documentada](https://github.com/bendawg2010/WallPop-Windows/blob/main/App/WorkerW.cs). Essa dependência fica isolada em DesktopLayer. A consulta confere o proprietário, procura um host separado da vista dos ícones e admite uma solicitação ao Progman com tempo limite de um segundo. Sem host compatível, o processo sai e a interface indica falha.

O processo recebe cena, velocidade e pausa pela entrada padrão. Ele encerra ao perder o canal, o proprietário ou o host. A prévia das preferências reutiliza o desenho WPF local. O modo de teste `--preview` do auxiliar cria uma superfície separada sem procurar o Explorer. Não há gravação do papel de parede do Windows.

## 0.9.0 · Dock, bandeja e desempenho

O dock usa a área útil por padrão. Com Y igual a 100, não há recuo vertical nem margem inferior. O evento de ocultação da Recuperação permite estender a área até a borda física apenas quando a janela da barra do Explorer está oculta e corresponde à faixa reservada na base do monitor escolhido. O recolhimento usa os dados de tela guardados no último posicionamento.

### Bandeja do Windows 10

NotificationArea isola a busca pelas barras de ferramentas do Explorer. A hierarquia de janelas do Windows 10 é uma convenção interna e pode variar. Usamos esse caminho porque o painel precisa mostrar inclusive os itens recolhidos, que a enumeração de janelas comuns exclui. A leitura usa [AccessibleObjectFromWindow](https://learn.microsoft.com/en-us/windows/win32/api/oleacc/nf-oleacc-accessibleobjectfromwindow) no processo do Shell, filtra filhos indisponíveis e lê nomes acessíveis. A consulta ocorre em segundo plano, ao abrir ou atualizar. O painel libera sua lista ao fechar. Os nomes da bandeja não são persistidos.

Antes de uma ação, o código verifica novamente o proprietário da barra, o índice, o rótulo e os limites. O controle recebe a posição do ponteiro e os eventos de pressionar e soltar no centro do item verificado. O botão esquerdo solicita a ação principal e o direito solicita o menu. O ponteiro físico permanece no lugar. A resposta depende do aplicativo. Se o item mudar, o usuário pode atualizar a lista. O atalho para as configurações da barra continua disponível quando a leitura falha.

O ícone é uma aproximação visual. Para rótulos compatíveis, o painel busca uma imagem local no Shell com base no nome de um processo da sessão. Para os demais, usa um símbolo ou inicial. A imagem não participa da decisão de qual aplicativo recebe o clique.

### Modo gamer

O monitor de janelas acompanha o primeiro plano em todos os monitores, inclusive com o dock desligado. GameMode combina o comando manual da sessão e a preferência automática. A camada temporária suspende as prévias, reduz efeitos, pausa as paisagens e desativa a apresentação da barra e suas leituras. O acesso explícito à Central ainda pode solicitar mídia. O código conserva o perfil ativo e os valores de movimento e pausa para o retorno.

O modo econômico altera a frequência das leituras periódicas e mantém relógio e mídia no ritmo original. A soma por motor da GPU reutiliza um dicionário e evita agrupar amostras com valor zero. A tela de preferências minimizada para de atualizar seu relógio e seus indicadores de diagnóstico.
