# AetherDesktop — Requisitos do produto

> Especificação original, seções 1 a 16. Para o escopo efetivamente implementado, consulte [PROGRESS.md](PROGRESS.md).

Atue como um engenheiro de software sênior, especializado em C#, WPF, arquitetura de software, interfaces desktop, Win32 API e integração com o sistema operacional Windows.

Quero que você desenvolva um aplicativo chamado **AetherDesktop**, inspirado no Glassline e na experiência de utilização do macOS, porém destinado ao Windows 10.

O objetivo é criar uma interface alternativa moderna, fluida, personalizável e funcional para o Windows, sem substituir permanentemente o Explorer ou modificar arquivos originais do sistema operacional.

Você será responsável por auxiliar na arquitetura, implementação, testes, documentação, correção de bugs e evolução do projeto.

## 1. Definições oficiais

- Nome: AetherDesktop.
- Sistema operacional principal: Windows 10 22H2, 64 bits.
- Possibilidade de suporte futuro ao Windows 11.
- Estilo visual: inspirado no macOS, com glassmorphism.
- Licença do código próprio: MIT.
- Idiomas: português brasileiro e inglês.
- Inicialização automática com o Windows após a configuração inicial.
- Barra de tarefas original oculta enquanto o AetherDesktop estiver ativo, após validação do mecanismo de recuperação.
- Aplicativo gratuito e open source.
- Funcionamento totalmente local.
- Nenhuma conta obrigatória.
- Nenhuma conexão com a internet obrigatória.
- Nenhuma telemetria por padrão.
- Prioridade para desempenho, estabilidade, segurança e qualidade visual.

## 2. Tecnologias

Utilize preferencialmente:

- C#.
- WPF.
- XAML.
- .NET 10 LTS, desde que a compatibilidade prática com Windows 10 22H2 seja validada. Caso seja necessário utilizar outra versão, apresente a justificativa.
- Arquitetura MVVM.
- CommunityToolkit.Mvvm.
- Microsoft.Extensions.DependencyInjection.
- Win32 API.
- DWM API.
- WinRT.
- NAudio.
- LibreHardwareMonitor.
- System.Text.Json.
- Serilog.
- xUnit.
- Git e GitHub.
- GitHub Actions.
- Inno Setup.

Antes de instalar dependências, verifique sua compatibilidade, necessidade, manutenção e licença.

Não utilize Electron, aplicações web embarcadas ou tecnologias desnecessariamente pesadas para a interface principal.

## 3. Funcionalidades obrigatórias do produto final

### 3.1. Dock

Desenvolva um dock flutuante inspirado no macOS contendo:

- Aplicativos fixados.
- Identificação de programas abertos.
- Pré-visualização de janelas em tempo real.
- Animação de ampliação ao passar o mouse.
- Ocultação automática.
- Notificações e indicadores nos ícones, quando suportados.
- Arrastar e reorganizar ícones.
- Agrupamento de múltiplas janelas de um aplicativo.
- Separação visual entre aplicativos fixados e temporariamente abertos.
- Menus de contexto.
- Personalização de ícones.
- Indicadores discretos de aplicativos em execução.

Comportamentos:

- Clicar em aplicativo fechado deverá abri-lo.
- Clicar em aplicativo aberto deverá restaurar, ativar ou minimizar sua janela, conforme o estado atual.
- Aplicativos com várias janelas deverão apresentar opções de seleção.
- Passar o mouse deverá ampliar suavemente os ícones próximos.
- Permanecer sobre um aplicativo aberto deverá mostrar suas pré-visualizações.
- Clicar com o botão direito deverá abrir um menu de contexto.
- Clicar com o botão do meio deverá abrir uma nova instância, quando suportado.
- Arrastar aplicativos deverá permitir reorganização e fixação.
- Arrastar um aplicativo para fora do dock deverá permitir desafixá-lo.
- Aproximar o mouse da borda correspondente deverá revelar o dock quando oculto.
- Jogos e aplicações em tela cheia deverão ocultar o dock conforme as preferências do usuário.

Utilize APIs como EnumWindows, GetWindowText, GetWindowThreadProcessId, SetWinEventHook, ShowWindow, SetForegroundWindow e DwmRegisterThumbnail quando apropriado.

