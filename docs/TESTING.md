# Como validar a fundação

## Repetir a suíte

Requer uma sessão Windows x64 com WPF e SDK .NET 10. Na raiz, siga os comandos do [README](../README.md). A solução usa xUnit v3 com Microsoft.Testing.Platform. Para separar os grupos após compilar:

```powershell
dotnet test --project tests/AetherDesktop.Core.Tests -c Release --no-build
dotnet test --project tests/AetherDesktop.Integration.Tests -c Release --no-build
```

A suíte básica possui 16 casos. Cria diretórios temporários para valores iniciais, seleção por cultura, leitura e gravação, backup, dados inválidos, migração, esquema futuro, concorrência e cancelamento. A suíte de integração abre uma janela fora da área visível numa thread STA com Dispatcher. Carrega os recursos e os controles reais, navega entre telas, troca idioma, tema e cor, altera rapidamente a opacidade, lê o JSON e valida o fechamento imediato após restaurar os padrões.

Para capturar as duas renderizações, defina a variável de processo AETHER_PREVIEWS com o caminho de uma pasta existente antes da suíte WPF. Os arquivos aether-dark.png e aether-light.png são substituídos nessa pasta. Sem a variável, os bitmaps ficam na memória. A janela de teste usa um armazenamento temporário. A inicialização de produção é verificada separadamente pelo executável.

## Verificação do executável

1. Em um perfil de avaliação, abra AetherDesktop.exe como usuário comum. Confira se a janela responde, se a barra original continua disponível e se o processo não exige elevação.
2. Abra uma segunda cópia na mesma sessão. A segunda deve terminar sem abrir outra janela. Feche a primeira normalmente e confirme código 0, configurações e log de inicialização.
3. Abra novamente, escolha outro tema e idioma e feche imediatamente. Ao reabrir, confira as últimas preferências. Verifique restauração dos padrões.
4. Para avaliar falhas, use apenas um perfil descartável. Após duas gravações distintas, feche o app, guarde uma cópia externa do arquivo e substitua o JSON principal por um documento truncado. Na abertura, confira aviso, recuperação e preservação do backup.
5. Teste arquivo futuro, pasta sem permissão, espaço insuficiente e falha de escrita sem modificar permissões do sistema real. Confirme que a saída com perda de alterações requer escolha explícita.
6. Repetir em 100%, 125%, 150% e 200%, inclusive movendo a janela entre telas. Verificar ícones, foco, teclado, Narrador, bordas, alto contraste, maximização e legibilidade da prévia entre 10 e 95%.
7. Para avaliar desempenho em fase posterior, registre equipamento, resolução, escala, versão, condições de inicialização fria/quente e amostras de CPU, memória privada e quadros por segundo. Separe os resultados das metas.

A execução automatizada e os resultados observados estão em [PROGRESS.md](PROGRESS.md). Não simule falhas do Explorer na 0.0.1.
