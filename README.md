# AetherDesktop · 0.9.0

Aplicativo WPF para personalizar a experiência do Windows. Esta versão inclui Central de controle, Launchpad, Aether Search, uma barra superior personalizável, um dock flutuante e preferências. O Explorer continua responsável pela área de trabalho e a barra do Windows fica visível por padrão.

## Dock e aplicativos em segundo plano

Com a posição vertical em **100%**, o dock encosta no limite inferior da área útil. Quando a própria Recuperação oculta a barra original na base, o dock aproveita essa faixa. Para voltar a uma posição flutuante, diminua o valor em **Preferências → Monitores → Dock**.

![Dock com acesso à bandeja à direita](docs/images/dock.png)

Clique na **seta à direita do +** para abrir **Em segundo plano**. O painel lê os itens da bandeja, incluindo os ocultos. Passe o ponteiro para ver o nome completo. O clique solicita a ação padrão do item e o botão direito ou Shift + F10 solicita o menu. Os comandos disponíveis dependem do aplicativo. Esc ou um clique fora fecha o painel. Use a seta circular para atualizar.

A lista inclui aplicativos que expõem ícones ao Windows. Os símbolos podem diferir dos originais. O painel usa imagens locais, símbolos do sistema ou iniciais. O rodapé abre as configurações da barra do Windows. Veja as [limitações](docs/COMPATIBILITY.md).

## Desempenho e modo gamer

Em **Preferências → Desempenho**, ative o modo gamer na sessão ou marque a opção automática. Ela acompanha o aplicativo em primeiro plano e também pode detectar vídeos e apresentações em tela cheia. A ativação manual tem prioridade. Em jogo, a barra e seus widgets são suspensos, o fundo animado pausa, as prévias param e o dock se oculta em tela cheia. Ao sair, as preferências anteriores voltam. O perfil Gamer continua disponível como visual salvo.

A leitura econômica dos indicadores vem ligada. CPU atualiza a cada dois segundos, rede e RAM a cada quatro, GPU e sensores térmicos a cada seis. Desative a opção para recuperar as frequências anteriores.

![Modo gamer e consumo durante os testes WPF](docs/images/performance.png)

## Personalização avançada

Em **Visão geral**, escolha uma área das preferências. Os indicadores medem o processo principal. Use **Aparência** para ajustar o tema, as cores, a transparência, o arredondamento e as animações. A página **Atalhos** reúne os comandos globais, incluindo **Ctrl + Alt + D** para alternar a visibilidade do dock nesta sessão.

![Preferências e indicadores](docs/images/overview.png)

- **Perfis** oferece Padrão, Produtividade, Minimalista e Gamer. Antes de experimentar, dê um nome ao visual atual e clique em **Salvar perfil**. Para voltar, clique em **Aplicar** na linha desse perfil. O Gamer pausa a paisagem e reduz efeitos e prévias. O modo gamer temporário fica em Desempenho.
- **Associar app** ativa um perfil temporário quando o executável escolhido está aberto. A última regra correspondente prevalece. Ao fechar todos os aplicativos associados, o visual manual retorna. O reconhecimento pode levar alguns segundos e depende do acesso ao processo.
- **Exportar atual** salva o visual em JSON. Inclui imagens personalizadas e posições. O arquivo de exportação exclui as regras de ativação, os atalhos e a lista de aplicativos fixados. Para importar com outro nome, digite-o antes de clicar em **Importar**.
- **Dock** permite substituir o ícone de um item fixado por uma imagem PNG, JPEG ou ICO e recuperar o original. O Launchpad reutiliza o ícone quando identifica o mesmo aplicativo.
- **Monitores** permite escolher uma tela por componente. Arraste o marcador para posicionar dock, barra, pesquisa e Central. Para reservar espaço para a barra, use 100% de largura e posicione-a no topo ou na base. O Launchpad ocupa a área útil e o fundo ocupa a tela escolhida.
- **Papéis de parede** oferece três cenas originais. A seleção mostra uma prévia. **Aplicar ao monitor** inicia o auxiliar de animação. **Pausar** congela a cena e **Parar** revela o fundo do Windows. A integração com o Explorer é experimental. Veja as [limitações](docs/COMPATIBILITY.md).

