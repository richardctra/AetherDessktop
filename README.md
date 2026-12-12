# AetherDesktop · 0.0.1

Aplicativo WPF para personalizar a experiência do Windows. Esta primeira versão oferece uma janela de preferências funcional. O dock está planejado para a 0.1.0. A barra de tarefas permanece visível e o Explorer continua responsável pela área de trabalho.

![Preferências em português no tema escuro](docs/images/appearance.png)

## Usar a edição portátil

1. Extraia o pacote inteiro em uma pasta local e abra **AetherDesktop.exe**. A edição win-x64 inclui o .NET Desktop 10.0.16. Dispensa instalador, conta, rede e privilégios administrativos. É uma compilação de avaliação sem assinatura digital.
2. Em **Aparência**, escolha o tema e a cor. Mova o controle de opacidade para comparar o cartão do relógio sobre a paisagem. A prévia só altera esta janela.
3. Em **Idioma**, alterne entre português brasileiro e inglês. O salvamento é automático. **Restaurar padrões** também redefine o idioma conforme o sistema.
4. Feche pelo X ou Alt+F4. Uma segunda execução termina se a primeira ainda estiver aberta. Para retirar a edição portátil, feche o programa e remova a pasta extraída. Os dados do usuário ficam separados.

O teste local ocorreu no Windows 10 Home 22H2 x64, build 19045.6466. Consulte [compatibilidade e limites de suporte](docs/COMPATIBILITY.md) antes de distribuir.

## Compilar e testar

Use o [SDK .NET 10 x64 para Windows](https://dotnet.microsoft.com/download/dotnet/10.0). O SDK inclui o runtime WPF. A primeira restauração usa NuGet.org. No PowerShell, na raiz do repositório, execute:

```powershell
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:TESTINGPLATFORM_TELEMETRY_OPTOUT = '1'
dotnet restore AetherDesktop.sln --locked-mode
dotnet build AetherDesktop.sln -c Release --no-restore
dotnet test --solution AetherDesktop.sln -c Release --no-build
dotnet run --project src/AetherDesktop.App -c Release --no-build
```

Para reproduzir o pacote local, execute o comando abaixo. O executável gerado se chama AetherDesktop.App.exe e pode ser renomeado para AetherDesktop.exe. Inclua a licença, os avisos de terceiros e docs/licenses ao distribuir. Após publicar, restaure novamente a solução no modo bloqueado antes de usar --no-restore.

```powershell
dotnet publish src/AetherDesktop.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:NuGetLockFilePath=obj/portable.lock.json -o artifacts/win-x64
```

## Dados e diagnóstico

Os arquivos ficam em `%LOCALAPPDATA%\AetherDesktop\`. O aplicativo lê `config\settings.json`, conserva a versão anterior em `backups\settings.json` e registra eventos em `logs\`. Se houver erro de gravação, confira espaço e permissões antes de sair. Se o arquivo tiver um esquema mais recente, a edição fica desativada. Preserve o arquivo e use uma versão compatível do aplicativo.

## Guia do projeto

- [Estado atual](docs/PROGRESS.md) · [Histórico](CHANGELOG.md) · [Testes](docs/TESTING.md)
- [Requisitos](docs/REQUIREMENTS.md) · [Roadmap](docs/ROADMAP.md) · [Backlog](docs/BACKLOG.md)
- [Arquitetura](docs/ARCHITECTURE.md) · [Interface](docs/UI-UX.md) · [Instruções de desenvolvimento](AGENTS.md)
- [Licença MIT](LICENSE) · [Dependências e créditos](THIRD-PARTY-NOTICES.md)
