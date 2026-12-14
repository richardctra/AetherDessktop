# Backlog e critérios de aceitação

## Fundação

- [x] Compilar em Release com SDK 10, dependências bloqueadas e nenhum aviso.
- [x] Abrir a janela no Windows 10 x64 com o Explorer intacto. Validar edição nos dois idiomas e temas.
- [x] Testar migração, concorrência, cancelamento, backup, dados inválidos, esquema futuro, restauração dos padrões e saída com salvamento pendente.
- [x] Preparar a documentação, licença, inventário de pacotes e amostra portátil de avaliação.
- [ ] Completar testes manuais de acessibilidade, telas pequenas, DPI, disco cheio, perfil sem permissão e rotação dos logs.
- [x] Publicar a fundação aprovada na main do repositório confirmado.
- [x] Confirmar no remoto as tags v0.0.1 e v0.1.0.

## Dock implementado · 0.1.0

| Ordem | Trabalho | Aceitação |
| --- | --- | --- |
| 1 | Modelar DockItem e catálogo | Fixações têm identificador estável e sobrevivem à reinicialização. Layout antigo ou corrompido pode ser recuperado. |
| 2 | Isolar APIs no projeto Windows | Enumerar janelas elegíveis, excluir as próprias e agrupar por identidade de aplicativo. Encerrar o rastreamento libera os recursos. |
| 3 | Renderizar o dock | Janela flutuante acima da área reservada à barra original. Ícones reais com cache e indicação de execução. |
| 4 | Implementar ações | Abrir, ativar, restaurar e minimizar. Oferecer escolha quando houver várias janelas. Tratar a janela que fecha durante a ação. |
| 5 | Persistir a ordem | Arrastar, fixar e desafixar por menu. Reiniciar e conferir ordem e separação entre fixados e temporários. |

## Dock avançado · 0.2.0

- [x] Implementar e testar DWM, paginação, ampliação de vizinhos, ocultação, revelação na borda, sinal de atenção e diferenciação por identidade de janela.
- [x] Persistir as novas opções, migrar os fixados e repetir testes com perfil temporário.
- [x] Comparar variantes do pacote. A variante selecionada ficou abaixo da meta de 150 MB nas amostras curtas locais.
- [ ] Repetir a medição em outras máquinas, em sessões prolongadas e durante as animações.

## Barra superior · 0.3.0

- [x] Publicar a 0.2.0 aprovada e verificar a tag remota.
- [x] Disponibilizar o menu, oito widgets reordenáveis e detalhes com estados de indisponibilidade.
- [x] Validar persistência, interrupção de leituras, calendário e reserva temporária com restauração da área de trabalho.
- [x] Medir transparência real da faixa e validar temperaturas positivas de zonas térmicas e GPU no notebook.
- [ ] Medir custo de cada widget e investigar os 1,235% de CPU e 176,21 MiB observados em uma amostra curta com os oito ativos.
- [ ] Validar sensor dedicado da CPU via WMI, bateria física e comandos com um player de teste.
- [ ] Validar mudanças de escala, suspensão, retorno do Explorer e jogos exclusivos.

## Aether Search · 0.4.0

- [x] Remover o acesso duplicado no topo e dispensar os painéis ao sair, com passagem entre indicador e painel.
- [x] Consultar o catálogo, o índice e as pastas pessoais. Validar abertura de uma janela vazia do Bloco de Notas.
- [x] Implementar e testar filtros, relevância, frequência, calculadora, histórico opcional, conflito de atalhos e confirmação obrigatória dos comandos de energia.
- [ ] Avaliar latência em catálogos grandes, URLs e caminhos especiais, apps empacotados, volumes removíveis e pastas redirecionadas.
- [ ] Medir consumo por coletor com sessões prolongadas e reduzir a memória residente e o tempo de abertura. Testar transições de energia apenas em bancada dedicada.

## Antes de avançar

- [ ] Exercitar arraste real com mouse e diferentes escalas, reordenação com muitas janelas e menus em aplicações de instância única.
- [ ] Validar jogos, janelas elevadas e aplicativos empacotados em máquinas de teste.
- [x] Publicar separadamente 0.3.0 e 0.4.0 e verificar as tags no remoto.