![Prévia de Sol de outono](docs/images/wallpapers.png)

## Segurança e recuperação

Extraia **a pasta inteira** e mantenha **AetherDesktop.exe**, **AetherDesktop.Recovery.exe** e **AetherDesktop.Wallpaper.exe** juntos. Execute o primeiro. O segundo monitora a janela principal de forma independente. Em **Preferências → Recuperação**, confira o estado da proteção e o atalho de emergência.

![Página de segurança e recuperação](docs/images/recovery.png)

- **Ctrl + Alt + R** solicita a restauração da barra original e o fechamento do AetherDesktop. O processo auxiliar registra o atalho. Se a janela estiver travada, o auxiliar consegue mostrar a barra enquanto aguarda a interface responder. Também é possível escolher outra combinação antes de ocultar a barra.
- **Ocultar a barra do Windows nesta sessão** exige um auxiliar conectado e um atalho registrado. A escolha dura apenas até o encerramento. Se o Explorer mudar ou o Windows voltar a exibir a barra, o aplicativo abre mão da ocultação. A ocultação automática do próprio Windows deve estar desligada para este recurso.
- **Iniciar com o Windows** cria um atalho do usuário atual para abrir as preferências minimizadas. Vem desligado. Se um início automático terminar de forma inesperada, novas tentativas ficam pausadas. Abra o aplicativo manualmente em modo seguro, verifique o problema e use **Liberar próxima inicialização** quando desejar retomar.
- A ocultação foi exercitada com duas janelas de teste em processos separados. A validação com reinício real do Explorer e múltiplos monitores físicos ainda está pendente. Para a primeira avaliação, mantenha a barra visível e confira o atalho.

### Comandos de recuperação

Execute na pasta extraída pelo PowerShell. A restauração também funciona enquanto a instância principal está aberta.

| Comando | Efeito |
| --- | --- |
| `.\AetherDesktop.exe --restore-taskbar` | Solicita que o Windows mostre a barra e encerra a instância de comando. |
| `.\AetherDesktop.Recovery.exe --restore-taskbar` | Faz a mesma restauração sem iniciar o aplicativo WPF. |
| `.\AetherDesktop.exe --safe-mode` | Com a instância anterior fechada, abre apenas a tela de recuperação, sem dock, barra superior, ocultação da barra original ou atalhos globais ativos. Permite desativar o início automático e restaurar a barra. |
| `.\AetherDesktop.exe --uninstall` | Prepara a remoção da edição portátil. Restaura a barra e remove o atalho de inicialização pertencente a esta cópia. Preserva os arquivos do aplicativo e os dados do usuário. |

## Central de controle

Clique no ícone de dois controles deslizantes no canto direito da barra superior ou pressione **Ctrl + Alt + C**. Em **Preferências → Central de controle**, você pode abrir o painel, trocar o atalho e restaurá-lo. Se a nova combinação estiver ocupada, a anterior permanece ativa.

![Central de controle com o cartão de mídia em repouso](docs/images/center.png)

| Ação | Como usar |
| --- | --- |
| Ajustar o volume | Arraste o controle ou use as setas. O alto-falante alterna entre silenciar e ativar o som. |
| Escolher a saída de áudio | Clique no nome da saída para abrir a página Som do Windows e escolher outro dispositivo. |
| Ajustar o brilho | Use o controle quando a tela expuser o brilho via WMI. Em outros monitores, abra os ajustes de tela. Alguns monitores externos exigem os botões físicos. |
| Usar Wi-Fi ou Bluetooth | Clique no cartão para ligar ou desligar quando o estado estiver disponível. A seta abre os ajustes de rede ou pareamento. Se aparecer **Configurar**, o cartão também abre esses ajustes. |
| Silenciar notificações | Clique em **Não perturbe** e escolha o modo no Assistente de foco do Windows 10. |
| Controlar mídia | Use anterior, reproduzir ou pausar e próxima conforme os recursos do player. O cartão acompanha a sessão de mídia escolhida pelo Windows. |

