# Arquitetura · 0.1.0

## Limites dos projetos

| Projeto | Responsabilidade | Referências internas |
| --- | --- | --- |
| AetherDesktop.Core | Modelo imutável, validação, contrato e estados de carga | Nenhuma |
| AetherDesktop.Infrastructure | Persistência local e migração de documentos | Core |
| AetherDesktop.Windows | Janelas, eventos, processos e ícones nativos | Core |
| AetherDesktop.App | Composição, ciclo de vida, WPF, temas e MVVM | Core, Infrastructure e Windows |
| AetherDesktop.Core.Tests | Testes do núcleo e do armazenamento em diretórios temporários | Core e Infrastructure |
| AetherDesktop.Integration.Tests | Teste de janela real em STA com Dispatcher | App |

O monólito modular mantém os contratos do domínio portáveis. O projeto Windows isola as chamadas nativas e a conversão de ícones para imagens WPF. Recovery e Wallpaper terão processos próprios nas etapas correspondentes. Não há dependências circulares.

## Decisões

1. **Runtime.** SDK 10, net10.0 para bibliotecas e net10.0-windows para WPF. O executável x64 foi testado no SO alvo. O manifesto define asInvoker e PerMonitorV2. Ver [compatibilidade](COMPATIBILITY.md).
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

DesktopWindows captura janelas visíveis, sem as do próprio processo, auxiliares, ocultas pelo DWM ou sem título. A identidade usa o AppUserModelID de processo quando disponível e o caminho completo em aplicativos Win32 comuns. Hosts compartilhados sem identidade segura mantêm janelas separadas. São lidos somente os metadados necessários para exibição. A ativação verifica o identificador do processo novamente. Não há injeção de teclas ou tentativa de contornar restrições de foco.

WindowEvents instala [SetWinEventHook](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-setwineventhook) na thread do Dispatcher, recebe eventos fora do processo, agrupa mudanças por 200 ms e remove os hooks ao sair. Se faltar algum registro, a atualização periódica de quatro segundos serve de alternativa. A ocultação pelo usuário pausa as atualizações. Enumeração, leitura de ícones e persistência ocorrem fora do Dispatcher. O cache de até 160 ícones converte HICON em BitmapSource congelado e libera cada handle conforme [SHGetFileInfoW](https://learn.microsoft.com/windows/win32/api/shellapi/nf-shellapi-shgetfileinfow).

DockLayout conserva a ordem dos fixados, deduplica janelas e ordena os demais grupos pelo nome. O catálogo mínimo é composto por executáveis padrão presentes, arquivos adicionados e janelas, sem indexar o computador. O JSON v1 contém schemaVersion e pins, uma lista de até 64 caminhos locais únicos. O formato anterior aceito é um array simples. A gravação serializa revisões, usa arquivo temporário, substituição atômica e backup. Um esquema futuro impede a edição. Uma lista vazia é válida. Títulos, PIDs e identificadores de janelas nunca entram no arquivo. Ao sair, as duas configurações são descarregadas e falhas exigem confirmação.