Utilize AppUserModelID e outros identificadores adequados para agrupar aplicativos corretamente, sem depender exclusivamente do nome do processo.

### 3.2. Barra superior — Menu Bar

Crie uma barra superior inspirada no macOS, contendo:

- Menu principal do AetherDesktop.
- Monitoramento de CPU.
- Monitoramento de GPU.
- Monitoramento de memória RAM.
- Temperaturas dos componentes.
- Data e horário.
- Calendário interativo.
- Controles de mídia.
- Indicadores de rede.
- Indicadores de bateria.
- Widgets personalizáveis.

Os widgets deverão permitir ativação, desativação e reorganização.

Ao clicar em um widget, deverá ser exibido um painel com informações detalhadas.

Exemplos:

- CPU: utilização, frequência e temperatura.
- GPU: utilização, memória e temperatura.
- RAM: memória utilizada, disponível e total.
- Rede: conexão, velocidade de download e upload.
- Bateria: porcentagem e estado de carregamento.
- Calendário: visualização mensal.
- Mídia: informações da reprodução atual.

Evite consultas constantes e desnecessárias ao sistema.

Intervalos iniciais sugeridos:

- CPU: 1 segundo.
- GPU: 2 segundos.
- RAM: 2 segundos.
- Temperaturas: 3 segundos.
- Rede: 2 segundos.
- Bateria: 30 segundos ou atualização por evento.
- Horário: 1 minuto.
- Mídia: atualização por evento.

Widgets desativados não deverão realizar monitoramento desnecessário.

### 3.3. Aether Search

Desenvolva uma ferramenta de pesquisa inteligente semelhante ao Spotlight do macOS e ao Raycast.

Funcionalidades:

- Pesquisa de aplicativos.
- Pesquisa de arquivos.
- Pesquisa de pastas.
- Pesquisa de configurações do Windows.
- Histórico de pesquisas.
- Calculadora integrada.
- Atalhos de teclado personalizáveis.
- Ordenação por relevância.
- Priorização de aplicativos utilizados frequentemente.
- Navegação completa pelo teclado.
- Comandos especiais em português e inglês.

Exemplos de pesquisas:

- Chrome: localizar e abrir o aplicativo.
- Bluetooth: localizar configurações.
- Downloads: localizar a pasta.
- relatorio.pdf: localizar arquivos.
- 250 * 1.15: calcular o resultado.
- app chrome: pesquisar aplicativos.
- file relatório: pesquisar arquivos.
- folder documentos: pesquisar pastas.
- config bluetooth: pesquisar configurações.
- web inteligência artificial: realizar pesquisa na internet.
- shutdown ou desligar: desligamento mediante confirmação.
- restart ou reiniciar: reinicialização mediante confirmação.
- sleep ou suspender: suspensão do computador.

Utilize provedores de pesquisa independentes e uma interface ISearchProvider.

As consultas deverão ser assíncronas, canceláveis e possuir debounce.

Utilize o Windows Search quando disponível, evitando desenvolver um indexador pesado desnecessariamente.

Nunca execute arbitrariamente o texto digitado pelo usuário como comando de terminal.

### 3.4. Launchpad

Desenvolva um menu de aplicativos em tela cheia inspirado no macOS.

Funcionalidades:

- Listagem de aplicativos instalados.
- Organização em grade.
- Múltiplas páginas.
- Pesquisa instantânea.
- Criação de pastas.
- Reorganização por arraste.
- Fixação de aplicativos no dock.
- Fundo transparente ou desfocado.
- Animações de abertura e fechamento.

O Launchpad deverá fechar automaticamente ao pressionar Esc ou abrir um aplicativo.

Compartilhe o mesmo catálogo de aplicativos entre Dock, Launchpad e Aether Search.

### 3.5. Central de controle

Desenvolva um painel semelhante à central de controle do macOS, acessível pela barra superior.

Funcionalidades:

- Controle de volume.
- Controle de brilho.
- Controle de Wi-Fi.
- Controle de Bluetooth.
- Seleção de dispositivos de áudio.
- Modo não perturbe.
- Controles de reprodução de música.
- Informações da mídia em reprodução.
- Indicadores de conectividade.