O indicador de conexão usa a classificação do Windows. Clique nele para abrir Rede e Internet. Esc e o X fecham o painel. Se você o abriu pelo ícone, afastar o ponteiro do ícone e do painel também o fecha. Ao abrir pelo teclado, o painel fica disponível mesmo com o ponteiro longe.

O atalho fica em `config\settings.json`, no campo opcional `centerShortcut`. A Central consulta os dispositivos ao abrir. As alterações no volume, no brilho e nas conexões afetam o próprio Windows e continuam valendo ao fechar o painel.

## Launchpad

Pressione **Ctrl + Alt + L**, clique nos quatro quadrados entre o símbolo A e a lupa do dock ou use **Preferências → Launchpad → Abrir Launchpad**. A grade ocupa a área útil do monitor escolhido, preservando a barra de tarefas do Windows. O dock do AetherDesktop volta ao fechar o painel.

![Launchpad com um conjunto de aplicativos do Windows e uma pasta de teste](docs/images/launchpad.png)

| Para | Como fazer |
| --- | --- |
| Encontrar e abrir | Digite parte do nome. A busca inclui o conteúdo das pastas e ignora acentos. Clique ou pressione Enter para abrir. Esc fecha o Launchpad. |
| Mudar de página | Use a roda do mouse, as setas laterais ou Page Up e Page Down. |
| Reordenar | Deixe a pesquisa vazia. Solte perto de uma borda do ícone de destino. Mantenha o arraste sobre uma seta lateral para mudar de página. Também é possível usar Ctrl + setas. |
| Criar uma pasta | Solte um aplicativo no centro de outro ou clique com o botão direito e escolha **Criar pasta**. |
| Editar uma pasta | Use o botão direito para renomear, mover um app para outra pasta ou desfazer a pasta. Dentro dela, use **Retirar da pasta** para devolver um app à grade. Backspace volta à grade sem alterar a pasta. Os programas instalados permanecem intactos. |
| Fixar no dock | Use o botão direito sobre um aplicativo e escolha **Fixar no dock**. O alfinete indica a fixação. A opção **Desafixar** remove o atalho. |
| Usar o teclado | Navegue pelas setas e abra o menu do item selecionado com Shift + F10 ou a tecla de menu. |
| Alterar o atalho | Selecione o campo nas preferências do Launchpad e pressione Ctrl + Shift ou Ctrl + Alt com uma letra ou Espaço. Um conflito mantém o último registro válido. |

O arquivo `config\launchpad.json` guarda nomes de pastas, ordem, identificadores locais e o atalho. Não move arquivos no disco. O catálogo é consultado sob demanda e pode levar até dois minutos para refletir alterações ao reabrir. Os aplicativos temporariamente ausentes preservam a posição para quando voltarem.

**Compatibilidade com edições anteriores.** Ao fixar um aplicativo por identificador do catálogo, o dock usa o esquema 3. Versões até 0.4.0 não reconhecem esse formato. Para voltar ao esquema 2, desafixe os aplicativos do catálogo pela 0.6.0 antes de abrir uma edição mais antiga. As fixações tradicionais por executável continuam disponíveis.

## Aether Search

Abra com **Alt + Espaço**, pela lupa do dock ou por **Preferências → Pesquisa → Abrir pesquisa**. Use ↑ e ↓ para navegar, Page Up e Page Down para avançar em grupos, Enter para escolher e Esc para fechar. Clicar fora também fecha. Ao selecionar um exemplo ou item recente, confira a consulta e pressione Enter para executar o resultado.

