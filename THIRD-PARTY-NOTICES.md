# Dependências e avisos de terceiros

O código e a arte próprios do AetherDesktop estão sob a licença MIT em LICENSE. As licenças a seguir pertencem aos respectivos titulares. Os arquivos packages.lock.json registram as versões resolvidas e hashes de conteúdo.

## Execução

| Componente | Uso | Licença |
| --- | --- | --- |
| [CommunityToolkit.Mvvm 8.4.2](https://www.nuget.org/packages/CommunityToolkit.Mvvm/8.4.2) | ObservableObject e geração de comandos | [MIT](docs/licenses/Toolkit-MIT.md), [avisos](docs/licenses/Toolkit-Notices.txt) |
| [Microsoft.Extensions.DependencyInjection 10.0.16](https://www.nuget.org/packages/Microsoft.Extensions.DependencyInjection/10.0.16) e Abstractions 10.0.16 | Composição do aplicativo | MIT, © Microsoft Corporation. [Avisos](docs/licenses/DI-Notices.txt) |
| [Serilog 4.4.2](https://www.nuget.org/packages/Serilog/4.4.2) e [Serilog.Sinks.File 8.0.0](https://www.nuget.org/packages/Serilog.Sinks.File/8.0.0) | Logs locais e retenção | [Apache-2.0](docs/licenses/Apache-2.0.txt), Copyright © Serilog Contributors |
| Microsoft.NETCore.App.Runtime.win-x64 10.0.16 | .NET e System.Text.Json na edição independente | [MIT](docs/licenses/Runtime-MIT.txt), [avisos](docs/licenses/Runtime-Notices.txt) |
| [Microsoft.Windows.SDK.NET.Ref 10.0.19041.57](https://www.nuget.org/packages/Microsoft.Windows.SDK.NET.Ref/10.0.19041.57) | Referência implícita do SDK 10.0.405 para mídia WinRT. Inclui Microsoft.Windows.SDK.NET.dll e WinRT.Runtime.dll na saída | © Microsoft Corporation. [Termos do SDK](https://aka.ms/WinSDKLicenseURL) e [C#/WinRT MIT](https://github.com/microsoft/CsWinRT/blob/master/LICENSE), texto local em [MIT](docs/licenses/CsWinRT-MIT.txt) |
| Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.16 | WPF na edição independente | [MIT](docs/licenses/Desktop-MIT.txt) |

Para os pacotes de injeção de dependências, o aviso de copyright é © Microsoft Corporation. All rights reserved. Aplicam-se os termos MIT reproduzidos em LICENSE, com esse titular. Fontes Segoe UI e Segoe MDL2 Assets são recursos do Windows, sem redistribuição pelo projeto.

A 0.3.0 usa as APIs de desempenho, energia, Shell e mídia instaladas no Windows. A integração opcional consulta as APIs [NVAPI](https://docs.nvidia.com/nvapi/group__gputhermal.html) e NVML já instaladas pelo driver NVIDIA em System32 e consulta sensores WMI publicados pelo LibreHardwareMonitor. O pacote não contém o driver, as bibliotecas NVIDIA ou binários do LibreHardwareMonitor. A versão do pacote de referência do Windows é selecionada pelo SDK para o alvo 10.0.19041.0.

## Desenvolvimento e testes

- [xunit.v3 4.0.4](https://www.nuget.org/packages/xunit.v3/4.0.4), componentes xunit.v3.* 4.0.4 e xunit.analyzers 2.4.0 sob Apache-2.0.
- Microsoft.Testing.Platform, MSBuild e extensões de testes 2.5.3, Microsoft.ApplicationInsights 2.23.0, Microsoft.Bcl.AsyncInterfaces 6.0.0, Microsoft.Win32.Registry 5.0.0 e System.Security.AccessControl 6.0.1 sob MIT. As dependências de telemetria do executor ficam nos testes. Os comandos do README desativam a telemetria do SDK e do executor. O aplicativo não referencia esses pacotes de teste.

## Critérios da seleção

Em 12/12/2026 foram consultadas as páginas de pacotes, metadados de licença e frameworks compatíveis com net10.0. Foram usadas versões estáveis disponíveis dos projetos mantidos pela Microsoft, .NET Community Toolkit, Serilog e xUnit. A restauração com auditoria NuGet habilitada e a compilação local terminaram sem avisos. Reavaliar manutenção e vulnerabilidades antes de atualizar ou distribuir. NAudio, LibreHardwareMonitor, bibliotecas WinRT adicionais e instalador ficam para os módulos que precisarem deles.

## Pesquisa · 0.4.0

Não há novo pacote NuGet. O catálogo de aplicativos, ADODB, Windows Search e os recursos de atalhos são componentes do Windows chamados localmente. A consulta web só é encaminhada ao Google por uma ação explícita no resultado. Nenhum cliente ou serviço de pesquisa externo é incorporado ao executável.

## Launchpad · 0.5.0

Nenhuma nova dependência de terceiros foi adicionada. O Launchpad consulta localmente os ícones fornecidos pelo Windows e pelos aplicativos instalados. Os nomes e ícones exibidos nas capturas de documentação pertencem aos respectivos titulares.

## Central de controle · 0.6.0

A integração usa as APIs fornecidas pelo Windows e as referências do SDK já presentes no projeto. Nenhum novo pacote foi incluído nesta etapa.

## Integração e recuperação · 0.7.0

O auxiliar AetherDesktop.Recovery.exe é distribuído com o runtime .NET 10 para Windows x64. Aplicam-se os mesmos avisos e a licença do runtime incluídos em docs/licenses. Não foram adicionadas bibliotecas de terceiros. A bancada RecoveryLab é destinada aos testes do código-fonte.

## Personalização avançada · 0.8.0

O auxiliar AetherDesktop.Wallpaper.exe inclui o runtime de área de trabalho .NET 10 x64. Aplicam-se os avisos e licenças de docs/licenses. As três paisagens são desenhadas por código próprio em WPF. Esta etapa não adicionou pacotes ou imagens de terceiros.

## Bandeja e modo gamer · 0.9.0

A integração usa a acessibilidade do Windows e as bibliotecas existentes do .NET Desktop. Os ícones de programas são lidos localmente durante o uso. Nenhum pacote ou conjunto de ícones adicional foi incorporado à distribuição.