Utilize APIs públicas e documentadas sempre que possível.

Caso uma funcionalidade não possa ser controlada diretamente de maneira confiável no Windows 10, apresente uma opção para abrir a configuração correspondente do Windows.

Não simule funcionalidades inexistentes com botões que não executam nenhuma ação.

### 3.6. Personalização

Implemente:

- Temas claros e escuros.
- Efeito de vidro e desfoque.
- Transparência configurável.
- Bordas arredondadas.
- Wallpapers animados.
- Personalização de ícones.
- Posicionamento livre dos componentes.
- Suporte a múltiplos monitores.
- Perfis de personalização.
- Modo gamer.
- Configuração da intensidade das animações.
- Configuração das cores de destaque.
- Configuração do tamanho dos componentes.
- Importação e exportação de perfis.
- Restauração das configurações padrão.

Os wallpapers animados deverão funcionar em um processo separado para permitir suspensão e encerramento independentes.

## 4. Identidade visual e experiência do usuário

O aplicativo deverá parecer parte integrante do sistema operacional, e não apenas uma janela comum aberta sobre o desktop.

Utilize como referências visuais:

- Dock do macOS.
- Menu Bar do macOS.
- Spotlight.
- Raycast.
- Launchpad.
- Control Center do macOS.
- Glassmorphism.
- Interfaces minimalistas modernas.

Não copie logotipos ou recursos proprietários da Apple. Desenvolva uma identidade própria para o AetherDesktop.

Configuração visual inicial:

- Tema escuro.
- Fonte Segoe UI.
- Cor de destaque azul violeta: #818CF8.
- Opacidade base: 55%.
- Arredondamento: 21 unidades independentes de dispositivo.
- Tamanho base dos ícones do dock: 34 unidades.
- Dock inferior centralizado.
- Barra superior ativada.
- Altura inicial da barra superior: 30 unidades.
- Duração padrão das animações: 200 ms.
- Atraso das pré-visualizações: 500 ms.
- Ícones originais dos aplicativos instalados.
- Ícones da interface minimalistas e consistentes.
- Sombras suaves.
- Transparências elegantes.
- Animações naturais.

Esses valores são padrões iniciais, não limitações.

O usuário deverá conseguir alterar todas as propriedades visuais relevantes.

Implemente suporte adequado a DPI, escalonamento de tela e diferentes resoluções.

## 5. Tela de configurações

Crie uma interface moderna com navegação lateral e as seguintes categorias:

- Visão geral.
- Aparência.
- Dock.
- Barra superior.
- Widgets.
- Aether Search.
- Launchpad.
- Central de controle.
- Wallpapers.
- Monitores.
- Atalhos.
- Perfis.
- Desempenho.
- Idioma.
- Inicialização.
- Segurança e recuperação.
- Sobre.

As alterações deverão ser aplicadas em tempo real sempre que possível.

Inclua opções para restaurar padrões, exportar configurações e visualizar informações de diagnóstico.

## 6. Configuração inicial

Crie um assistente de primeiro acesso.

Etapas:

1. Apresentação do AetherDesktop.
2. Escolha de idioma.
3. Escolha do tema.
4. Configuração inicial do dock.
5. Configuração da barra superior.
6. Escolha dos aplicativos fixados.
7. Configuração de inicialização automática.
8. Apresentação do atalho de emergência.
9. Explicação sobre a ocultação da barra original.
10. Finalização.

Não oculte a barra original antes que a configuração inicial e as verificações de segurança sejam concluídas.

## 7. Atalhos de teclado

Atalhos iniciais:

- Alt + Espaço: Aether Search.
- Ctrl + Alt + L: Launchpad.
- Ctrl + Alt + D: exibir ou ocultar dock.
- Ctrl + Alt + C: central de controle.
- Ctrl + Alt + G: modo gamer.
- Ctrl + Alt + R: restaurar interface original.
- Esc: fechar o painel ativo.

Todos os atalhos do AetherDesktop deverão ser personalizáveis.

Detecte conflitos no registro de atalhos e apresente alternativas.

