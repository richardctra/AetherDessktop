# Como validar a fundação, o dock e a barra superior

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
