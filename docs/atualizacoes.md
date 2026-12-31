# Publicação de atualizações

Use a mesma versão de três números em Cargo.toml e na tag pública com prefixo v. Aumente também versionCode e versionName nos dois caminhos de compilação do Android. Gere os dois pacotes, teste-os e coloque ViraFlecha.exe e ViraFlecha.apk numa pasta de distribuição fora do Git.

O arquivo ViraFlecha.update contém uma assinatura Ed25519 de 64 bytes seguida do JSON assinado. A chave pública está em assets/update.pub. A chave privada PKCS#8 e a chave de instalação do Android devem permanecer fora do repositório, com cópias de segurança privadas. A troca da chave pública exige uma estratégia de migração para os clientes instalados.

## Assinar e conferir

Defina VF_SIGNING_KEY com o caminho da chave privada e VF_RELEASE_DIR com a pasta de distribuição. O exemplo aceita de uma a três linhas de até 60 caracteres.

~~~powershell
cargo run --locked --release --example sign_release -- "$env:VF_RELEASE_DIR" "Resumo da versão"
$env:VF_LIVE_RELEASE = "local"
cargo test --locked --release --lib updates::integration::github -- --ignored
~~~

Inclua o manifesto no SHA256SUMS.txt. Publique EXE, APK, ViraFlecha.update, SHA256SUMS.txt e os dois avisos de terceiros na mesma release pública. Marque-a como mais recente somente quando estiver completa. Não altere artefatos assinados depois da publicação.

Depois de publicar, defina VF_LIVE_RELEASE como live e repita o teste. Ele acessa a última publicação e baixa o pacote da plataforma sem instalá-lo. Valide os dois downloads públicos e confira a assinatura do APK. Em um aparelho de teste, confirme a preservação do perfil e o comportamento do instalador.

A consulta usa um endereço fixo no GitHub. Os arquivos vêm da tag específica da versão assinada. Não há token do GitHub no cliente. Falhas de rede automáticas não bloqueiam o jogo.