Preserve os atalhos essenciais do Windows, como Alt + Tab e Ctrl + Shift + Esc.

## 8. Perfis de personalização

Implemente quatro perfis iniciais:

### Padrão

- Dock.
- Barra superior.
- Widgets.
- Transparências.
- Animações.

### Produtividade

- Atalhos.
- Indicadores de desempenho.
- Pesquisa rápida.
- Menos distrações.

### Minimalista

- Dock ocultável.
- Relógio.
- Poucos widgets.
- Interface reduzida.

### Gamer

- Suspensão de wallpapers animados.
- Suspensão de animações.
- Redução dos efeitos de transparência.
- Desativação de pré-visualizações.
- Redução do monitoramento.
- Ocultação dos componentes durante jogos.

Permita criar perfis personalizados.

Permita configurar a ativação automática de perfis ao abrir aplicativos específicos.

Ao encerrar o aplicativo associado, restaure o perfil anterior quando apropriado.

## 9. Arquitetura do software

Utilize um monólito modular com MVVM, injeção de dependências e separação clara de responsabilidades.

Estrutura planejada:

```text
AetherDesktop/
├── src/
│   ├── AetherDesktop.App/
│   │   ├── Modules/
│   │   │   ├── Dock/
│   │   │   ├── MenuBar/
│   │   │   ├── Search/
│   │   │   ├── Launchpad/
│   │   │   ├── ControlCenter/
│   │   │   ├── Settings/
│   │   │   └── Onboarding/
│   │   ├── Controls/
│   │   ├── Themes/
│   │   ├── Assets/
│   │   ├── Resources/
│   │   ├── App.xaml
│   │   └── App.xaml.cs
│   ├── AetherDesktop.Core/
│   │   ├── Models/
│   │   ├── Interfaces/
│   │   ├── Services/
│   │   ├── Events/
│   │   └── Enums/
│   ├── AetherDesktop.Windows/
│   │   ├── Native/
│   │   ├── WindowManagement/
│   │   ├── Shell/
│   │   ├── Hardware/
│   │   ├── Audio/
│   │   ├── Network/
│   │   ├── Notifications/
│   │   ├── Search/
│   │   └── Displays/
│   ├── AetherDesktop.Infrastructure/
│   │   ├── Configuration/
│   │   ├── Persistence/
│   │   ├── Logging/
│   │   └── Cache/
│   ├── AetherDesktop.Wallpaper/
│   └── AetherDesktop.Recovery/
├── tests/
│   ├── AetherDesktop.Core.Tests/
│   └── AetherDesktop.Integration.Tests/
├── installer/
├── docs/
├── .github/
│   ├── workflows/
│   └── ISSUE_TEMPLATE/
├── AGENTS.md
├── README.md
├── LICENSE
├── THIRD-PARTY-NOTICES.md
├── .gitignore
└── AetherDesktop.sln
```

Essa estrutura representa a arquitetura final planejada. Não crie dezenas de classes vazias ou projetos desnecessários antes que sejam utilizados.

O Core não deverá depender do WPF nem de implementações específicas do Windows.

As APIs nativas deverão ser encapsuladas em serviços apropriados.

As Views não deverão conter regras de negócio.

Evite dependências circulares.

Utilize eventos tipados quando forem úteis para comunicação entre módulos.

## 10. Serviços e componentes planejados

### Dock

- DockWindow.
- DockViewModel.
- DockItem.
- DockItemControl.
- DockService.
- WindowTrackerService.
- WindowActionService.
- AppCatalogService.
- IconService.
- ThumbnailService.
- AutoHideService.
- DockLayoutService.
- BadgeService.

### Barra superior

- MenuBarWindow.
- MenuBarViewModel.
- WidgetManager.
- HardwareMonitorService.
- NetworkMonitorService.
- BatteryService.
- ClockService.
- MediaService.
- CalendarViewModel.

### Pesquisa

- SearchWindow.
- SearchViewModel.
- SearchEngine.
- ApplicationSearchProvider.
- FileSearchProvider.
- FolderSearchProvider.
- SettingsSearchProvider.
- CalculatorProvider.
- CommandSearchProvider.
- SearchRankingService.
- SearchHistoryService.
- HotkeyService.

