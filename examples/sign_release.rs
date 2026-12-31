//! Offline release tool. Never distribute the private PKCS#8 key.
use ring::{
    rand::SystemRandom,
    signature::{Ed25519KeyPair, KeyPair},
};
use serde_json::json;
use sha2::{Digest, Sha256};
use std::{fs, io::Write, path::PathBuf};
fn main() {
    let mut args = std::env::args().skip(1);
    let key = PathBuf::from(std::env::var_os("VF_SIGNING_KEY").expect("VF_SIGNING_KEY"));
    let public = PathBuf::from("assets/update.pub");
    let dir = args.next().expect("output directory");
    if dir == "--init" {
        assert!(!public.exists() && !key.exists());
        let secret = Ed25519KeyPair::generate_pkcs8(&SystemRandom::new()).unwrap();
        fs::File::create_new(&key)
            .unwrap()
            .write_all(secret.as_ref())
            .unwrap();
        let pair = Ed25519KeyPair::from_pkcs8(secret.as_ref()).unwrap();
        fs::write(public, pair.public_key().as_ref()).unwrap();
        return;
    }
    let pair = Ed25519KeyPair::from_pkcs8(&fs::read(key).unwrap()).unwrap();
    assert_eq!(fs::read(public).unwrap(), pair.public_key().as_ref());
    let dir = PathBuf::from(dir);
    let file = |name: &str| {
        let bytes = fs::read(dir.join(name)).unwrap();
        assert!((1_000_000..=160_000_000).contains(&bytes.len()));
        json!({"size":bytes.len(),"sha256":format!("{:x}",Sha256::digest(&bytes))})
    };
    let notes: Vec<String> = args.collect();
    assert!((1..=3).contains(&notes.len()) && notes.iter().all(|s| s.chars().count() <= 60));
    let payload=json!({"version":env!("CARGO_PKG_VERSION"),"android":file("ViraFlecha.apk"),"windows":file("ViraFlecha.exe"),"notes":notes}).to_string();
    let sig = pair.sign(payload.as_bytes());
    fs::write(
        dir.join("ViraFlecha.update"),
        [sig.as_ref(), payload.as_bytes()].concat(),
    )
    .unwrap();
}
