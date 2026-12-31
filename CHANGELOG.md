# Histórico de versões

## Windows 5.2.0 e Android 0.10-dev

- A tela Fases exibe recordes individuais e a média das melhores notas do capítulo.
- Novo atalho para encontrar fases concluídas com menos de três estrelas.
- Repetição disponível também na tela de vitória, com progresso independente da campanha.

## Windows 5.1.0 e Android 0.9-dev

- Android com perfis Econômico, Equilibrado e Fluidez máxima. A escolha é local e não altera o progresso.
- Windows e Android reutilizam o traçado das flechas, limitam a grade à região visível e reduzem as atualizações em repouso.
- Testes de cadência, enquadramento e rotação na fase 2.000.

## Windows 5.0.1 e Android 0.8-dev

- O contador de jogadas fica vermelho e em negrito enquanto houver mais flechas que jogadas. O mapa mostra o limite em vez dos bônus necessários.
- Cliques rápidos preservam o alvo inicial durante o deslocamento do mouse. Pequenos movimentos no toque têm tolerância própria.
- Segurar para consultar a rota e arrastar o mapa continuam disponíveis. O progresso da 5.0.0 é mantido.

## Windows 5.0.0 e Android 0.7-dev

**Mudança incompatível** — o primeiro início apaga o perfil local anterior sem backup. Somente cópias VFS2 são aceitas.

- Nova campanha com 2.000 tabuleiros e 200 chefões, começo acessível e limite de jogadas mais exigente no final.
- Desafio diário offline, Zen, histórico por fase, estrelas por checkpoint e vidas, títulos, paletas, rastros e segredos.
- Controles de movimento, identificação numérica de poderes e volume por categoria.
- Recuperação de gravação interrompida e testes de migração, cobertura e solução dos mapas.

## Windows 4.3.0 e Android 0.6-dev

Consulta diária ao GitHub Releases e opção manual nas configurações. O jogador pode baixar, adiar ou ignorar uma versão. O atualizador verifica o manifesto assinado e a integridade do arquivo. O Windows reinicia o jogo e o Android exibe o instalador do sistema.

## Windows 4.2.2 e Android 0.5-dev

Atualização de manutenção com 13 dependências do Cargo.lock, revisão dos avisos de terceiros e instruções para instalar, atualizar e testar o jogo nas duas plataformas. As regras e o formato dos perfis foram preservados.

## Windows 4.2.1 e Android 0.4-dev

O combo dura 4 segundos desde o último acerto. Uma linha discreta sob o contador mostra quanto tempo resta e volta a encher a cada acerto.

## Windows 4.2.0 e Android 0.3-dev

- Combo visual de acertos no rodapé nas duas plataformas.
- Android com resposta tátil, Voltar, modo imersivo, controles para uma mão e zoom conforme a densidade do tabuleiro.
- O áudio pausa ao perder foco no Android. Menos atualizações ao segurar uma flecha e ao aguardar sons de colisão.

## Android 0.2-dev

O tema automático acompanha o aparelho por padrão em novos perfis. As opções Claro e Escuro permanecem disponíveis. O APK salva o progresso localmente e deixa de exibir os controles de backup do Windows.

## Android 0.1-dev e Windows 4.1.2

Primeiro APK de teste ARM64 com rotação do tabuleiro, controles por toque e menus adaptados. O executável público do Windows permanece idêntico ao da versão 4.1.2.

## 4.1.2

As flechas brancas compartilham uma corrente de ar contínua. O som cresce gradualmente e perde força ao longo do movimento. Durante cliques rápidos, cada saída prolonga o sopro sem empilhar efeitos. Os sons de poderes e colisões permanecem iguais.

## 4.1.1

As flechas brancas agora saem com um sopro de ar curto. Quatro variações de 90 a 98 ms se alternam para suavizar sequências rápidas de cliques. O efeito é sintetizado na inicialização e usa o mesmo controle de volume do jogo. Os outros efeitos e as regras das fases permanecem iguais.

## 4.1.0

**Configurações → Rastros** agora oferece oito estilos com prévia nos temas claro e escuro, além da opção de jogar sem rastro. Orvalho vem ativo. As vitórias nos chefões 10, 60, 150, 350, 750, 1.250 e 1.800 liberam Pulso, Cometa, Brasa, Prisma, Órbita, Aurora e Eclipse. A campanha já concluída conta para os desbloqueios.

Cada poder ganhou uma animação própria. As brancas liberadas pela laranja recebem uma marca temporária. Escudo, cura e multiplicador também aparecem no painel da partida. Nenhum efeito altera as regras ou exige esperar para jogar.

A versão 4.1 lê os saves anteriores. Para voltar à 4.0 ou exportar um backup para a 3.3, selecione Orvalho antes de fechar o jogo ou gerar a cópia. As versões antigas não entendem a preferência extra dos demais estilos, inclusive Sem rastro.

## 4.0.0

O ViraFlecha agora usa Rust para o jogo, a interface, o áudio e o salvamento. O executável para Windows x64 inclui os mapas e os sons. A renderização usa wgpu.

Mantivemos as 2.000 fases de campanha, os 4.500 mapas livres e o formato de progresso da versão 3.3. Antes de atualizar, você pode fazer uma cópia em **Configurações → Backup**.

A validação automática percorreu 83.735 rotas em 33.500 combinações de mapa e poderes. Também testamos colisões, áudio, checkpoints e a troca de backups entre 3.3 e 4.0.

Esta distribuição é para Windows. O suporte a Android ainda é experimental.

## 3.3.0

Na primeira abertura, escolha um nome para o perfil ou restaure um backup. Para mudar o nome, clique no lápis em Perfil. Os saves existentes continuam no AppData.

