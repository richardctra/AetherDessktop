# Compatibilidade · 13/12/2026

## Decisão sobre o runtime

O [.NET 10 é LTS](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) até 14/11/2028 conforme a política publicada. A [matriz do .NET 10](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md#windows) não inclui Windows 10 Home 22H2. O [suporte regular ao Windows 10 Home e Pro](https://learn.microsoft.com/en-us/lifecycle/products/windows-10-home-and-pro) terminou em 14/10/2025. Não se presume cobertura por atualizações estendidas.

Foi mantido o .NET 10 pedido pelo projeto porque o aplicativo compilou, executou e renderizou WPF no computador alvo. Esta é uma evidência local de funcionamento. O suporte oficial da combinação e a compatibilidade com futuras atualizações não estão garantidos. Revalidar cada atualização de runtime e definir a matriz pública antes de uma distribuição estável.

## Ambiente e evidências

| Item | Verificação |
| --- | --- |
| Computador | Windows 10 Home 22H2 x64, build 19045.6466 |
| Instalação prévia x64 | Nenhum SDK. Microsoft.NETCore.App 3.1.28 e 8.0.14, sem Desktop Runtime 10 global |
| Ferramentas | Git 2.49.0, PowerShell 7.7.0, winget. gh, MSBuild autônomo, Inno Setup e NuGet CLI ausentes do PATH |
| SDK em pasta isolada | [SDK oficial](https://dotnet.microsoft.com/download/dotnet/10.0) 10.0.405 win-x64 verificado por SHA-512 contra os [metadados](https://dotnetcli.blob.core.windows.net/dotnet/release-metadata/10.0/releases.json). MSBuild 18.9.25 e Microsoft.WindowsDesktop.App 10.0.16 |
| Execução | Janela WPF testada em STA e renderizada nos dois temas. Executável independente abriu, respondeu, recusou instância duplicada e saiu com código 0 |

## Limites da validação

- Windows 11, demais edições do Windows 10, múltiplos monitores, telas pequenas e transições de DPI não foram ensaiados. O manifesto solicita PerMonitorV2.
- O efeito de vidro usa apenas elementos da própria janela. Desfoque do desktop pelo DWM, miniaturas protegidas/minimizadas, notificações e identificação avançada por janela ainda exigem experimentos.
- Áudio, brilho, Wi-Fi, Bluetooth, foco, sensores, mídia, wallpapers e tela cheia ficam nas respectivas etapas. Avaliar APIs públicas, permissões e disponibilidade por hardware. Encaminhar às configurações do Windows quando apropriado.
- Suspensão, retomada, reinício do Explorer, detecção de travamento e recuperação ainda não foram testados. Esta versão não altera a barra original nem inicia com o Windows.
- Há amostras locais de consumo e abertura em [TESTING.md](TESTING.md). FPS e estabilidade prolongada continuam pendentes. O pacote de avaliação não tem assinatura Authenticode.

## Histórico do dock 0.1.0

- Validado com janelas Win32/WPF normais no monitor principal. O teste portátil encontrou o dock 4 pixels acima do limite inferior da área disponível e a barra visível. Não foi testada a passagem entre monitores.
- A verificação de identidade usa [GetApplicationUserModelId](https://learn.microsoft.com/windows/win32/api/appmodel/nf-appmodel-getapplicationusermodelid) por processo e caminho completo. Ainda não lê identificadores específicos de cada janela. Perfis de navegador com o mesmo executável podem se agrupar. Aplicações empacotadas, protegidas e hosts compartilhados podem usar ícone genérico e oferecer apenas seleção. A seleção de janelas está sujeita às [restrições do Windows](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-setforegroundwindow).
- Fixação limitada a executáveis .exe em discos fixos, sem parâmetros, atalhos, links simbólicos de arquivo nem caminhos UNC. O ícone vem do executável. Aplicativos de instância única decidem o que fazer com novas solicitações.
- Não há execução de texto digitado, inicialização no login, recuperação auxiliar, miniaturas DWM, ampliação, badges de notificações ou ocultação automática nesta versão. A cor do vidro é aplicada sobre uma camada de contraste no dock.

## Dock 0.2.0

O aplicativo usa [miniaturas do DWM](https://learn.microsoft.com/windows/win32/api/dwmapi/nf-dwmapi-dwmregisterthumbnail) entre janelas de nível superior. Uma janela minimizada usa um cartão de texto. O serviço respeita a afinidade de exibição quando legível. [GetWindowDisplayAffinity](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-getwindowdisplayaffinity) tem limitações. Dependendo da aplicação, o compositor pode devolver uma imagem preta ou estática mesmo após registro bem-sucedido. Não há tentativa de contornar a proteção.

[RegisterShellHookWindow](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-registershellhookwindow) é documentada com ressalva de que pode mudar ou desaparecer. Foi isolada para observar somente pedidos de atenção HSHELL_FLASH, sem acesso a notificações pessoais. Se o registro falhar, o controle fica indisponível com uma explicação. Uma notificação que não pede atenção à janela pode não produzir sinal.

A tela cheia foi validada com janela WPF sem moldura no monitor principal. Jogos exclusivos, áreas de trabalho virtuais, aplicativos elevados, DRM e escalas diferentes entre monitores ainda não foram validados. Grupos de perfil separados dependem dos identificadores publicados pelo aplicativo. A fixação salva apenas o caminho do executável e não recria argumentos de perfil.

## 0.3.0 · 13/12/2026

No Windows 10 Home 22H2 x64 deste ensaio, GetSystemTimes, frequência, memória física, PDH, contadores de rede e consulta da sessão de mídia funcionaram. O sistema reportou alimentação externa e ausência de bateria. O computador possui Intel HD Graphics 4600 e NVIDIA GeForce GTX 960M. Os contadores PDH funcionaram mesmo sem a classe WMI de desempenho gráfico consultada no diagnóstico.

- A taxa de GPU considera o motor com maior uso. Memória dedicada e compartilhada podem abranger vários adaptadores. A temperatura de GPU vem do primeiro dispositivo NVIDIA detectado ou do maior valor disponível no provedor WMI. Em sistemas híbridos esses dados podem representar dispositivos diferentes. A leitura de um driver pode ativar uma GPU dedicada.
- A consulta NVML inicial da GeForce GTX 960M devolveu 0 °C. A correção usa [NVAPI](https://docs.nvidia.com/nvapi/group__gputhermal.html) e conseguiu medir 70 °C e 72 °C com a GPU ativa. Quando o driver indicou [NVAPI_GPU_NOT_POWERED](https://github.com/NVIDIA/nvapi/blob/main/nvapi_lite_common.h), a interface passou a indicar repouso. NVML e o provedor WMI continuam disponíveis para outros casos.
- O contador térmico do Windows disponibilizou TZS0 e TZS1. Os nomes fornecidos pelo firmware não identificam de forma confiável qual componente está em cada zona. A leitura dedicada de CPU continua dependente de um provedor WMI compatível, ausente nesta máquina. Não foram instalados drivers ou serviços.
- Frequência é informada pelo sistema e pode permanecer constante. As taxas de rede incluem interfaces virtuais e podem contabilizar o mesmo tráfego mais de uma vez. Não indicam velocidade contratada ou alcance da internet.
- A mídia depende de uma sessão que exponha controles do Windows. Players sem integração ou com controles restritos podem ocultar dados ou impedir comandos. A consulta à sessão foi exercitada sem modificar a reprodução em andamento.
- A faixa usa o monitor principal. Ainda faltam ensaios com mudanças de DPI, reinício do Shell, perda do driver, sessões prolongadas, suspensão e jogos exclusivos. A reserva da área vale apenas enquanto a faixa estiver registrada.

## 0.4.0 · Pesquisa

No notebook de teste, o Windows Search estava ativo e a pasta de aplicativos do Shell devolveu 231 itens. Funcionaram a leitura COM do catálogo, a consulta do índice de arquivos e a abertura do Bloco de Notas. A primeira montagem do catálogo pode levar alguns segundos.

A cobertura depende das pastas indexadas, permissões, atalhos válidos e diretórios acessíveis. A alternativa limitada consulta Área de Trabalho, Documentos, Downloads sob o perfil, Imagens, Música e Vídeos. Downloads redirecionados, conteúdo somente na nuvem, compartilhamentos e locais fora das áreas indexadas podem faltar. Algumas páginas de configurações variam por edição e política. Um aplicativo pode recusar a abertura pelo Shell. O atalho inicial pode estar ocupado por outro programa e modifica a função normal de Alt + Espaço apenas durante o registro.

O Windows ou a política de energia pode negar os comandos de suspensão e desligamento. Não se eleva o aplicativo para contornar uma recusa. Não houve teste de transição de energia real nem abertura de um site com uma pesquisa.

## Launchpad · 0.5.0

A primeira edição ocupa a área útil do monitor principal. Preserva a barra de tarefas do Windows e o espaço reservado pela barra superior. Validar outros monitores, escalas e leitores de tela. O conjunto de aplicativos depende do catálogo exposto pelo Windows ao usuário atual. Um item sem ícone pode exibir apenas sua inicial. Os aplicativos ausentes voltam à posição anterior se mantiverem o mesmo identificador.

Com aplicativos do catálogo fixados, o dock usa o esquema 3. Para voltar à 0.4.0 com o dock editável, desafixe esses itens na 0.5.0 e encerre normalmente. O dock volta ao esquema 2 quando restam apenas fixações tradicionais. A organização do Launchpad é independente.

A medição após usar a pesquisa e o Launchpad registrou 259,51 MiB residentes, acima da meta de 150 MB. Consulte [o ensaio e seus limites](TESTING.md).

## Central de controle · 0.6.0

O portátil x64 foi executado no Windows 10 Home 22H2, build 19045.6466. O sistema informou o nível de volume, o nome da saída, o brilho e uma sessão de mídia. O painel solicita a permissão de rádio somente após uma ação explícita.

A enumeração de rádios devolveu zero itens na máquina de teste. Wi-Fi e Bluetooth oferecem **Configurar** nesse caso. Esse resultado não determina se há adaptadores físicos instalados. A página de Wi-Fi pode ficar indisponível em sistemas sem adaptador compatível. A página Rede e Internet também é acessível pelo indicador de conexão.

A seleção da saída de som e o modo Não perturbe dependem dos ajustes do próprio Windows. O suporte direto a brilho depende do provedor WMI e de uma única tela ativa nesse provedor. Monitores externos podem oferecer ajuste apenas nos comandos físicos. O nome da saída e o estado de conexão podem levar alguns segundos para atualizar. A abertura da Central não solicita permissão administrativa, não inicia serviços manualmente nem troca dispositivos por conta própria.

A versão 0.5.0 pode descartar o novo campo de atalho ao salvar novamente as preferências. O atalho volta ao padrão se o campo estiver ausente. Para testar versões antigas, observe também a orientação sobre as fixações do dock na seção anterior.

O portátil final registrou 206,12 MiB de memória residente após a pesquisa e a Central, acima da meta de 150 MB. Consulte [as condições dos ensaios](TESTING.md).

## Integração e recuperação · 0.7.0

Mantenha os executáveis x64 da mesma versão juntos. A ausência do auxiliar, um conflito de atalho ou falha de conexão impedem a ocultação. O modo seguro usa o idioma do sistema e dispensa a carga dos módulos normais. O início automático requer acesso à pasta Startup do usuário e à automação do Windows Script Host para atalhos. Políticas da máquina podem impedir essa operação.

A identificação das barras depende das classes de janela do Explorer no Windows 10. Essas classes podem mudar. A ocultação apenas muda a visibilidade das janelas e não garante reaproveitamento do espaço reservado pelo Shell. A barra pode reaparecer por decisão do Windows. O programa não insiste em ocultá-la nesse caso. Se a interface principal e o auxiliar forem encerrados simultaneamente, use o comando independente --restore-taskbar. A operação depende da presença de um Shell funcional.

A bancada confirmou a recuperação entre processos em duas janelas descartáveis. A ocultação das barras reais, reinício efetivo do Explorer, logon automático e dispositivos com mais de um monitor físico permanecem pendentes. Consulte [resultados e limites dos ensaios](TESTING.md).

## Personalização · 0.8.0

O pacote x64 inclui AetherDesktop.exe, AetherDesktop.Recovery.exe e AetherDesktop.Wallpaper.exe na mesma pasta. As paisagens são opcionais. A seleção do monitor foi exercitada em uma tela de 1920 × 1080 a 100%. Ainda é necessário validar monitores físicos adicionais com DPI diferente, origem negativa, troca da tela principal e reconexão.

A prévia e a troca de cenas foram testadas isoladamente. A camada de fundo depende de uma convenção interna do Explorer e pode ficar indisponível em outras versões ou configurações do Windows. Consulte a [decisão de arquitetura](ARCHITECTURE.md). Se o host não estiver disponível, use **Parar**. O modo seguro continua disponível. Processos protegidos podem impedir a ativação automática de um perfil.

## Dock e bandeja · 0.9.0

O painel foi verificado na bandeja do Windows 10 22H2. É possível que outros shells ou versões do Windows usem uma estrutura diferente. Aplicativos com ícones dinâmicos podem mudar de rótulo entre a abertura e o clique. Atualize a lista em caso de falha. Um aplicativo que só responde a um gesto próprio pode exigir o uso da bandeja nativa.

O modo automático detecta cobertura da tela pela janela em primeiro plano. Vídeos e apresentações também podem ativá-lo. A opção vem desligada e o modo manual vale até o encerramento. Ainda falta validar jogos exclusivos, DPI misto e a borda física com a ocultação ativa em bancada dedicada.
