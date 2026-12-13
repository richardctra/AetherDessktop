# Manutenção do AetherDesktop

## Começar uma sessão

Leia README.md, docs/PROGRESS.md, docs/BACKLOG.md e os requisitos da etapa. Inspecione diretório, estado do Git e ferramentas antes de alterar arquivos. Respeite a etapa solicitada. As versões até a 0.2.0 foram aprovadas e publicadas. O titular autorizou avançar da 0.3.0 para a pesquisa após as duas correções da barra sem esperar aprovação. A 0.4.0 está em avaliação. As versões locais 0.3.0 e 0.4.0 compartilham a base 175343d e ainda não têm commits. Há um ZIP de fontes independente por versão na pasta de entregas. Preserve esses limites ao publicar após aprovação. Não inicie a 0.5.0 antes disso. Preserve o trabalho existente.

## Desenvolvimento

- C# e WPF, MVVM e DI. Core independente de WPF e Windows. Separe integração nativa, persistência e apresentação. Crie projetos somente quando utilizados.
- Identificadores em inglês, interface em pt-BR e en-US nos dicionários. Evite comentários redundantes, classes vazias, controles sem ação e dados fictícios.
- Use I/O assíncrono, cancelamento, eventos e descarte de recursos. Evite bloquear o Dispatcher. Não introduza rede obrigatória, telemetria ou privilégios administrativos.
- Verifique necessidade, manutenção, licença e compatibilidade antes de adicionar dependências. Mantenha locks e avisos de terceiros. Nunca adicione dados pessoais, binários de build, segredos, histórico de uso ou cache ao Git.
- Preserve o Explorer, arquivos do Windows, atalhos essenciais e configurações sensíveis. A barra original deve continuar visível até a conclusão e validação independente da recuperação. Não ative inicialização automática nesta fase.
- Trabalhe em mudanças pequenas. Compile após mudanças importantes, execute os testes do README, corrija falhas antes de avançar e verifique comportamentos reais. Testes usam diretórios temporários. Registre lacunas de teste e evite alegações de desempenho sem medição.
- Atualize README, CHANGELOG, docs/PROGRESS e decisões arquiteturais em cada etapa relevante. Solicite decisões apenas para bloqueios reais ou mudanças significativas de escopo, segurança ou arquitetura.

## Git e GitHub

A aprovação explícita de uma alteração pelo titular autoriza automaticamente seu commit e push, sem pedir outra autorização. Até lá, mantenha-a local e fora de commits. Antes do envio, confirme o remoto correto, compile, teste e confira o diff e o índice. O titular confirmou richardctra/AetherDessktop como destino. A grafia do repositório usa dois s em Dessktop. Não publique alterações não aprovadas ou com falhas.

Use Conventional Commits em inglês, um assunto lógico por commit, com feat, fix, docs, refactor, test, chore, perf ou style. Use branches específicas para funcionalidades complexas quando necessário. Crie a tag SemVer da versão concluída e aprovada. Informe mensagem, hash, branch e estado do push. Não force push, reescreva histórico remoto, exclua branches ou execute ações destrutivas sem autorização.
