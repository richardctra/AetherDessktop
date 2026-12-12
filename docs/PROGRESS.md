# Progresso · AetherDesktop 0.1.0

**12/12/2026 · Dock básico implementado para avaliação.** Branch de trabalho feature/dock-0.1.0. Aguardar aprovação antes de versionar ou avançar para a 0.2.0.

## Entrega do dock

- Novo projeto Windows e serviços de eventos, identificação, ações e ícones. Não há novos pacotes NuGet. O aplicativo continua com as permissões do usuário e sem modificar a barra.
- Dock WPF inferior centralizado, marca para recuperar preferências, botão +, agrupamento básico, indicadores, seleção, ações de janela, botão do meio e menus. Arraste interno e de arquivo .exe. A página Dock também controla ordem, remoção e visibilidade da sessão.
- Persistência local em config/dock.json com validação, migração de array, escrita atômica, último backup válido e leitura protegida de esquemas futuros. Preferências antigas são preservadas.
- Compilação Release e restauração bloqueada sem avisos ou erros. 30 casos de núcleo e armazenamento e uma integração WPF aprovados. Zero falhas e zero testes ignorados. Hashes dos dados reais idênticos antes e depois da suíte isolada.
- Ensaio nativo independente com duas janelas de teste. Abertura, eventos, grupo único, foco, minimização, restauração, escolha da segunda janela, detecção de saída, rejeição de identificador encerrado e bloqueio de autofixação verificados.
- No teste portátil, a janela do dock ficou visível e centralizada com diferença de 0,5 pixel e folga de 4 pixels na área útil. A barra original permaneceu visível antes, durante e depois. Três fixações foram salvas. Ambas as execuções terminaram com código zero.
- O primeiro ensaio de renderização do dock mediu uma janela ainda sem layout. O teste passou a criar a janela com opacidade zero, medir seu tamanho total e validar a posição. A marca foi substituída por desenho vetorial no dock para evitar a ampliação do quadro pequeno do ícone.

## Git e retomada

O titular confirmou [richardctra/AetherDessktop](https://github.com/richardctra/AetherDessktop). A main local e origin/main apontam para 92bfb92, a fundação aprovada. O commit foi publicado pelo conector GitHub sobre o commit inicial 7d8c693. O comando Git por HTTPS não autenticou e o código de dispositivo expirou. A árvore remota d1355aa foi comparada com o conteúdo local aprovado e coincide integralmente, incluindo o readme inicial vazio do remoto.

A tag v0.0.1 aponta localmente para 037df70. O merge anterior 37925f1 foi preservado em local/foundation e feature/dock. A tag ainda não foi enviada. O conector disponível cria commits e atualiza branches, mas não publica tags. A publicação da tag está pendente de autenticação Git. Não substituir a tag nem reescrever o histórico remoto. Para a próxima aprovação, partir de feature/dock-0.1.0, baseada na main já sincronizada. A 0.1.0 permanece local, sem commit ou tag.

## Pendências da 0.1.0

Os gestos físicos de arraste, clique intermediário e seleção pelo menu não foram validados ponta a ponta. Também faltam aplicações protegidas, perfis de navegador, DPI misto, estabilidade prolongada e medições de desempenho. Consulte [TESTING.md](TESTING.md) e [BACKLOG.md](BACKLOG.md). O próximo marco planejado é a 0.2.0, com prévias DWM e ocultação do dock. Não ocultar a barra do Windows.

## Histórico da 0.0.1

Fundação aprovada e publicada. Resultados da primeira etapa abaixo.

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
- Menu superior, atalhos globais, Recovery, inicialização com Windows e instalador continuam planejados para marcos posteriores.
