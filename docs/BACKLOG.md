# Backlog e critérios de aceitação

## Fundação

- [x] Compilar em Release com SDK 10, dependências bloqueadas e nenhum aviso.
- [x] Abrir a janela no Windows 10 x64 com o Explorer intacto. Validar edição nos dois idiomas e temas.
- [x] Testar migração, concorrência, cancelamento, backup, dados inválidos, esquema futuro, restauração dos padrões e saída com salvamento pendente.
- [x] Preparar a documentação, licença, inventário de pacotes e amostra portátil de avaliação.
- [ ] Completar testes manuais de acessibilidade, telas pequenas, DPI, disco cheio, perfil sem permissão e rotação dos logs.
- [x] Publicar a fundação aprovada na main do repositório confirmado.
- [ ] Enviar a tag local v0.0.1 quando a autenticação Git estiver disponível.

## Dock implementado · 0.1.0

| Ordem | Trabalho | Aceitação |
| --- | --- | --- |
| 1 | Modelar DockItem e catálogo | Fixações têm identificador estável e sobrevivem à reinicialização. Layout antigo ou corrompido pode ser recuperado. |
| 2 | Isolar APIs no projeto Windows | Enumerar janelas elegíveis, excluir as próprias e agrupar por identidade de aplicativo. Encerrar o rastreamento libera os recursos. |
| 3 | Renderizar o dock | Janela flutuante acima da área reservada à barra original. Ícones reais com cache e indicação de execução. |
| 4 | Implementar ações | Abrir, ativar, restaurar e minimizar. Oferecer escolha quando houver várias janelas. Tratar a janela que fecha durante a ação. |
| 5 | Persistir a ordem | Arrastar, fixar e desafixar por menu. Reiniciar e conferir ordem e separação entre fixados e temporários. |

## Antes de avançar

- [ ] Exercitar arraste real com mouse e diferentes escalas, reordenação com muitas janelas e menus em aplicações de instância única.
- [ ] Validar jogos, janelas elevadas e aplicativos empacotados em máquinas de teste.
- [ ] Após a aprovação da 0.1.0, planejar miniaturas DWM, ampliação, ocultação automática, identidade por janela e medição de consumo na 0.2.0.

## Portões posteriores

Antes de ocultar a barra, testar Recovery em processo independente, IPC restrito, saída normal, crash, travamento, reinício do Explorer, atalho de emergência, modo seguro e desinstalação. Antes de distribuir, validar instalação, licenças, privacidade, metas de desempenho e matriz de compatibilidade. Consulte [ROADMAP.md](ROADMAP.md) para as demais versões.