## Launchpad · 0.5.0

- [x] Compartilhar o catálogo entre os três pontos de acesso. Carregar imagens por página, mostrar a grade, filtrar e paginar.
- [x] Criar, renomear, agrupar, extrair, reordenar e desfazer pastas em um perfil temporário. Verificar persistência e recuperação.
- [x] Fixar e remover um aplicativo empacotado, preservar o formato anterior em configurações contendo apenas executáveis.
- [ ] Verificar arraste real entre páginas, mudanças de DPI, atalhos físicos em outros teclados e aplicativos com várias identidades.
- [x] Publicar o Launchpad aprovado e confirmar a tag v0.5.0.

## Central de controle · 0.6.0

- [x] Abertura pela barra, pelas preferências e por atalho configurável. Preservar os atalhos reservados.
- [x] Integrar volume, brilho, mídia, conectividade e acesso às páginas do Windows.
- [x] Ler o estado dos dispositivos sem alterar suas configurações nos testes.
- [ ] Validar alterações físicas de som e tela, Wi-Fi e Bluetooth com adaptadores disponíveis, permissão negada, saídas USB e HDMI, monitores externos e DPI misto.
- [ ] Confirmar as ações de transporte em players distintos, testar atalhos físicos e repetir medições de consumo.
- [x] Publicar a 0.6.0 aprovada e verificar a tag v0.6.0.

## Integração e recuperação · 0.7.0

- [x] Atalho independente e configurável. Restringir o canal ao usuário e à sessão e verificar os processos.
- [x] Confirmar modo seguro, comandos de restauração, instância única, bloqueio de tentativas e atalho de início em diretório temporário.
- [x] Validar a recuperação de duas janelas isoladas em saída normal, término abrupto, demora, emergência e substituição do identificador da janela primária.
- [ ] Verificar em sessão descartável com o Shell real, telas adicionais, teclado físico, logon, suspensão, retomada e logoff. Manter ocultação e início automático desligados por padrão.
- [ ] Reduzir consumo de CPU e RAM, medir em execuções prolongadas e reavaliar o orçamento do auxiliar.
- [x] Publicar a 0.7.0 aprovada e confirmar a tag no remoto.

## Personalização avançada · 0.8.0

- [x] Disponibilizar as 17 páginas em português e inglês com diagnóstico e acesso aos atalhos.
- [x] Salvar, importar e exportar perfis. Validar precedência de regras, ativação temporária e restauração.
- [x] Ajustar tamanhos, movimento, ícones e posições relativas. Oferecer escolha de monitor por componente.
- [x] Criar três cenas e testar movimento, pausa, mudanças e fim do processo isoladamente.
- [ ] Conferir telas físicas adicionais, DPI misto e reconexão. Validar as cenas atrás dos ícones do Explorer em sessão de teste, incluindo suspensão e retomada.
- [ ] Medir o impacto dos três processos separadamente e revisar as metas de CPU e memória. Verificar associações com aplicativos reais comuns, empacotados e protegidos.
- [x] Avançar para 0.9.0 por solicitação do titular, com ajustes no dock e acesso à bandeja.

## Desempenho e acabamento · 0.9.0

- [x] Remover margens na base, preservar posições intermediárias e disponibilizar os ícones da bandeja em um painel integrado.
- [x] Oferecer modo gamer manual e automático, economia de leituras e indicadores de foco.
- [ ] Validar jogos exclusivos, telas de DPI misto, Narrador e a interação com aplicativos de terceiros na bandeja.
- [ ] Validar a base física com a barra oculta, medir a edição portátil sem outra instância, fazer testes prolongados de memória, consumo e fluidez.
- [ ] Revisar a proteção da barra em caso de falha do auxiliar. Aguardar aprovação antes da distribuição 1.0.0.

## Portões posteriores

Antes de recomendar a ocultação no uso diário, validar o comportamento do Explorer, de seus monitores e da inicialização no Windows em uma bancada dedicada. Antes de distribuir, validar instalação, licenças, privacidade, metas de desempenho e matriz de compatibilidade. Consulte [ROADMAP.md](ROADMAP.md) para as demais versões.
