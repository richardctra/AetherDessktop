# Como validar a fundação e o dock

## Repetir a suíte

Requer uma sessão gráfica Windows x64 com DWM ativo, WPF e SDK .NET 10. Na raiz, siga os comandos do [README](../README.md). A solução usa xUnit v3 com Microsoft.Testing.Platform. Para separar os grupos após compilar:

```powershell
dotnet test --project tests/AetherDesktop.Core.Tests -c Release --no-build
dotnet test --project tests/AetherDesktop.Integration.Tests -c Release --no-build
```

A suíte básica possui 44 casos, incluindo agrupamento, diferenças de caminho, duplicatas, ordem, limite de fixações, migração e recuperação do dock. Cria diretórios temporários para valores iniciais, seleção por cultura, leitura e gravação, backup, dados inválidos, migração, esquema futuro, concorrência e cancelamento. A suíte de integração abre uma janela fora da área visível numa thread STA com Dispatcher. Carrega os recursos e os controles reais, navega entre telas, troca idioma, tema e cor, altera rapidamente a opacidade, lê o JSON e valida o fechamento imediato após restaurar os padrões.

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