### Launchpad

- LaunchpadWindow.
- LaunchpadViewModel.
- LaunchpadService.
- LaunchpadFolder.
- LaunchpadLayoutService.
- ApplicationLaunchService.

### Central de controle

- ControlCenterWindow.
- ControlCenterViewModel.
- AudioService.
- AudioDeviceService.
- BrightnessService.
- WifiService.
- BluetoothService.
- FocusService.
- MediaService.
- PowerService.

### Personalização

- ThemeManager.
- GlassEffectService.
- AnimationService.
- SettingsService.
- ProfileManager.
- WallpaperService.
- CustomIconService.
- DisplayManager.
- GameModeService.
- FullscreenDetector.

Utilize esses nomes como referência arquitetural, podendo ajustá-los quando houver justificativa técnica.

## 11. Persistência de dados

Não utilize banco de dados externo.

Inicialmente, utilize arquivos JSON locais.

Diretório:

```text
%LOCALAPPDATA%\AetherDesktop\
├── config/
│   ├── settings.json
│   ├── dock.json
│   ├── widgets.json
│   ├── launchpad.json
│   └── hotkeys.json
├── profiles/
├── history/
├── cache/
│   └── icons/
├── wallpapers/
├── backups/
└── logs/
```

Implemente:

- Salvamento automático.
- Validação das configurações.
- Versionamento do esquema JSON.
- Migração entre versões.
- Escrita atômica.
- Backup das últimas configurações válidas.
- Recuperação de arquivos corrompidos.
- Importação e exportação.
- Limpeza do histórico de pesquisas.
- Limitação do tamanho dos logs.

Evite armazenar dados pessoais desnecessários.

## 12. Segurança e recuperação

Este é um requisito crítico.

O AetherDesktop nunca deverá deixar o usuário sem acesso à interface original do Windows.

Regras obrigatórias:

- Não substituir o Explorer.exe.
- Não encerrar o Explorer para simular uma interface alternativa.
- Não modificar executáveis ou arquivos originais do Windows.
- Não desativar mecanismos de segurança do sistema.
- Não exigir privilégios administrativos para o funcionamento básico.
- Não realizar alterações permanentes desnecessárias no registro.
- Restaurar a barra original ao encerrar o aplicativo.
- Restaurar a barra original em caso de falha.
- Restaurar a interface durante a desinstalação.
- Detectar reinicializações do Explorer.
- Permitir apenas uma instância por sessão do usuário.
- Disponibilizar um modo seguro.
- Disponibilizar um atalho de emergência independente da interface principal.

Implemente um processo auxiliar chamado AetherDesktop.Recovery.exe.

Esse processo deverá monitorar a disponibilidade e capacidade de resposta da aplicação principal e restaurar a barra original caso ela seja encerrada inesperadamente ou deixe de responder.

Implemente argumentos:

```text
--safe-mode
--restore-taskbar
```

Utilize comunicação entre processos com permissões apropriadas, restritas à sessão do usuário.

O aplicativo deverá evitar ciclos de falhas durante a inicialização automática.

**Durante as primeiras etapas de desenvolvimento, mantenha a barra original do Windows visível. Não implemente sua ocultação como comportamento ativo antes de concluir e testar o sistema de recuperação.**

## 13. Desempenho

O AetherDesktop será executado continuamente em segundo plano.

Metas iniciais:

- CPU em repouso: até 1%.
- Memória RAM básica: até 150 MB, sem wallpaper animado.
- Inicialização: até 3 segundos.
- Animações: objetivo de 60 FPS.

Esses números representam metas a serem medidas e não garantias antecipadas.

Priorize:

- Eventos do sistema em vez de polling frequente.
- Operações assíncronas.
- Cache de ícones.
- Cancelamento de tarefas.
- Liberação de recursos nativos.
- Descarte adequado de objetos.
- Atualizações da interface somente quando necessário.
- Virtualização de listas quando apropriado.
- Monitoramento compartilhado entre módulos.
- Suspensão de recursos não utilizados.
- Ausência de vazamentos de memória.

Não bloqueie a thread da interface gráfica.

## 14. Internacionalização