![Aether Search com sugestões em português](docs/images/search.png)

| Digite | Resultado |
| --- | --- |
| `app calculadora` ou `aplicativo bloco` | Aplicativos registrados no Windows. |
| `pasta Downloads` ou `folder documents` | Pastas e atalhos para diretórios pessoais. |
| `arquivo relatório.pdf` ou `file relatorio` | Documentos por nome. Ctrl + Enter revela o arquivo no Explorer. Executáveis, scripts e extensões fora da lista de documentos também são apenas revelados. |
| `config Bluetooth` ou `settings display` | Uma das 20 páginas de configurações cadastradas. |
| `250 * 1,15` | Mostra 287,5. Enter copia o resultado. Aceita ponto ou vírgula, parênteses, +, -, *, / e porcentagem. |
| `web previsão do tempo` | Ao escolher o resultado, abre a consulta no Google pelo navegador padrão. É a única busca com envio explícito à internet. |
| `desligar`, `reiniciar` ou `suspender` | Pede confirmação antes de qualquer ação. Também aceita shutdown, restart e sleep. |

Sem prefixo, a pesquisa combina fontes locais e prioriza correspondências exatas e iniciais. O Windows Search fornece os endereços de arquivos indexados. Uma busca complementar limitada cobre pastas pessoais quando o índice não responde ou ao filtrar arquivos e pastas. A cobertura depende do índice, dos locais acessíveis e dos limites da varredura.

Em **Pesquisa**, selecione o campo do atalho e pressione Ctrl + Alt ou Ctrl + Shift com uma letra ou Espaço. Um conflito mantém o atalho anterior. Se a combinação inicial já estiver ocupada, use a lupa e escolha outra. Enquanto registrado, Alt + Espaço abre a pesquisa no lugar do menu de janela padrão.

O histórico é opcional e vem desligado. Quando ligado, mantém até 20 consultas usadas e contagens de até 100 aplicativos no arquivo local `history\search.json`. Digitação sem abertura, consultas web e comandos de energia ficam de fora. Use **Limpar histórico** ou desligue a opção para remover o arquivo. O atalho e a opção de histórico ficam em `config\hotkeys.json`, com backup rotativo.

![Atalho e privacidade](docs/images/search-settings.png)

## Barra superior

![Barra com a mídia desativada e o relógio movido para a esquerda](docs/images/menu-bar.png)

Use o símbolo A do dock inferior para abrir as preferências. A barra superior exibe somente os indicadores. Clique em um deles para ver os detalhes. O painel se fecha ao sair com o ponteiro do indicador e do painel. A barra reserva temporariamente 32 DIPs no alto da tela principal. Desative **Mostrar barra superior** para devolver esse espaço e parar a coleta.

- Ajuste **Barra superior → Transparência do fundo** de 0% (opaco) a 100% (sem fundo). O padrão é 55%. A alteração é imediata e independente da opacidade do dock. Texto, ícones e painéis mantêm a opacidade original.
- Em **Barra superior**, ligue ou desligue cada widget e use as setas para mudar a ordem. O primeiro item da lista fica à esquerda. A ordem, a visibilidade e os oito interruptores ficam em `config\widgets.json`, com cópia anterior em `backups\widgets.json`.
- **Data e hora** abre um calendário mensal. Use as setas para navegar, clique em uma data para marcá-la e use **Hoje** para voltar.
- **Mídia** mostra título e artista quando o player fornece esses dados ao Windows. Os botões de faixa anterior, reproduzir ou pausar e próxima faixa dependem dos comandos autorizados pelo player. Desative o widget para ocultar os títulos.
- **CPU, GPU, RAM, rede e bateria** mostram dados locais. A primeira taxa depende de duas amostras. O tráfego pode incluir adaptadores virtuais. A ausência de bateria é identificada.
- **Temperaturas** mostra a temperatura da CPU quando publicada pelo LibreHardwareMonitor via WMI. Sem essa leitura, a barra prioriza a zona térmica mais quente do Windows e, em seguida, a GPU. Clique para conferir as zonas e os componentes separadamente. A indicação **Em repouso** aparece quando a NVIDIA informa que a GPU está desligada. A atualização ocorre a cada 3 segundos. Nenhum driver é instalado.

