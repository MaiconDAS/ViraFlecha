fn main() {
    if std::env::var("CARGO_CFG_TARGET_OS").as_deref() == Ok("windows") {
        winresource::WindowsResource::new()
            .set_icon("assets/ViraFlecha.ico")
            .set("FileDescription", "ViraFlecha")
            .compile()
            .unwrap();
    }
}
