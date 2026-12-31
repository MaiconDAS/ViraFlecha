# Android ARM64 · prévia de desenvolvimento

A câmera gira a representação do mapa quando a janela muda entre retrato e paisagem. A fase, o ponto de foco e as coordenadas do progresso permanecem no sistema original. Os controles usam a área disponível fora das barras do sistema.

Toque para soltar uma flecha. Segure para consultar a rota. Arraste com um dedo para deslocar o mapa ou use dois dedos para aproximar e afastar. Toque no percentual para centralizar e voltar a 100%.

## Prévias simuladas no Windows

[Início](../docs/android/inicio.png) · [Capítulos](../docs/android/mapa.png) · [Celular em pé](../docs/android/celular.png) · [Celular deitado](../docs/android/celular-horizontal.png) · [Tablet em pé](../docs/android/tablet.png) · [Tablet deitado](../docs/android/tablet-horizontal.png) · [Fase 2000](../docs/android/chefe.png)

## Preparar APK de teste

Projeto Gradle experimental com NativeActivity e AAudio, Android 8 ou posterior em ARM64. Para testar a montagem, configure JDK 17, Gradle 8.11.1, SDK com plataforma 35 e NDK r28, ANDROID_HOME e ANDROID_NDK_HOME. Na raiz do repositório, execute

~~~sh
rustup target add aarch64-linux-android
cargo install cargo-ndk --locked
gradle -p android assembleDebug
~~~

Procure o APK em android/build/outputs/apk/debug. A montagem e a execução em aparelho ainda estão pendentes. Verifique teclado no cadastro, barras e recortes da tela, áudio, backup, toque e pinça. Gire durante uma partida ampliada e confira foco, contador, vidas e checkpoint. Teste também o retorno do segundo plano e a tela dividida.