![Painel de temperaturas do notebook](docs/images/temperatures.png)

![Preferências da barra](docs/images/widget-settings.png)

![Calendário](docs/images/calendar.png) ![Memória física](docs/images/ram.png)

## Dock



![Preferências do dock em português](docs/images/dock-settings.png)

### Recursos do dock

- **Prévia ao passar o mouse.** Deixe o ponteiro sobre um aplicativo aberto por 500 ms e clique na janela desejada. As setas percorrem grupos grandes. Uma janela minimizada mostra seu título e pode ser restaurada. Conteúdo protegido pode não aparecer.
- **Ampliação.** O ícone sob o ponteiro e os dois vizinhos de cada lado crescem suavemente. O Windows pode desativar a transição animada.
- **Ocultação opcional.** Ative **Ocultar ao sair do dock** na página Dock. Após 900 ms fora da faixa, ela se recolhe. Leve o ponteiro ao centro inferior da área de trabalho para trazê-la de volta. **Mostrar dock nesta sessão** desliga a faixa inteira, inclusive a revelação pela borda.
- **Tela cheia.** O dock some por padrão quando o aplicativo em primeiro plano ocupa a tela principal inteira. Para mudar isso, desmarque **Ocultar em tela cheia**.
- **Atenção.** Quando o Windows repassa um pedido de atenção de uma janela, aparece um ponto âmbar até a ativação. O número no ícone continua sendo a quantidade de janelas.
- O painel Dock permite alternar cada efeito e ajustar o atraso de prévia de 200 a 1500 ms. Essas opções e a ordem são salvas no computador.

## Usar o dock

- **Minimize as preferências** para deixar o dock disponível. O ícone do Aether reabre a janela. O X das preferências encerra o programa.
- Na primeira abertura, os executáveis disponíveis do Explorer, Bloco de Notas e Paint são fixados. Use **+** ou arraste um .exe de um disco local fixo para adicionar outro aplicativo em que confie. A fixação não abre o arquivo.
- Clique para abrir um aplicativo, ativar sua janela, minimizar a que estiver em primeiro plano ou escolher entre várias janelas. O ponto marca execução e o número indica janelas agrupadas. A linha vertical entre os grupos separa fixados e temporários.
- Clique com o botão direito para escolher uma janela, iniciar outra instância quando possível ou alterar a fixação. O botão do meio solicita uma nova instância.
- Arraste um ícone dentro do dock para fixar ou reordenar. Solte pelo menos 24 DIPs fora da janela para desafixar. Na página **Dock**, use as setas para reordenar sem arrastar. A opção de visibilidade manual vale apenas até sair.
- Use a roda do mouse se a faixa de ícones ultrapassar o espaço disponível. Aplicações protegidas, empacotadas ou sem executável utilizável podem permitir somente seleção de janela. Não há suporte a atalhos .lnk, argumentos ou URLs nesta etapa.

## Usar a edição portátil

1. Feche a versão anterior pelo X das preferências. Extraia o pacote inteiro em uma pasta local e abra **AetherDesktop.exe**. A edição win-x64 inclui o .NET Desktop 10.0.16. Dispensa instalador, conta, rede e privilégios administrativos. É uma compilação de avaliação sem assinatura digital.
2. Em **Aparência**, escolha o tema e a cor. Mova o controle de opacidade para comparar o cartão do relógio sobre a paisagem. O dock também acompanha tema, destaque e opacidade sobre uma camada de contraste.
3. Em **Idioma**, alterne entre português brasileiro e inglês. O salvamento é automático. **Restaurar padrões** também redefine o idioma conforme o sistema.
4. Feche pelo X ou Alt+F4. Uma segunda execução termina se a primeira ainda estiver aberta. Para retirar a edição portátil, feche o programa, execute o comando de preparação para remoção acima, confira o estado da barra e depois remova a pasta extraída. Os dados do usuário ficam separados.