Em Configurações → Backup, exporte um arquivo .vfsave para a Área de Trabalho. Antes de formatar o PC, guarde uma cópia fora dele. A restauração verifica a integridade do arquivo e mostra o nome e a fase antes da confirmação. O jogo cria uma cópia automática do progresso local antes de substituí-lo.

Uma bandeirinha na metade da barra muda de cor quando o checkpoint é registrado.

## 3.2.0

A laranja lança as seis brancas livres mais próximas pela direção de cada ponta. A seleção é feita antes da saída da laranja. Flechas bloqueadas, vermelhas e especiais ficam fora do bônus. Se houver menos de seis disponíveis, saem somente as livres. A dourada eleva o limite para 12.

A prévia, o laboratório, o perfil e as instruções nos dez idiomas acompanham a nova regra. Recalculamos os limites de jogadas e verificamos rotas a partir de cada saída nas 33.500 combinações de tabuleiros e poderes.

## 3.1.0

As fases 1 a 9 começam só com brancas. Os chefões apresentam a laranja (10), verde (20), azul (50), roxa (500), prateada (900) e dourada (1.400). O Modo livre acompanha a campanha.

A azul cria um escudo que absorve uma colisão sem consumir vida. A dourada duplica a proteção. Ajustamos o limite de cinco mapas difíceis no Modo livre para manter rotas válidas sem as jogadas extras da antiga azul.

A roxa precisa de uma saída livre. Quando ela sai, o tabuleiro escurece e você escolhe até três flechas brancas em qualquer posição, inclusive bloqueadas. Com a dourada, são até seis. As escolhas não custam jogadas nem vidas.

O salvamento preserva as escolhas restantes. O laboratório no navegador, as instruções nos dez idiomas e as simulações de dificuldade foram atualizados.

## 3.0.0

- Retome uma partida com o tabuleiro, as vidas, as jogadas, os poderes e a câmera preservados. O checkpoint de 50% continua disponível quando restam jogadas.
- Navegue por 200 capítulos, consulte estrelas e recordes e repita fases sem perder o avanço principal.
- Compare a dificuldade dos mapas com 32 simulações por fase. Acompanhe tempo, precisão e evolução semanal no perfil offline.
- Descubra seis flechas especiais ao longo da campanha. Cada estreia tem uma explicação antes de o relógio começar. O Modo livre respeita os desbloqueios da campanha.
- Verificamos as 2.000 fases de campanha e os 4.500 mapas livres com os seis conjuntos de poderes, em 29.000 combinações ao todo.

## 2.1.1

- A fila de áudio passou de 30 para 50 ms e a reprodução ganhou prioridade para reduzir cortes durante a partida.
- Um limitador suave controla picos quando vários efeitos tocam juntos. Os sons de perda de vida e de derrota ficaram mais baixos.
- O som de colisão foi sincronizado com a nova duração da fila.

## 2.1.0

- **Sair** ou **Esc** abre uma confirmação para voltar ao menu. Cancelar mantém a partida em andamento.
- Ao atingir 50%, o jogo salva o tabuleiro e as jogadas restantes. Ao voltar, inclusive depois de fechar o jogo, você retoma desse ponto com seis vidas.
- A campanha e cada dificuldade do Modo livre têm checkpoints independentes. No Modo livre, você pode retomar o mapa salvo ou sortear outro.
- Vencer, esgotar as jogadas ou escolher começar do zero remove o checkpoint da partida.
- As flechas saem 15% mais devagar. A próxima jogada continua disponível imediatamente.

## 2.0.0

- A campanha passa de 10.000 para 2.000 fases em 200 capítulos, com chefões, estrelas e cinco estilos de flecha desbloqueáveis. O progresso anterior mantém o número da fase até o limite de 2.000.
- O Modo livre sorteia mapas entre 1.500 opções por dificuldade, com três dificuldades e sem alterar a fase da campanha.
- Cada mapa tem duas ou três saídas em cantos distintos. O checkpoint vale ao perder as vidas. Esgotar as jogadas com setas restantes reinicia o mapa.
- Pressione a roda do mouse e arraste para mover o tabuleiro. Gire a roda para ajustar o zoom de 50% a 500% em torno do cursor. A tecla **0** centraliza em 100%.
- A interface oferece dez idiomas, dez estilos iniciais de flecha e temas claro e escuro.
- Os testes validaram os 6.500 mapas, com 606.098 jogadas nas rotas de referência da campanha.

## 1.1.0

- As laranjas removem de cinco a oito brancas por proximidade, mesmo bloqueadas. Se restarem menos de cinco, removem todas. Passe o mouse sobre uma laranja livre para conferir os alvos.
- Ao colidir, a seta fica vermelha e recua pelo próprio caminho. O cursor destaca a seta selecionada com um contorno suave.
- Os oito efeitos sonoros foram refeitos. O toque das brancas dura 48 ms.
- O menu e os indicadores da partida ganharam um novo layout. A detecção do cursor e o desenho do tabuleiro exigem menos processamento.
- As 10.000 fases foram revalidadas em 3.059.840 jogadas, sem alterar os limites da campanha.

## 1.0.0

Primeira distribuição pública para Windows x64.

- Campanha offline de 10.000 fases com uma solução verificada para cada tabuleiro.
- Seis vidas, checkpoint na metade da fase e retirada automática de setas vermelhas.
- Setas laranjas liberam até oito peças próximas. A prévia mostra quantas podem sair.
- Consulta de trajetória, grade opcional, zoom e movimentação pelo mouse.
- Temas claro e escuro, estatísticas locais e controles de volume e silêncio.
- Canal de áudio exclusivo para as setas comuns, inclusive em sequências rápidas.

O arquivo SHA256SUMS.txt anexado à versão identifica o executável distribuído. Compilações locais podem produzir hashes diferentes.
