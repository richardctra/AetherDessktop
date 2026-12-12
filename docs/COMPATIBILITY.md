# Compatibilidade · 12/12/2026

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
- Não foram medidos consumo ocioso, memória, FPS ou tempo de inicialização. O pacote de avaliação não tem assinatura Authenticode.

## Dock 0.1.0

- Validado com janelas Win32/WPF normais no monitor principal. O teste portátil encontrou o dock 4 pixels acima do limite inferior da área disponível e a barra visível. Não foi testada a passagem entre monitores.
- A verificação de identidade usa [GetApplicationUserModelId](https://learn.microsoft.com/windows/win32/api/appmodel/nf-appmodel-getapplicationusermodelid) por processo e caminho completo. Ainda não lê identificadores específicos de cada janela. Perfis de navegador com o mesmo executável podem se agrupar. Aplicações empacotadas, protegidas e hosts compartilhados podem usar ícone genérico e oferecer apenas seleção. A seleção de janelas está sujeita às [restrições do Windows](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-setforegroundwindow).
- Fixação limitada a executáveis .exe em discos fixos, sem parâmetros, atalhos, links simbólicos de arquivo nem caminhos UNC. O ícone vem do executável. Aplicativos de instância única decidem o que fazer com novas solicitações.
- Não há execução de texto digitado, inicialização no login, recuperação auxiliar, miniaturas DWM, ampliação, badges de notificações ou ocultação automática nesta versão. A cor do vidro é aplicada sobre uma camada de contraste no dock.