O teste local ocorreu no Windows 10 Home 22H2 x64, build 19045.6466. Consulte [compatibilidade e limites de suporte](docs/COMPATIBILITY.md) antes de distribuir.

## Compilar e testar

Use o [SDK .NET 10 x64 para Windows](https://dotnet.microsoft.com/download/dotnet/10.0). O SDK inclui o runtime WPF. A primeira restauração usa NuGet.org. Para o teste de integração use uma sessão gráfica Windows com DWM ativo. No PowerShell, na raiz do repositório, execute:

```powershell
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:TESTINGPLATFORM_TELEMETRY_OPTOUT = '1'
dotnet restore AetherDesktop.sln --locked-mode
dotnet build AetherDesktop.sln -c Release --no-restore
dotnet test --solution AetherDesktop.sln -c Release --no-build
dotnet run --project src/AetherDesktop.App -c Release --no-build
```

Para reproduzir o pacote local, publique os três projetos. Renomeie AetherDesktop.App.exe para AetherDesktop.exe e mantenha AetherDesktop.Recovery.exe e AetherDesktop.Wallpaper.exe ao lado. Inclua a licença, os avisos de terceiros e docs/licenses ao distribuir. A compressão permanece no ZIP externo. Essa configuração reduziu a memória residente nas [medições locais](docs/TESTING.md). Após publicar, restaure novamente a solução no modo bloqueado antes de usar --no-restore.

```powershell
dotnet publish src/AetherDesktop.Wallpaper -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=false -p:DebugType=None -p:NuGetLockFilePath=obj/portable.lock.json -o artifacts/win-x64
dotnet publish src/AetherDesktop.Recovery -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=false -p:DebugType=None -p:NuGetLockFilePath=obj/portable.lock.json -o artifacts/win-x64
dotnet publish src/AetherDesktop.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=false -p:DebugType=None -p:NuGetLockFilePath=obj/portable.lock.json -o artifacts/win-x64
```

## Dados e diagnóstico

Os arquivos ficam em `%LOCALAPPDATA%\AetherDesktop\`. O aplicativo lê `config\settings.json`, conserva a versão anterior em `backups\settings.json` e registra eventos em `logs\`. Os caminhos e a ordem dos fixados ficam em `config\dock.json`, com o estado anterior em `backups\dock.json`. O esquema v2 do dock importa as fixações da 0.1.0. A partir da 0.5.0, as fixações do catálogo também podem usar o esquema 3. A versão antiga entra em modo de leitura se encontrar o formato novo. Para voltar ao formato antigo, preserve a cópia da v1 antes de fazer outras alterações, pois o backup é rotativo. Não compartilhe seus arquivos pessoais de configuração. Se houver erro de gravação, confira espaço e permissões antes de sair. Se o arquivo tiver um esquema mais recente, a edição fica desativada. Preserve o arquivo e use uma versão compatível do aplicativo.

## Guia do projeto

- [Estado atual](docs/PROGRESS.md) · [Histórico](CHANGELOG.md) · [Testes](docs/TESTING.md)
- [Requisitos](docs/REQUIREMENTS.md) · [Roadmap](docs/ROADMAP.md) · [Backlog](docs/BACKLOG.md)
- [Arquitetura](docs/ARCHITECTURE.md) · [Interface](docs/UI-UX.md) · [Instruções de desenvolvimento](AGENTS.md)
- [Licença MIT](LICENSE) · [Dependências e créditos](THIRD-PARTY-NOTICES.md)
