mod app;
mod audio;
#[cfg(target_os = "android")]
mod device;
pub mod engine;
mod extras;
mod menu;
mod mobile;
mod performance;
mod render;
pub mod save;
mod streak;
mod trails;
mod updates;
mod view;
pub use app::App;

#[cfg(target_os = "android")]
#[no_mangle]
pub fn android_main(app: android_activity::AndroidApp) {
    let Some(root) = app.internal_data_path() else {
        return;
    };
    let folder = app.external_data_path().unwrap_or_else(|| root.clone());
    let opts = eframe::NativeOptions {
        android_app: Some(app.clone()),
        run_and_return: false,
        ..Default::default()
    };
    let _ = eframe::run_native(
        "ViraFlecha",
        opts,
        Box::new(move |cc| {
            let mut game = App::new(cc, root, folder)?;
            // A native keyboard may be unavailable on first launch.
            if game.editing.is_empty() {
                game.data.pref[0] = mobile::SYSTEM_THEME;
                game.editing = "Jogador".into();
                game.focus = false;
            }
            game.mobile = Some(app);
            game.init_device(&cc.egui_ctx);
            Ok(Box::new(game))
        }),
    );
}
