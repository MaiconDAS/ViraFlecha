# Android ARM64 · prévia de desenvolvimento

**APK 0.10-dev (código 10)**. Mantém o progresso da 5.0.0 e tolera pequenos movimentos do dedo ao tocar. Atualizações diretas de versões anteriores à 5.0 apagam o perfil antigo sem backup. O menu Mais inclui Desafio diário, Zen, recordes, estilo e ajustes de acessibilidade.

A câmera gira a representação do mapa quando a janela muda entre retrato e paisagem. A fase, o ponto de foco e as coordenadas do progresso permanecem no sistema original. Os controles usam a área disponível fora das barras do sistema.

Toque para soltar uma flecha. Segure para consultar a rota. Arraste com um dedo para deslocar o mapa ou use dois dedos para aproximar e afastar. Com o mapa centralizado em 100%, toque no percentual para ampliar conforme o tamanho das células. Toque outra vez para centralizar e voltar a 100%.

Na primeira abertura, escolha Automático para acompanhar o Android, Claro ou Escuro. Perfis existentes mantêm a escolha anterior. Altere em Configurações → Geral. O progresso é local. O APK não oferece backup manual nem sincronização de conta. Instale a atualização sem desinstalar a versão anterior.

Em **Configurações**, a aba **Celular** controla vibração, tela cheia e posição dos comandos. A vibração respeita as preferências do Android. Voltar abre a confirmação de saída durante a partida e minimiza o jogo na tela inicial. A atividade Java estende NativeActivity e encaminha Voltar para o Rust via JNI. O script inclui as classes no APK com javac e D8.

## Fases

Toque em **★ Fases** e selecione um cartão para ver seus recordes. Use **Buscar < 3 ★** para encontrar fases a melhorar e **Jogar novamente** para repetir sem alterar a fase atual da campanha. A média considera a melhor nota de cada fase já concluída no capítulo.

## Desempenho

Em **Configurações → Celular**, escolha o perfil. A preferência fica no aparelho. A primeira abertura usa Equilibrado e preserva vibração, posição dos botões e tela cheia da versão anterior.

| Perfil | Quadros durante animações | Efeitos |
| --- | --- | --- |
| Econômico | Até 30 FPS | Menos partículas e amostras de rastro, menu sem movimento de fundo |
| Equilibrado | Até 60 FPS | Partículas intermediárias e rastros completos |
| Fluidez máxima | Maior taxa disponível na resolução atual | Efeitos completos |

O Android pode restringir a taxa por configuração do sistema, temperatura ou bateria. O jogo não força quadros contínuos em cenas paradas. Para comparar os perfis, mantenha a mesma fase e o mesmo zoom e repita os mesmos gestos em retrato e paisagem.

## Atualização do APK

A distribuição direta pelo GitHub usa INTERNET e REQUEST_INSTALL_PACKAGES. A atividade abre as configurações da fonte se necessário e pede confirmação ao instalador do Android. Um provedor privado concede leitura apenas para o APK verificado. O nome de pacote e a assinatura precisam coincidir com a instalação atual, e o versionCode deve aumentar. Teste também a recusa da permissão e o cancelamento da instalação. Uma compilação local com outra chave não pode substituir o APK oficial.

## Prévias simuladas no Windows

[Início](../docs/android/inicio.png) · [Capítulos](../docs/android/mapa.png) · [Celular em pé](../docs/android/celular.png) · [Celular deitado](../docs/android/celular-horizontal.png) · [Tablet em pé](../docs/android/tablet.png) · [Tablet deitado](../docs/android/tablet-horizontal.png) · [Fase 2000](../docs/android/chefe.png)

## APK de teste pelo PowerShell 7

No Windows com Rust, instale o alvo aarch64-linux-android e configure JAVA_HOME (JDK 17), ANDROID_HOME (plataforma 35 e Build Tools 35.0.0) e ANDROID_NDK_HOME (NDK r28c). Na raiz, execute `pwsh -File android/Build-Test.ps1`. Esse caminho dispensa Gradle. O script verifica o ponto de entrada nativo, o alinhamento e a assinatura do arquivo `android/build/local/ViraFlecha.apk`.

A chave de teste fica em `~/.android/viraflecha-debug.jks`. Use a mesma chave para atualizar o aplicativo de teste sem desinstalar. A senha de desenvolvimento é pública. Para distribuir na loja, use uma chave de produção separada.

## Alternativa Gradle experimental

Projeto Gradle experimental com NativeActivity e AAudio, Android 8 ou posterior em ARM64. Para testar a montagem, configure JDK 17, Gradle 8.11.1, SDK com plataforma 35 e NDK r28, ANDROID_HOME e ANDROID_NDK_HOME. Na raiz do repositório, execute

~~~sh
rustup target add aarch64-linux-android
cargo install cargo-ndk --locked
gradle -p android assembleDebug
~~~

Procure o APK em android/build/outputs/apk/debug. A montagem por Gradle é alternativa e precisa de validação. A primeira versão do APK foi testada em um Galaxy S21. Repita os testes ao atualizar a versão. Verifique vibração, Voltar, modo de uma mão, tela cheia, tema automático, teclado no cadastro, barras e recortes da tela, áudio, toque e pinça. Gire durante uma partida ampliada e confira foco, contador, vidas e checkpoint. Teste também o retorno do segundo plano e a tela dividida.