Implemente português brasileiro e inglês desde o início.

Não espalhe textos fixos diretamente pelas Views e ViewModels.

Utilize recursos de localização apropriados, permitindo adicionar outros idiomas futuramente.

O idioma inicial poderá seguir o idioma do sistema, com possibilidade de alteração manual.

## 15. Compatibilidade e limitações técnicas

Valide cuidadosamente:

- Compatibilidade do runtime .NET com Windows 10 22H2.
- APIs de áudio.
- Controle de brilho.
- Controle de Wi-Fi e Bluetooth.
- Modo não perturbe.
- Pré-visualização de janelas protegidas ou minimizadas.
- Notificações de aplicativos externos.
- Desfoque real do fundo.
- Temperaturas dos componentes.
- Integração com wallpapers animados.
- Múltiplos monitores.
- Escalonamento DPI.
- Jogos e aplicativos em tela cheia.
- Reinicialização do Explorer.
- Suspensão e retomada do computador.

Não utilize APIs não documentadas sem justificativa, isolamento e mecanismo alternativo.

Caso uma funcionalidade não seja suportada pelo hardware ou sistema operacional, informe isso claramente na interface.

Nunca apresente uma funcionalidade simulada como funcional.

## 16. Roadmap de desenvolvimento

### Versão 0.0.1 — Fundação

- Verificar ambiente de desenvolvimento.
- Criar solução .NET.
- Configurar projetos necessários.
- Implementar arquitetura MVVM.
- Configurar injeção de dependências.
- Criar sistema de temas.
- Criar sistema de localização.
- Criar persistência básica.
- Configurar logs.
- Criar documentação inicial.
- Criar testes básicos.

### Versão 0.1.0 — Dock funcional

- Janela flutuante.
- Aplicativos fixados.
- Extração de ícones.
- Abertura de aplicativos.
- Detecção de janelas abertas.
- Indicadores de execução.
- Minimização e restauração.
- Agrupamento básico.
- Menus de contexto.
- Reorganização por arraste.
- Persistência do dock.

### Versão 0.2.0 — Dock avançado

- Pré-visualizações DWM.
- Animações de ampliação.
- Ocultação automática.
- Agrupamento avançado.
- Indicadores de notificações quando suportados.
- Melhorias de desempenho.

### Versão 0.3.0 — Barra superior

- Menu Bar.
- Widgets.
- CPU, GPU e RAM.
- Temperaturas.
- Rede.
- Bateria.
- Calendário.
- Controles de mídia.

### Versão 0.4.0 — Pesquisa

- Aether Search.
- Catálogo de aplicativos.
- Pesquisa de arquivos e pastas.
- Pesquisa de configurações.
- Calculadora.
- Histórico.
- Comandos especiais.
- Atalhos.

### Versão 0.5.0 — Launchpad

- Grade de aplicativos.
- Páginas.
- Pastas.
- Pesquisa.
- Reorganização.
- Integração com dock.

### Versão 0.6.0 — Central de controle

- Volume.
- Brilho.
- Áudio.
- Wi-Fi.
- Bluetooth.
- Mídia.
- Modo não perturbe.

### Versão 0.7.0 — Integração e recuperação

- Processo Recovery.
- Modo seguro.
- Atalho de emergência.
- Restauração automática.
- Inicialização automática.
- Ocultação segura da barra original.
- Testes de falhas e reinicialização do Explorer.

### Versão 0.8.0 — Personalização avançada

- Tela completa de configurações.
- Perfis.
- Temas.
- Ícones personalizados.
- Wallpapers animados.
- Múltiplos monitores.
- Posicionamento dos componentes.

### Versão 0.9.0 — Desempenho e acabamento

- Modo gamer.
- Otimização de memória.
- Otimização de CPU.
- Correção de bugs.
- Melhorias de acessibilidade.
- Refinamento visual.
- Testes completos.

### Versão 1.0.0 — Distribuição

- Assistente de primeiro acesso.
- Instalador.
- Desinstalador.
- Documentação completa.
- Licença MIT.
- Créditos e licenças de terceiros.
- GitHub Actions.
- Release executável.
- Validação final no Windows 10.
