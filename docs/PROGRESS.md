# Progresso · AetherDesktop 0.0.1

**12/12/2026 · Fundação implementada e validada localmente.** Aguardando avaliação do titular. Não iniciar automaticamente a 0.1.0.

## Etapas concluídas

1. Inspeção do workspace vazio e do Windows 10 Home 22H2 x64. A instalação global não tinha SDK. Foi usado SDK 10.0.405 isolado em work/dotnet e cache de pacotes em work/packages, fora do repositório. Sem alterações permanentes no PATH. [Detalhes do ambiente](COMPATIBILITY.md).
2. Solução clássica .sln e cinco projetos em src e tests. MVVM, composição com DI, instância única, recursos de idiomas, temas dinâmicos, logs rotativos e armazenamento JSON. Dependências diretas revisadas e versões travadas.
3. Implementação da janela de preferências com identidade própria, ícone, relógio local, tonalidades, restaurar padrões e aviso de gravação. O efeito de vidro fica dentro da prévia.
4. Compilação Release e testes. O analisador xUnit1051 levou à propagação de CancellationToken. O teste WPF inicial disparou a inicialização normal e criou dados padrão e logs em LocalAppData. Foi corrigido para usar Application isolada. Os hashes dos arquivos reais permaneceram idênticos antes e depois da suíte final.
5. Publicação de avaliação local win-x64 com runtime embutido. Foram revisadas as imagens claro/escuro e corrigidos fundo e recorte do desfoque. A documentação inclui o plano do produto e os limites do protótipo.

## Evidências

| Verificação | Resultado |
| --- | --- |
| Restauração com --locked-mode e compilação Release | Êxito, zero erros e zero avisos |
| Testes do núcleo e armazenamento | 16 aprovados |
| Integração WPF | 1 aprovado com renderização, controles reais e salvamento ao fechar |
| Total | 17 aprovados, zero reprovados e zero ignorados |
| Executável portátil | Janela AetherDesktop respondeu. Segunda execução e encerramento normal retornaram 0. JSON pt-BR escuro, #818CF8 e 55%, log local verificado |

## Pendências e retomada

- Os testes manuais completos dos itens 3 a 7 em [TESTING.md](TESTING.md) estão pendentes. A edição Home 22H2 tem limite de suporte documentado. Nenhuma meta de desempenho foi certificada.
- O repositório foi iniciado em main. Sem commit, tag, remoto configurado ou push. A busca pelo nome não identificou um destino com permissão de escrita. Após aprovação, verificar o destino do titular, recompilar, testar, revisar o diff e seguir [AGENTS.md](../AGENTS.md).
- O próximo marco autorizado será o dock básico da 0.1.0, seguindo [BACKLOG.md](BACKLOG.md). Não existem ainda dock, menu superior, atalhos globais, Recovery, inicialização com Windows, instalador ou serviço residente. O Explorer e a barra original permanecem intactos.
